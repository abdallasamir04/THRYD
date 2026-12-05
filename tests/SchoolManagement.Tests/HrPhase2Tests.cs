using System.Collections.Concurrent;
using System.Net;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Excel;
using SchoolManagement.Web.Services.Hr;
using SchoolManagement.Web.Services.OrgStructure;

namespace SchoolManagement.Tests;

/// <summary>
/// HR Phase 2 (Permissions, Documents Center, Requests, Work Plans, Reports) on the test database only. Permissions are
/// grants to the school's own positions or staff with a scope, given only by the Super Admin; nothing is granted by
/// default. Each test works in its own new department, removed afterwards, so other tests' figures never change.
/// </summary>
[Collection("db")]
public sealed class HrPhase2Tests(DbFixture fx) : IAsyncLifetime
{
    private readonly List<int> _departments = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_departments.Count == 0) return;
        await using var db = fx.NewContext();
        await db.StaffMembers.Where(s => s.DepartmentId != null && _departments.Contains(s.DepartmentId.Value))
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.DepartmentId, (int?)null));
        await db.Departments.Where(d => _departments.Contains(d.Id)).ExecuteDeleteAsync();
    }

    // ------------------------------------------------------------------ helpers

    private sealed class User(int? staffId, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
    }

    /// <summary>Document files of the tests, kept in memory (never the development App_Data).</summary>
    private sealed class MemoryStore : IStaffDocumentStore
    {
        public readonly ConcurrentDictionary<string, byte[]> Files = new();
        public async Task SaveAsync(string storedName, Stream content, CancellationToken ct = default)
        {
            using var ms = new MemoryStream();
            await content.CopyToAsync(ms, ct);
            Files[storedName] = ms.ToArray();
        }
        public Stream? Open(string storedName) => Files.TryGetValue(storedName, out var b) ? new MemoryStream(b) : null;
        public void Delete(string storedName) => Files.TryRemove(storedName, out _);
    }

    private readonly MemoryStore _store = new();

    /// <summary>The HR services of the test host, acting as <paramref name="user"/> (one scope, one context).</summary>
    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, IHrAccess Access, StaffDocumentService Documents, HrRequestService Requests,
        HrPermissionService Permissions, WorkPlanService WorkPlans, HrReportService Reports) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Host As(ICurrentUser user)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var access = new HrAccess(db, user);
        var directory = sp.GetRequiredService<IStaffDirectoryService>();
        return new Host(scope, db, access,
            new StaffDocumentService(db, access, user, directory, _store),
            new HrRequestService(db, access, user),
            new HrPermissionService(db, user, sp.GetRequiredService<IOptionsMonitor<DutyAuditOptions>>(), sp.GetRequiredService<IOptionsMonitor<OrgStructureOptions>>(),
                sp.GetRequiredService<IOptionsMonitor<StudentRecordsOptions>>()),
            new WorkPlanService(db, access, directory, sp.GetRequiredService<IWorkloadService>()),
            new HrReportService(db, access, directory, sp.GetRequiredService<IStaffAttendanceService>(), sp.GetRequiredService<IWorkloadService>()));
    }

    private Host Admin() => As(new User(null, superAdmin: true));
    private Host Staff(int id) => As(new User(id));

    private async Task<(int Department, List<int> Teachers)> DepartmentAsync(int count)
    {
        await using var db = fx.NewContext();
        var dept = await DbFixture.Departments(db).CreateAsync("HR2 Dept " + DbFixture.Unique(), null, null, null);
        Assert.True(dept.Succeeded, string.Join("; ", dept.Errors.Select(e => e.Value)));
        _departments.Add(dept.EntityId!.Value);
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var t = await DbFixture.Teachers(db).CreateAsync("Teacher " + DbFixture.Unique(), "Math Teacher", null, dept.EntityId, null);
            Assert.True(t.Succeeded, string.Join("; ", t.Errors.Select(e => e.Value)));
            ids.Add(t.EntityId!.Value);
        }
        return (dept.EntityId!.Value, ids);
    }

    private async Task GrantAsync(int staffId, HrScope scope, params HrPermission[] permissions)
    {
        using var admin = Admin();
        var r = await admin.Permissions.GrantAsync(new HrGrantForm { Kind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Scope = scope, Permissions = permissions });
        Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
    }

    private static Stream Pdf() => new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF\n"));
    private const long PdfLength = 50;

    private static async Task<ServiceResult> UploadAsync(Host h, int staffId, int typeId = 2, int? replace = null, bool verified = false)
    {
        using var file = Pdf();
        return await h.Documents.UploadAsync(new StaffDocumentForm { StaffMemberId = staffId, TypeId = typeId, Title = "Contract", Verified = verified },
            "contract.pdf", file.Length, file, replace);
    }

    // ------------------------------------------------------------------ permissions

    [Fact]
    public async Task Nobody_holds_hr_permissions_by_default_and_only_the_super_admin_gives_them()
    {
        var (_, staff) = await DepartmentAsync(2);
        using (var h = Staff(staff[0]))
        {
            Assert.False(await h.Access.AnyAsync());
            Assert.True((await h.Access.ReachAsync(HrPermission.DocumentsView)).IsEmpty);
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => h.Permissions.GrantAsync(new HrGrantForm
                { Kind = HrGranteeKind.StaffMember, StaffMemberId = staff[0], Permissions = [HrPermission.ReportsView] }));
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => h.Permissions.PageAsync(null));
        }

        using var admin = Admin();
        Assert.True(await admin.Access.HasAsync(HrPermission.ReportsExport));                           // Super Admin keeps everything
        var narrowed = await admin.Permissions.GrantAsync(new HrGrantForm
            { Kind = HrGranteeKind.StaffMember, StaffMemberId = staff[1], Scope = HrScope.Department, Permissions = [HrPermission.OverviewView] });
        Assert.False(narrowed.Succeeded);                                                               // whole-school-only permission
        Assert.Equal(0, await admin.Db.HrPermissionGrants.CountAsync(g => g.StaffMemberId == staff[1]));
    }

    [Fact]
    public async Task A_position_grant_follows_whoever_holds_the_position_and_taking_it_away_keeps_the_record()
    {
        // An organizational position (Positions & Assignments) held by a new staff member.
        var (_, people) = await DepartmentAsync(1);
        var holder = people[0];
        int positionId;
        await using (var db = fx.NewContext())
        {
            var org = new OrgStructureService(db, TrustedOrgStructureAccess.Instance);
            var unitId = await db.OrgUnits.Select(u => (int?)u.Id).FirstOrDefaultAsync();
            if (unitId is null)
            {
                var tier = await org.SaveTierAsync(null, new OrgTierInput { Name = "HR Tier " + DbFixture.Unique(), Section = OrgSection.OperationTeam, SortOrder = 90 });
                unitId = (await org.SaveUnitAsync(null, new OrgUnitInput { Name = "HR Unit " + DbFixture.Unique(), TierId = tier.EntityId!.Value })).EntityId;
            }
            var position = await org.SavePositionAsync(null, new StaffPositionInput { Title = "HR Officer " + DbFixture.Unique(), UnitId = unitId!.Value, RoleType = LeadershipRoleType.OperationsAdmin });
            Assert.True(position.Succeeded, string.Join("; ", position.Errors.Select(e => e.Value)));
            positionId = position.EntityId!.Value;
            var assigned = await org.AssignAsync(new AssignmentInput { StaffMemberId = holder, PositionId = positionId, IsPrimary = true });
            Assert.True(assigned.Succeeded, string.Join("; ", assigned.Errors.Select(e => e.Value)));
        }

        int grantId;
        using (var admin = Admin())
        {
            var r = await admin.Permissions.GrantAsync(new HrGrantForm { Kind = HrGranteeKind.Position, StaffPositionId = positionId, Permissions = [HrPermission.DocumentsView, HrPermission.ReportsView] });
            Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
            Assert.Equal(2, r.EntityId);
            var again = await admin.Permissions.GrantAsync(new HrGrantForm { Kind = HrGranteeKind.Position, StaffPositionId = positionId, Permissions = [HrPermission.DocumentsView] });
            Assert.False(again.Succeeded);                                                              // no duplicate grants
            grantId = await admin.Db.HrPermissionGrants.Where(g => g.StaffPositionId == positionId && g.Permission == HrPermission.DocumentsView).Select(g => g.Id).SingleAsync();
            var page = await admin.Permissions.PageAsync(holder);
            Assert.Contains(page.Person!.Held, x => x.Info.Permission == HrPermission.DocumentsView);
        }

        using (var h = Staff(holder))
        {
            Assert.True((await h.Access.ReachAsync(HrPermission.DocumentsView)).All);
            Assert.False(await h.Access.HasAsync(HrPermission.DocumentsManage));                        // only what was given
        }

        using (var admin = Admin()) Assert.True((await admin.Permissions.RevokeAsync(grantId)).Succeeded);
        using (var h = Staff(holder))
        {
            Assert.False(await h.Access.HasAsync(HrPermission.DocumentsView));
            Assert.True(await h.Access.HasAsync(HrPermission.ReportsView));
            var revoked = await h.Db.HrPermissionGrants.AsNoTracking().SingleAsync(g => g.Id == grantId);
            Assert.NotNull(revoked.RevokedAt);                                                          // kept, not deleted
        }
    }

    [Fact]
    public async Task A_department_scope_reaches_the_own_department_only()
    {
        var (_, team) = await DepartmentAsync(2);
        var (_, other) = await DepartmentAsync(1);
        await GrantAsync(team[0], HrScope.Department, HrPermission.DocumentsView);
        using var h = Staff(team[0]);
        var reach = await h.Access.ReachAsync(HrPermission.DocumentsView);
        Assert.False(reach.All);
        Assert.True(reach.Covers(team[1]));
        Assert.False(reach.Covers(other[0]));
        Assert.False((await h.Documents.RightsAsync(other[0])).View);
        var page = (await h.Documents.StaffAsync(other[0]))!;
        Assert.False(page.Rights.View);                                                                 // the page is refused (403)
        Assert.Empty(page.Slots);                                                                       // and carries no documents
    }

    // ------------------------------------------------------------------ documents

    [Fact]
    public async Task Staff_upload_their_own_documents_but_never_verify_them_and_hr_verifies_replaces_and_removes_with_history()
    {
        var (_, team) = await DepartmentAsync(3);
        int owner = team[0], hr = team[1], outsider = team[2];
        await GrantAsync(hr, HrScope.Department, HrPermission.DocumentsManage, HrPermission.DocumentsVerify, HrPermission.DocumentsRemove);

        int docId;
        using (var me = Staff(owner))
        {
            var rights = await me.Documents.RightsAsync(owner);
            Assert.True(rights.View && rights.Upload && rights.IsSelf);
            Assert.False(rights.Verify);                                                                // nobody verifies their own
            var up = await UploadAsync(me, owner, verified: true);                                      // asking for "verified" is ignored
            Assert.True(up.Succeeded, string.Join("; ", up.Errors.Select(e => e.Value)));
            docId = up.EntityId!.Value;
            Assert.Equal(StaffDocumentStatus.Pending, (await me.Documents.GetAsync(docId))!.Status);
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => me.Documents.SetStatusAsync(docId, true, null));

            using var bad = new MemoryStream(Encoding.ASCII.GetBytes("not really a pdf"));
            var fake = await me.Documents.UploadAsync(new StaffDocumentForm { StaffMemberId = owner, TypeId = 2 }, "x.pdf", bad.Length, bad);
            Assert.False(fake.Succeeded);                                                               // content must match the type
        }

        using (var o = Staff(outsider))
        {
            Assert.False((await o.Documents.RightsAsync(owner)).View);                                  // a colleague without a grant
            Assert.Null(await o.Documents.GetAsync(docId));
            Assert.Null(await o.Documents.OpenAsync(docId, download: true));
        }

        using (var h = Staff(hr))
        {
            Assert.False((await h.Documents.SetStatusAsync(docId, false, null)).Succeeded);             // rejecting needs a reason
            Assert.True((await h.Documents.SetStatusAsync(docId, true, null)).Succeeded);
        }

        using (var me = Staff(owner))
        {
            var verified = (await me.Documents.GetAsync(docId))!;
            Assert.Equal(StaffDocumentStatus.Verified, verified.Status);
            Assert.False((await me.Documents.RightsAsync(owner)).CanReplace(verified));                 // the owner cannot swap a verified file
            await using var file = (await me.Documents.OpenAsync(docId, download: true))!.Content;
            Assert.True(file.Length > 0);
        }

        int newId;
        using (var h = Staff(hr))
        {
            var replaced = await UploadAsync(h, owner, replace: docId);
            Assert.True(replaced.Succeeded, string.Join("; ", replaced.Errors.Select(e => e.Value)));
            newId = replaced.EntityId!.Value;
            Assert.False((await h.Documents.RemoveAsync(newId, null)).Succeeded);                      // a reason is required
            Assert.True((await h.Documents.RemoveAsync(newId, "Uploaded to the wrong person")).Succeeded);
        }

        using (var admin = Admin())
        {
            var old = await admin.Db.StaffDocuments.AsNoTracking().SingleAsync(d => d.Id == docId);
            Assert.Equal(newId, old.ReplacedById);                                                      // history is kept
            var removed = await admin.Db.StaffDocuments.AsNoTracking().SingleAsync(d => d.Id == newId);
            Assert.NotNull(removed.RemovedAt);
            var actions = await admin.Db.StaffDocumentEvents.Where(e => e.StaffDocumentId == docId || e.StaffDocumentId == newId).Select(e => e.Action).ToListAsync();
            Assert.Contains(StaffDocumentAction.Uploaded, actions);
            Assert.Contains(StaffDocumentAction.Verified, actions);
            Assert.Contains(StaffDocumentAction.Removed, actions);
            var page = (await admin.Documents.StaffAsync(owner))!;
            Assert.Equal(0, page.CurrentCount);                                                         // nothing current after removal
            Assert.Equal(2, page.History.Count);
        }
    }

    [Fact]
    public async Task Expiry_is_optional_and_categories_need_the_manage_categories_permission()
    {
        var (_, team) = await DepartmentAsync(1);
        using (var me = Staff(team[0]))
        {
            using var file = Pdf();
            var noExpiry = await me.Documents.UploadAsync(new StaffDocumentForm { StaffMemberId = team[0], TypeId = 1, Title = "National ID" }, "id.pdf", file.Length, file);
            Assert.True(noExpiry.Succeeded, string.Join("; ", noExpiry.Errors.Select(e => e.Value)));   // a tracked category, no date given
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => me.Documents.SaveTypeAsync(new StaffDocumentTypeForm { Name = "Nope " + DbFixture.Unique() }));
        }
        using var admin = Admin();
        var types = await admin.Documents.TypesAsync();
        Assert.Equal(StaffDocumentTypeSeed.Approved.Select(a => a.Name), types.OrderBy(t => t.SortOrder).Select(t => t.Name));
        Assert.DoesNotContain(types, t => t.IsRequired);                                                // nothing required until the school decides
    }

    [Fact]
    public async Task The_document_categories_are_exactly_the_nine_approved_in_order_and_none_can_be_added()
    {
        string[] approved =
        [
            "Avatar", "ID Copy", "Contract", "Graduation Certificate", "Birth Certificate", "Military Certificate",
            "Labor Office Notice", "Social Insurance Print", "Criminal Record",
        ];
        using var admin = Admin();
        var types = (await admin.Documents.TypesAsync()).OrderBy(t => t.SortOrder).ToList();
        Assert.Equal(approved, types.Select(t => t.Name));
        Assert.Equal("Criminal Record", types[^1].Name);                                                // the last category
        Assert.All(types, t => Assert.True(t.IsActive, t.Name));
        foreach (var excluded in new[] { "Medical", "Other", "Professional", "Experience", "Certificates", "All categories" })
            Assert.DoesNotContain(types, t => t.Name.Contains(excluded, StringComparison.OrdinalIgnoreCase));
        // Documents keep their category across the change: the same document kept its id.
        Assert.Equal("ID Copy", types.Single(t => t.Id == 1).Name);
        Assert.Equal("Contract", types.Single(t => t.Id == 2).Name);
        Assert.Equal("Criminal Record", types.Single(t => t.Id == 8).Name);

        var added = await admin.Documents.SaveTypeAsync(new StaffDocumentTypeForm { Name = "Medical Documents" });
        Assert.False(added.Succeeded);                                                                  // no category can be added
        var avatar = types[0];
        // An edit keeps the approved name, place and use: the form cannot rename, reorder or retire a category.
        var edited = await admin.Documents.SaveTypeAsync(new StaffDocumentTypeForm { Id = avatar.Id, Name = "Medical Documents", Description = avatar.Description,
            Audience = avatar.Audience, IsRequired = true, SortOrder = 999, IsActive = false });
        Assert.True(edited.Succeeded);
        var saved = await admin.Db.StaffDocumentTypes.AsNoTracking().SingleAsync(t => t.Id == avatar.Id);
        Assert.Equal(("Avatar", 10, true, true), (saved.Name, saved.SortOrder, saved.IsActive, saved.IsRequired));
        await admin.Documents.SaveTypeAsync(new StaffDocumentTypeForm { Id = avatar.Id, Description = avatar.Description, Audience = avatar.Audience });   // back to optional

        // The database itself refuses a tenth category.
        admin.Db.StaffDocumentTypes.Add(new StaffDocumentType { Name = "Extra " + DbFixture.Unique() });
        await Assert.ThrowsAsync<DbUpdateException>(() => admin.Db.SaveChangesAsync());

        var client = fx.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/hr/documents/categories/new")).StatusCode);
        var page = await (await client.GetAsync("/hr/documents/categories")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Add category", page);

        // The Documents Center shows the nine folders, in order, each opening its own category page — no "All categories".
        var center = await (await client.GetAsync("/hr/documents")).Content.ReadAsStringAsync();
        var folders = System.Text.RegularExpressions.Regex.Matches(center, "data-doc-folder=\"(\\d+)\"").Select(m => int.Parse(m.Groups[1].Value)).ToList();
        Assert.Equal(types.Select(t => t.Id), folders);
        Assert.DoesNotContain("All categories", center);
        Assert.DoesNotContain("name=\"type\"", center);                                              // no category dropdown either
        foreach (var t in types) Assert.Contains($"href=\"/hr/documents/category/{t.Id}\"", center);
    }

    [Fact]
    public async Task A_category_page_lists_every_staff_member_with_their_document_and_allowed_actions()
    {
        var (dept, team) = await DepartmentAsync(3);
        using (var me = Staff(team[0])) Assert.True((await UploadAsync(me, team[0], typeId: 1)).Succeeded);     // ID Copy, awaiting verification
        await GrantAsync(team[1], HrScope.Department, HrPermission.DocumentsVerify);
        using (var admin = Admin())
        {
            var page = (await admin.Documents.CategoryAsync(1, new StaffDocumentQuery { Department = dept.ToString() }))!;
            Assert.Equal("ID Copy", page.Folder.Name);
            Assert.Equal(3, page.StaffInView);
            Assert.Equal((1, 1, 0), (page.WithDocument, page.Pending, page.Verified));
            var mine = page.Rows.Single(r => r.StaffId == team[0]);
            Assert.Equal("contract.pdf", mine.Latest!.FileName);
            Assert.Equal(StaffDocumentStatus.Pending, mine.Latest.Status);
            Assert.True(mine.Rights.Verify && mine.Rights.Upload);                                      // the Super Admin may verify and upload
            Assert.Equal([team[0]], (await admin.Documents.CategoryAsync(1, new StaffDocumentQuery { Department = dept.ToString(), State = "pending" }))!.Rows.Select(r => r.StaffId));
            Assert.Equal(2, (await admin.Documents.CategoryAsync(1, new StaffDocumentQuery { Department = dept.ToString(), State = "none" }))!.Rows.Count);
            Assert.Empty((await admin.Documents.CategoryAsync(2, new StaffDocumentQuery { Department = dept.ToString(), State = "uploaded" }))!.Rows);   // nothing in Contract
            Assert.Null(await admin.Documents.CategoryAsync(99, new StaffDocumentQuery()));
        }
        using (var verifier = Staff(team[1]))
        {
            var page = (await verifier.Documents.CategoryAsync(1, new StaffDocumentQuery()))!;
            Assert.Equal(team.OrderBy(x => x), page.Rows.Select(r => r.StaffId).OrderBy(x => x));       // only the department in the grant's scope
            Assert.True(page.Rows.Single(r => r.StaffId == team[0]).Rights.Verify);
            Assert.False(page.Rows.Single(r => r.StaffId == team[1]).Rights.Verify);                    // nobody verifies their own
            Assert.False(page.Rows.Single(r => r.StaffId == team[0]).Rights.Upload);                    // verify does not mean upload
        }
        using (var nobody = Staff(team[2])) Assert.Null(await nobody.Documents.CategoryAsync(1, new StaffDocumentQuery()));

        var client = fx.Factory.CreateClient();
        var html = await (await client.GetAsync($"/hr/documents/category/1?department={dept}")).Content.ReadAsStringAsync();
        Assert.Contains("<h1 class=\"page-title\" dir=\"auto\">ID Copy</h1>", html);
        Assert.Contains("Expiry date", html);                                                           // ID Copy carries an expiry date
        Assert.Contains($"/hr/documents/staff/{team[1]}/upload?type=1", html);                          // upload where nothing is uploaded
        Assert.Contains("/review", html);                                                               // verify the pending one
        Assert.Contains("href=\"/hr/documents\"", html);                                              // back to the Documents Center
        var contract = await (await client.GetAsync($"/hr/documents/category/2?department={dept}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Expiry date", contract);
        var old = await fx.Factory.CreateClient(new() { AllowAutoRedirect = false }).GetAsync($"/hr/documents?type=8&department={dept}");
        Assert.Equal(HttpStatusCode.Redirect, old.StatusCode);                                          // earlier folder links open the category page
        Assert.Equal($"/hr/documents/category/8?department={dept}", old.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/hr/documents/category/99")).StatusCode);
    }

    [Fact]
    public async Task A_document_folder_narrows_the_documents_center_to_its_category()
    {
        var (dept, team) = await DepartmentAsync(2);
        using (var me = Staff(team[0])) Assert.True((await UploadAsync(me, team[0], typeId: 6)).Succeeded);
        using var admin = Admin();
        var all = (await admin.Documents.IndexAsync(new StaffDocumentQuery { Department = dept.ToString() }))!;
        Assert.Equal(9, all.Folders.Count);
        Assert.Equal(1, all.Folders.Single(f => f.Id == 6).Documents);
        Assert.Equal(1, all.Folders.Single(f => f.Id == 6).Staff);
        var notice = (await admin.Documents.IndexAsync(new StaffDocumentQuery { Department = dept.ToString(), Type = 6 }))!;
        Assert.Equal("Labor Office Notice", notice.Folder!.Name);
        Assert.Equal(1, notice.Totals.Documents);
        var contracts = (await admin.Documents.IndexAsync(new StaffDocumentQuery { Department = dept.ToString(), Type = 2, State = "none" }))!;
        Assert.Equal(2, contracts.Rows.Count);                                                          // nobody has a contract here
    }

    [Fact]
    public async Task The_upload_form_takes_its_category_from_where_it_was_opened_and_asks_only_for_the_file()
    {
        var (_, team) = await DepartmentAsync(1);
        var client = fx.Factory.CreateClient();
        foreach (var (type, name, expiry) in new[] { (3, "Avatar", false), (1, "ID Copy", true), (9, "Social Insurance Print", false), (8, "Criminal Record", true) })
        {
            var html = await (await client.GetAsync($"/hr/documents/staff/{team[0]}/upload?type={type}")).Content.ReadAsStringAsync();
            Assert.Contains($"<input type=\"hidden\" name=\"TypeId\" value=\"{type}\" />", html);           // the category is fixed…
            Assert.Contains($"<span dir=\"auto\">{name}</span>", html);                                     // …and shown as a label
            Assert.DoesNotContain("<select", html);                                                         // no category dropdown
            foreach (var removed in new[] { "name=\"Title\"", "name=\"DocumentNumber\"", "name=\"IssueDate\"", "name=\"Notes\"" })
                Assert.DoesNotContain(removed, html);
            Assert.Equal(expiry, html.Contains("name=\"ExpiryDate\""));                                   // expiry only where the category carries one
            Assert.Contains($"data-max=\"{TaskAttachmentRules.MaxBytes}\"", html);                          // the drop zone checks the server's limit
            Assert.Contains($"data-accept=\"{TaskAttachmentRules.Accept}\"", html);
            Assert.DoesNotContain("validation-summary-errors", html);                                       // no error box until there is an error
            Assert.Contains("Mark as verified now (I have checked the original)", html);                     // the Super Admin may verify
        }
        // Without a category the form does not open: Upload is pressed on a category.
        var none = await fx.Factory.CreateClient(new() { AllowAutoRedirect = false }).GetAsync($"/hr/documents/staff/{team[0]}/upload");
        Assert.Equal(HttpStatusCode.Redirect, none.StatusCode);
        Assert.Equal($"/hr/documents/staff/{team[0]}", none.Headers.Location!.OriginalString);
        var staffPage = await (await client.GetAsync($"/hr/documents/staff/{team[0]}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain($"href=\"/hr/documents/staff/{team[0]}/upload\"", staffPage);                // every Upload names its category
        Assert.Contains($"/hr/documents/staff/{team[0]}/upload?type=3", staffPage);

        // The upload date and time come from the server; a new file keeps the document's details and its category.
        using var admin = Admin();
        var before = DateTime.UtcNow.AddMinutes(-1);
        using (var first = Pdf())
        {
            var up = await admin.Documents.UploadAsync(new StaffDocumentForm { StaffMemberId = team[0], TypeId = 3, Title = "Portrait", DocumentNumber = "P-1", Notes = "From HR" },
                "portrait.pdf", first.Length, first);
            Assert.True(up.Succeeded, string.Join("; ", up.Errors.Select(e => e.Value)));
            using var second = Pdf();
            var replaced = await admin.Documents.UploadAsync(new StaffDocumentForm { TypeId = 9 }, "portrait-2.pdf", second.Length, second, up.EntityId);
            Assert.True(replaced.Succeeded, string.Join("; ", replaced.Errors.Select(e => e.Value)));
            var now = await admin.Db.StaffDocuments.AsNoTracking().SingleAsync(d => d.Id == replaced.EntityId);
            Assert.Equal((3, "Portrait", "P-1", "From HR"), (now.StaffDocumentTypeId, now.Title, now.DocumentNumber, now.Notes));   // a replace never moves category
            Assert.True(now.UploadedAt >= before && now.UploadedAt <= DateTime.UtcNow.AddMinutes(1));
            Assert.Equal(up.EntityId, (await admin.Db.StaffDocuments.AsNoTracking().SingleAsync(d => d.ReplacedById == now.Id)).Id);   // the earlier file stays in the history
        }
        // Someone without the verify permission cannot mark their own upload verified.
        using var me = Staff(team[0]);
        using var mine = Pdf();
        var own = await me.Documents.UploadAsync(new StaffDocumentForm { StaffMemberId = team[0], TypeId = 2, Verified = true }, "contract.pdf", mine.Length, mine);
        Assert.Equal(StaffDocumentStatus.Pending, (await me.Db.StaffDocuments.AsNoTracking().SingleAsync(d => d.Id == own.EntityId)).Status);
    }

    // ------------------------------------------------------------------ requests

    [Fact]
    public async Task A_request_is_decided_by_a_reviewer_in_scope_never_by_the_requester_and_keeps_its_history()
    {
        var (_, team) = await DepartmentAsync(2);
        var (_, other) = await DepartmentAsync(1);
        int requester = team[0], reviewer = team[1], outsider = other[0];
        await GrantAsync(reviewer, HrScope.Department, HrPermission.RequestsReview);
        await GrantAsync(requester, HrScope.WholeSchool, HrPermission.RequestsReview);                 // even with the permission…

        int id;
        using (var me = Staff(requester))
        {
            var r = await me.Requests.SubmitAsync(new HrRequestForm { Type = HrRequestType.EmploymentDocument, DocumentTypeId = 6, Subject = "Labor office notice" });
            Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => e.Value)));
            id = r.EntityId!.Value;
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => me.Requests.DecideAsync(id, HrDecision.Approve, null));   // …not their own
            Assert.False((await me.Requests.GetAsync(id))!.CanDecide);
        }

        using (var o = Staff(outsider))
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => o.Requests.DecideAsync(id, HrDecision.Approve, null));     // outside the scope

        using (var h = Staff(reviewer))
        {
            Assert.False((await h.Requests.DecideAsync(id, HrDecision.Return, null)).Succeeded);       // a note is required
            Assert.True((await h.Requests.DecideAsync(id, HrDecision.Return, "Which employer should it be addressed to?")).Succeeded);
            Assert.False((await h.Requests.DecideAsync(id, HrDecision.Approve, null)).Succeeded);      // waiting for the requester
        }

        using (var me = Staff(requester))
        {
            var again = await me.Requests.ResubmitAsync(id, new HrRequestForm { Type = HrRequestType.EmploymentDocument, DocumentTypeId = 6, Subject = "Labor office notice", Details = "To whom it may concern." });
            Assert.True(again.Succeeded, string.Join("; ", again.Errors.Select(e => e.Value)));
        }

        using (var h = Staff(reviewer))
        {
            Assert.True((await h.Requests.DecideAsync(id, HrDecision.Approve, null)).Succeeded);
            var d = (await h.Requests.GetAsync(id))!;
            Assert.Equal(HrRequestStatus.Approved, d.Row.Status);
            Assert.Equal(reviewer, await h.Db.HrRequests.Where(r => r.Id == id).Select(r => r.DecidedByStaffId).SingleAsync());
            Assert.Equal([HrRequestAction.Submitted, HrRequestAction.Returned, HrRequestAction.Resubmitted, HrRequestAction.Approved], d.Events.Select(e => e.Action));
        }

        using (var me = Staff(requester))
            Assert.False((await me.Requests.WithdrawAsync(id, null)).Succeeded);                       // already decided
    }

    [Fact]
    public async Task Requests_are_made_by_a_staff_member_for_themselves()
    {
        using var admin = Admin();                                                                      // no staff record
        Assert.False((await admin.Requests.SubmitAsync(new HrRequestForm { Subject = "Anything" })).Succeeded);
    }

    // ------------------------------------------------------------------ work plans and reports

    [Fact]
    public async Task Work_plans_read_the_modules_and_never_write_attendance()
    {
        var (dept, team) = await DepartmentAsync(2);
        using (var none = Staff(team[0])) Assert.Null(await none.WorkPlans.DayAsync(new WorkPlanQuery()));
        await GrantAsync(team[0], HrScope.Department, HrPermission.WorkPlansView);

        using var h = Staff(team[0]);
        var before = await h.Db.StaffAttendance.CountAsync();
        var day = (await h.WorkPlans.DayAsync(new WorkPlanQuery { Department = dept.ToString() }))!;
        Assert.Equal(team.Order(), day.Rows.Select(r => r.StaffId).Order());
        var week = await h.WorkPlans.WeekAsync(team[1], SchoolWeek.StartOf(SchoolWeek.Today));
        Assert.NotNull(week);
        Assert.Equal(before, await h.Db.StaffAttendance.CountAsync());                                 // a plan is not attendance
    }

    [Fact]
    public async Task The_requests_report_counts_each_request_once_within_the_scope_and_exports()
    {
        var (dept, team) = await DepartmentAsync(2);
        var (_, other) = await DepartmentAsync(1);
        await GrantAsync(team[1], HrScope.Department, HrPermission.ReportsView, HrPermission.ReportsExport, HrPermission.RequestsReview);
        int approved;
        using (var me = Staff(team[0]))
        {
            approved = (await me.Requests.SubmitAsync(new HrRequestForm { Subject = "First" })).EntityId!.Value;
            Assert.True((await me.Requests.SubmitAsync(new HrRequestForm { Type = HrRequestType.Workload, Subject = "Second" })).Succeeded);
        }
        using (var o = Staff(other[0])) Assert.True((await o.Requests.SubmitAsync(new HrRequestForm { Subject = "Other department" })).Succeeded);
        using (var h = Staff(team[1])) Assert.True((await h.Requests.DecideAsync(approved, HrDecision.Approve, null)).Succeeded);

        using (var h = Staff(team[1]))
        {
            var report = (await h.Reports.BuildAsync(new HrReportQuery { Report = "requests" }))!;
            string Tile(string label) => report.Tiles.Single(t => t.Label == label).Value;
            Assert.Equal("2", Tile("Total requests"));                                                  // the other department is outside the scope
            Assert.Equal("1", Tile("Pending"));
            Assert.Equal("1", Tile("Approved"));
            Assert.False(report.WholeSchool);

            var excel = fx.Factory.Services.GetRequiredService<IExcelExportService>().HrReport(report, "Test School");
            using var wb = new XLWorkbook(new MemoryStream(excel));
            Assert.Equal("Summary", wb.Worksheets.First().Name);
            Assert.True(wb.Worksheets.Count > 1);
        }

        using (var nobody = Staff(other[0])) Assert.Null(await nobody.Reports.BuildAsync(new HrReportQuery { Report = "requests" }));
        _ = dept;
    }

    [Fact]
    public async Task Every_report_builds_for_the_super_admin_without_invented_figures()
    {
        using var admin = Admin();
        foreach (var (key, _, _) in HrReportQuery.Reports)
        {
            var report = await admin.Reports.BuildAsync(new HrReportQuery { Report = key });
            Assert.NotNull(report);
            Assert.True(report!.WholeSchool, key);
        }
        var hours = (await admin.Reports.BuildAsync(new HrReportQuery { Report = "hours" }))!;
        Assert.NotNull(hours.Unavailable);                                                              // logged hours: no departure times exist
    }

    // ------------------------------------------------------------------ pages

    [Fact]
    public async Task Every_hr_page_opens_in_administration_mode()
    {
        var (_, team) = await DepartmentAsync(1);
        var client = fx.Factory.CreateClient();
        var pages = new List<string>
        {
            "/hr", "/hr/overview", "/hr/documents", "/hr/documents/category/8", "/hr/documents/category/3", "/hr/documents/categories", "/hr/documents/categories/1/edit", $"/hr/documents/staff/{team[0]}", $"/hr/documents/staff/{team[0]}/upload?type=3", $"/hr/documents/staff/{team[0]}/upload?type=1",
            "/hr/requests", "/hr/requests?status=all", "/hr/requests/mine", "/hr/requests/new", "/hr/work-plans", $"/hr/work-plans/staff/{team[0]}", "/hr/permissions",
            $"/hr/permissions?person={team[0]}",
        };
        pages.AddRange(HrReportQuery.Reports.Select(r => $"/hr/reports?report={r.Key}"));
        foreach (var page in pages)
        {
            var response = await client.GetAsync(page);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page}: {(int)response.StatusCode}");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(!body.Contains("@Ui.", StringComparison.Ordinal), $"{page}: Razor code shown as text");
        }
        var excel = await client.GetAsync("/hr/reports/excel?report=staff");
        Assert.Equal(HttpStatusCode.OK, excel.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", excel.Content.Headers.ContentType?.MediaType);

        foreach (var page in new[] { "/hr", "/hr/overview", "/hr/documents", "/hr/requests", "/hr/work-plans", "/hr/reports", "/hr/permissions" })
        {
            var html = await (await client.GetAsync(page)).Content.ReadAsStringAsync();
            var main = html[html.IndexOf("<main", StringComparison.Ordinal)..];                         // the page, without the app's own sidebar
            var text = System.Text.RegularExpressions.Regex.Replace(main, "<[^>]+>", " ");                // what people read, not icon names
            foreach (var excluded in new[] { "Payroll", "Calendar", "HR Assistant", "Subscription" })
                Assert.True(!text.Contains(excluded, StringComparison.OrdinalIgnoreCase), $"{page}: {excluded}");   // excluded from HR
        }
    }

    [Fact]
    public async Task The_hr_landing_page_is_navigation_cards_and_each_card_opens_its_own_page()
    {
        var client = fx.Factory.CreateClient();                                                         // Administration mode: the Super Admin
        var html = await (await client.GetAsync("/hr")).Content.ReadAsStringAsync();
        var cards = System.Text.RegularExpressions.Regex.Matches(html, "<a class=\"hr-card hr-card--[\\w-]+\" href=\"([^\"]+)\" data-hr-card=\"([\\w-]+)\"")
            .ToDictionary(m => m.Groups[2].Value, m => m.Groups[1].Value);
        Assert.Equal(["overview", "documents", "requests", "work-plans", "reports", "organization", "permissions"], cards.Keys);   // the seven cards, in order
        Assert.Equal("/hr/overview", cards["overview"]);
        Assert.Equal("/hr/documents", cards["documents"]);
        Assert.Equal("/hr/requests", cards["requests"]);
        Assert.Equal("/hr/work-plans", cards["work-plans"]);
        Assert.Equal("/hr/reports", cards["reports"]);
        Assert.Equal("/management/org-chart", cards["organization"]);
        Assert.Equal("/hr/permissions", cards["permissions"]);
        Assert.DoesNotContain("data-list-filter", html);                                                // cards only: the dashboard is its own page
        Assert.DoesNotContain("id=\"hr-body\"", html);
        Assert.DoesNotContain("segmented", html[html.IndexOf("<main", StringComparison.Ordinal)..]);   // no HR submenu
        foreach (var href in cards.Values)
            Assert.True((await client.GetAsync(href)).StatusCode == HttpStatusCode.OK, href);
    }

    [Fact]
    public async Task The_landing_page_shows_only_the_sections_a_person_holds()
    {
        var (_, team) = await DepartmentAsync(2);
        await GrantAsync(team[0], HrScope.Department, HrPermission.RequestsReview);
        using (var me = Staff(team[1])) Assert.True((await me.Requests.SubmitAsync(new HrRequestForm { Subject = "Landing count" })).Succeeded);
        using var h = As(new User(team[0]));
        var home = await new HrHomeService(h.Db, h.Access, new User(team[0]), h.Scope.ServiceProvider.GetRequiredService<IOptionsMonitor<SchoolManagement.Web.Services.Accounts.AccountOptions>>(),
            h.Scope.ServiceProvider.GetRequiredService<SchoolManagement.Web.Services.Accounts.IStaffAccessEvaluator>()).BuildAsync();
        var sections = home.Groups.Single(g => g.Key == "hr").Cards.Select(c => c.Key).ToList();
        // Nothing else was given. Organization is the school's own page with its own rule (open to everyone while sign-in is off).
        Assert.Equal(["requests"], sections.Where(k => k != "organization"));
        Assert.Equal("1 awaiting decision", home.Groups.Single(g => g.Key == "hr").Cards[0].Meta);
        Assert.Contains(home.Groups.Single(g => g.Key == "mine").Cards, c => c.Href == $"/hr/documents/staff/{team[0]}");
        Assert.Equal(1, home.Attention!.Single().Count);
    }

    [Fact]
    public async Task Working_as_a_staff_member_opens_only_their_own_documents_and_requests()
    {
        var (_, team) = await DepartmentAsync(2);
        var client = fx.ClientAs(fx.Factory, team[0], follow: false);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/hr/documents/staff/{team[0]}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/hr/requests/mine")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/hr/documents/staff/{team[1]}")).StatusCode);
        foreach (var page in new[] { "/hr", "/hr/overview", "/hr/documents", "/hr/requests", "/hr/work-plans", "/hr/reports", "/hr/permissions", "/hr/documents/categories" })
            Assert.True((await client.GetAsync(page)).StatusCode == HttpStatusCode.Forbidden, page);
    }
}
