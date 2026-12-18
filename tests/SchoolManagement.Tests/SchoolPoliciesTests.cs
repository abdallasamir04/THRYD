using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.SchoolPolicies;

namespace SchoolManagement.Tests;

/// <summary>
/// School Policies (School Administration) on the test database only: the sidebar order (Health &amp; Clinic, Student Affairs,
/// School Policies, then the two modules not built yet; no School QA, no "Coming next"); the policy life cycle (draft →
/// published → draft / archived → draft) with its history; search and filters; checked attachments; safe rendering of the
/// text; and permissions (the Super Admin holds all of them, a staff member only what is given, everyone reads published
/// policies only).
/// </summary>
[Collection("db")]
public sealed class SchoolPoliciesTests(DbFixture fx)
{
    // ------------------------------------------------------------------ helpers

    private sealed class User(int? staffId, bool superAdmin = false) : ICurrentUser
    {
        public string? Name => superAdmin ? null : $"Staff {staffId}";
        public int? StaffId => staffId;
        public bool IsVerified => true;
        public bool IsSuperAdmin => superAdmin;
    }

    private sealed record Host(IServiceScope Scope, SchoolDbContext Db, SchoolPolicyService Policies, ModuleGrantService Grants, ISchoolPolicyAccess Access) : IDisposable
    {
        public void Dispose() => Scope.Dispose();
    }

    private Host As(ICurrentUser user)
    {
        var scope = fx.Factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var access = new SchoolPolicyAccess(new ModuleAccess(db, user));
        var policies = new SchoolPolicyService(db, access, new SerialNumberService(db), new ModuleActivityLog(db, user), user, sp.GetRequiredService<SchoolPolicyFiles>());
        return new Host(scope, db, policies, new ModuleGrantService(db, user), access);
    }

    private Host Admin() => As(new User(null, superAdmin: true));
    private Host Staff(int id) => As(new User(id));

    private static void Ok(ServiceResult r) => Assert.True(r.Succeeded, string.Join("; ", r.Errors.Select(e => $"{e.Key}: {e.Value}")));

    private static string Sidebar(string html) => html[..html.IndexOf("</aside>", StringComparison.Ordinal)];

    private async Task GrantAsync(int staffId, params SchoolPolicyPermission[] permissions)
    {
        using var admin = Admin();
        Ok(await admin.Grants.GrantAsync(SchoolPolicyCatalog.Catalog, new ModuleGrantForm
        {
            GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staffId, Permissions = permissions.Select(p => (int)p).ToList(),
        }));
    }

    /// <summary>A new draft policy by the Super Admin, in a new category; returns its id and its unique title word.</summary>
    private async Task<(int Id, string Word)> DraftAsync(DateOnly? effective = null, DateOnly? review = null)
    {
        var word = "Pol" + DbFixture.Unique();
        using var admin = Admin();
        var r = await admin.Policies.SaveAsync(new PolicyForm
        {
            Title = $"Mobile phones {word}", NewCategory = "Category " + word, Summary = "When students may use phones.",
            Content = "# Scope\nAll students.\n\n- Phones off in class\n- Kept in bags", EffectiveDate = effective, ReviewDate = review,
        });
        Ok(r);
        return (r.EntityId!.Value, word);
    }

    private static async Task<string> VersionAsync(Host h, int id) =>
        Convert.ToBase64String(await h.Db.SchoolPolicies.AsNoTracking().Where(p => p.Id == id).Select(p => p.RowVersion).FirstAsync());

    // ------------------------------------------------------------------ sidebar

    [Fact]
    public async Task The_sidebar_lists_the_school_administration_modules_in_the_new_order_without_school_qa()
    {
        var sidebar = Sidebar(await fx.Factory.CreateClient().GetStringAsync("/"));
        string[] ordered = ["Health &amp; Clinic", "Student Affairs", "School Policies", "Inventory &amp; Assets", "Finance"];
        var at = ordered.Select(l => sidebar.IndexOf($"<span>{l}</span>", StringComparison.Ordinal)).ToList();
        Assert.True(at.All(i => i > 0) && at.SequenceEqual(at.Order()), string.Join(",", at));
        // School Policies is a working link now (no "Soon"); the two modules not built yet stay muted, together below a divider.
        Assert.Contains("href=\"/school-policies\"", sidebar);
        Assert.Matches("<li class=\"nav__planned-start\">\\s*<span class=\"nav__link nav__link--planned\" aria-disabled=\"true\">\\s*<svg[^>]*><use href=\"#i-layers\">", sidebar);
        Assert.Equal(2, Regex.Matches(sidebar, "<span class=\"nav__soon\">Soon").Count);
        // School QA and its "Coming next" group are gone (heading, collapse control and list).
        Assert.DoesNotContain("School QA", sidebar);
        Assert.DoesNotContain("Coming next", sidebar);
        Assert.DoesNotContain("nav-coming-next", sidebar);
        Assert.Contains("href=\"/student-affairs\"", sidebar);
    }

    [Theory]
    [InlineData("/school-policies")]
    [InlineData("/school-policies/new")]
    [InlineData("/school-policies/categories")]
    [InlineData("/school-policies/permissions")]
    public async Task School_policies_pages_render_for_the_super_admin(string url)
    {
        var response = await fx.Factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("href=\"/school-policies\" aria-current=\"page\"", Sidebar(html));
    }

    // ------------------------------------------------------------------ life cycle

    [Fact]
    public async Task A_policy_goes_from_draft_to_published_to_draft_to_archived_and_back_with_its_history()
    {
        var (id, word) = await DraftAsync();
        using var admin = Admin();
        var p = await admin.Db.SchoolPolicies.AsNoTracking().Include(x => x.Category).FirstAsync(x => x.Id == id);
        Assert.Equal(SchoolPolicyStatus.Draft, p.Status);
        Assert.Matches(@"^POL-\d{4}-\d{4}$", p.Reference);
        Assert.Equal("Category " + word, p.Category.Name);
        Assert.Equal(1, p.Revision);

        // Publishing needs the effective date.
        var refused = await admin.Policies.PublishAsync(id, await VersionAsync(admin, id));
        Assert.False(refused.Succeeded);
        Assert.Contains("effective date", refused.Errors[0].Value);

        // Edit: the effective date and a review date; the revision counts up; an old version is refused.
        var stale = await VersionAsync(admin, id);
        var form = (await admin.Policies.EditFormAsync(id))!;
        form.EffectiveDate = new DateOnly(2026, 9, 1);
        form.ReviewDate = new DateOnly(2027, 8, 31);
        form.Title = $"Mobile phone policy {word}";
        Ok(await admin.Policies.SaveAsync(form));
        form.Version = stale;
        var conflict = await admin.Policies.SaveAsync(form);
        Assert.False(conflict.Succeeded);
        Assert.Contains("Someone else changed", conflict.Errors[0].Value);

        // A review date before the effective date is refused.
        var bad = (await admin.Policies.EditFormAsync(id))!;
        bad.ReviewDate = new DateOnly(2026, 1, 1);
        Assert.False((await admin.Policies.SaveAsync(bad)).Succeeded);

        Ok(await admin.Policies.PublishAsync(id, await VersionAsync(admin, id)));
        p = await admin.Db.SchoolPolicies.AsNoTracking().FirstAsync(x => x.Id == id);
        Assert.Equal(SchoolPolicyStatus.Published, p.Status);
        Assert.Equal(2, p.Revision);
        Assert.NotNull(p.PublishedAt);

        Ok(await admin.Policies.UnpublishAsync(id, await VersionAsync(admin, id)));
        Assert.Equal(SchoolPolicyStatus.Draft, (await admin.Db.SchoolPolicies.AsNoTracking().FirstAsync(x => x.Id == id)).Status);

        Ok(await admin.Policies.ArchiveAsync(id, await VersionAsync(admin, id)));
        p = await admin.Db.SchoolPolicies.AsNoTracking().FirstAsync(x => x.Id == id);
        Assert.Equal(SchoolPolicyStatus.Archived, p.Status);
        Assert.NotNull(p.ArchivedAt);
        // An archived policy is not edited or published; it is restored to draft first.
        var archivedEdit = (await admin.Policies.EditFormAsync(id))!;
        Assert.False((await admin.Policies.SaveAsync(archivedEdit)).Succeeded);
        Assert.False((await admin.Policies.PublishAsync(id, await VersionAsync(admin, id))).Succeeded);
        Ok(await admin.Policies.RestoreAsync(id, await VersionAsync(admin, id)));
        Assert.Equal(SchoolPolicyStatus.Draft, (await admin.Db.SchoolPolicies.AsNoTracking().FirstAsync(x => x.Id == id)).Status);

        // The history has every step, newest first; nothing was deleted.
        var actions = (await admin.Db.ModuleActivities.AsNoTracking()
            .Where(a => a.Module == ErpModule.SchoolPolicies && a.RecordType == SchoolPolicyService.RecordType && a.RecordId == id)
            .OrderBy(a => a.Id).Select(a => a.Action).ToListAsync());
        Assert.Equal(["Created", "Edited", "Published", "Unpublished", "Archived", "Restored"], actions);
        Assert.Equal(1, await admin.Db.SchoolPolicies.CountAsync(x => x.Id == id));
    }

    [Fact]
    public async Task Search_category_status_and_review_filters_find_the_right_policies()
    {
        var today = SchoolTime.Current.Today;
        var (due, word) = await DraftAsync(today.AddDays(-30), today.AddDays(10));
        var (later, word2) = await DraftAsync(today.AddDays(-30), today.AddDays(200));
        using var admin = Admin();
        Ok(await admin.Policies.PublishAsync(later, await VersionAsync(admin, later)));

        var bySearch = await admin.Policies.ListAsync(new PolicyQuery { Search = word });
        Assert.Equal([due], bySearch.Rows.Select(r => r.Id));
        // The search reads the text too.
        var byText = await admin.Policies.ListAsync(new PolicyQuery { Search = "Kept in bags" });
        Assert.Contains(byText.Rows, r => r.Id == due);

        var category = await admin.Db.SchoolPolicies.Where(p => p.Id == later).Select(p => p.CategoryId).FirstAsync();
        Assert.Equal([later], (await admin.Policies.ListAsync(new PolicyQuery { Category = category })).Rows.Select(r => r.Id));

        var drafts = await admin.Policies.ListAsync(new PolicyQuery { Status = SchoolPolicyStatus.Draft });
        Assert.Contains(drafts.Rows, r => r.Id == due);
        Assert.DoesNotContain(drafts.Rows, r => r.Id == later);

        var reviewDue = await admin.Policies.ListAsync(new PolicyQuery { Review = "due" });
        Assert.Contains(reviewDue.Rows, r => r.Id == due);
        Assert.DoesNotContain(reviewDue.Rows, r => r.Id == later);
        Assert.True(reviewDue.ReviewDue >= 1);

        var titleOrder = await admin.Policies.ListAsync(new PolicyQuery { Sort = PolicySort.Title });
        Assert.Equal(titleOrder.Rows.Select(r => r.Title).Order(StringComparer.OrdinalIgnoreCase).ToList(), titleOrder.Rows.Select(r => r.Title).ToList(), StringComparer.OrdinalIgnoreCase);
        _ = word2;
    }

    // ------------------------------------------------------------------ permissions

    [Fact]
    public async Task Staff_read_published_policies_only_and_manage_nothing_until_the_super_admin_gives_it()
    {
        var (draft, _) = await DraftAsync(new DateOnly(2026, 9, 1));
        var (published, word) = await DraftAsync(new DateOnly(2026, 9, 1));
        using (var admin = Admin()) Ok(await admin.Policies.PublishAsync(published, await VersionAsync(admin, published)));

        var (staff, _) = await fx.NewTeacherAsync();
        using (var h = Staff(staff))
        {
            Assert.False(await h.Access.ManagesAsync());
            var list = await h.Policies.ListAsync(new PolicyQuery());
            Assert.All(list.Rows, r => Assert.Equal(SchoolPolicyStatus.Published, r.Status));
            Assert.Contains(list.Rows, r => r.Id == published);
            Assert.DoesNotContain(list.Rows, r => r.Id == draft);
            // A status filter is ignored for readers: drafts never show.
            Assert.DoesNotContain((await h.Policies.ListAsync(new PolicyQuery { Status = SchoolPolicyStatus.Draft })).Rows, r => r.Id == draft);
            Assert.NotNull(await h.Policies.DetailsAsync(published));
            Assert.Null(await h.Policies.DetailsAsync(draft));
            Assert.Empty((await h.Policies.DetailsAsync(published))!.Timeline);   // the history is for policy managers

            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Policies.NewFormAsync());
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Policies.SaveAsync(new PolicyForm { Title = "X", NewCategory = "Y", Summary = "S", Content = "C" }));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Policies.PublishAsync(draft, null));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Policies.ArchiveAsync(published, null));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => h.Policies.CategoriesAsync());
            // Only the Super Admin gives permissions.
            var selfGrant = await h.Grants.GrantAsync(SchoolPolicyCatalog.Catalog, new ModuleGrantForm
            {
                GranteeKind = HrGranteeKind.StaffMember, StaffMemberId = staff, Permissions = [(int)SchoolPolicyPermission.Manage],
            });
            Assert.False(selfGrant.Succeeded);
        }

        // "Add and edit policies" only: drafts are visible and editable, publishing is still refused.
        await GrantAsync(staff, SchoolPolicyPermission.Manage);
        using (var h = Staff(staff))
        {
            Assert.NotNull(await h.Policies.DetailsAsync(draft));
            var form = (await h.Policies.EditFormAsync(draft))!;
            form.Summary = "Edited by the policy editor " + word;
            Ok(await h.Policies.SaveAsync(form));
            Assert.Equal("Staff " + staff, await h.Db.SchoolPolicies.Where(p => p.Id == draft).Select(p => p.UpdatedBy).FirstAsync());
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(async () => await h.Policies.PublishAsync(draft, await VersionAsync(h, draft)));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(async () => await h.Policies.ArchiveAsync(draft, await VersionAsync(h, draft)));
        }

        // "Publish policies" too: now the staff member publishes.
        await GrantAsync(staff, SchoolPolicyPermission.Publish);
        using (var h = Staff(staff))
        {
            Ok(await h.Policies.PublishAsync(draft, await VersionAsync(h, draft)));
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(async () => await h.Policies.ArchiveAsync(draft, await VersionAsync(h, draft)));
        }
    }

    [Fact]
    public async Task Over_http_a_staff_member_without_permissions_reads_but_cannot_open_the_management_pages()
    {
        var (published, word) = await DraftAsync(new DateOnly(2026, 9, 1));
        var (draft, _) = await DraftAsync();
        using (var admin = Admin()) Ok(await admin.Policies.PublishAsync(published, await VersionAsync(admin, published)));
        var (staff, _) = await fx.NewTeacherAsync();
        var client = fx.ClientAs(fx.Factory, staff, follow: false);

        var list = await client.GetAsync("/school-policies?search=" + word);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var html = await list.Content.ReadAsStringAsync();
        Assert.Contains($"href=\"/school-policies/{published}\"", html);
        Assert.DoesNotContain("href=\"/school-policies/new\"", html);          // no Add policy action
        Assert.DoesNotContain("class=\"kpis pol-kpis\"", html);                  // no management figures
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/school-policies/{published}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/school-policies/{draft}")).StatusCode);
        foreach (var url in new[] { "/school-policies/new", $"/school-policies/{published}/edit", "/school-policies/categories", "/school-policies/permissions" })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);

        // The Super Admin sees the actions on the same page.
        var adminPage = await fx.Factory.CreateClient().GetStringAsync($"/school-policies/{published}");
        Assert.Contains($"action=\"/school-policies/{published}/unpublish\"", adminPage);
        Assert.Contains($"action=\"/school-policies/{published}/archive\"", adminPage);
        Assert.Contains($"href=\"/school-policies/{published}/edit\"", adminPage);
    }

    // ------------------------------------------------------------------ attachments and safe text

    [Fact]
    public async Task Attachments_are_checked_stored_outside_the_web_root_and_offered_to_readers_of_published_policies_only()
    {
        var (id, _) = await DraftAsync(new DateOnly(2026, 9, 1));
        using var admin = Admin();
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj << >> endobj\ntrailer << >>\n%%EOF");
        Ok(await admin.Policies.AttachAsync(id, "Signed copy.pdf", pdf.Length, new MemoryStream(pdf)));
        // A file whose bytes do not match its extension is refused, and so is an unsupported type.
        var fake = Encoding.ASCII.GetBytes("MZ this is not a pdf");
        Assert.False((await admin.Policies.AttachAsync(id, "evil.pdf", fake.Length, new MemoryStream(fake))).Succeeded);
        Assert.False((await admin.Policies.AttachAsync(id, "run.exe", fake.Length, new MemoryStream(fake))).Succeeded);

        var row = await admin.Db.SchoolPolicyAttachments.AsNoTracking().SingleAsync(a => a.PolicyId == id);
        Assert.Equal("Signed copy.pdf", row.FileName);
        Assert.Equal(32, row.StoredName.Length);
        Assert.True(File.Exists(Path.Combine(DbFixture.PolicyFileRoot, row.StoredName)));

        var (staff, _) = await fx.NewTeacherAsync();
        using (var reader = Staff(staff)) Assert.Null(await reader.Policies.OpenAttachmentAsync(id, row.Id, false));   // still a draft
        Ok(await admin.Policies.PublishAsync(id, await VersionAsync(admin, id)));
        using (var reader = Staff(staff))
        {
            var file = await reader.Policies.OpenAttachmentAsync(id, row.Id, false);
            Assert.NotNull(file);
            Assert.True(file!.Inline);
            await file.Content.DisposeAsync();
            await Assert.ThrowsAsync<ModuleAccessDeniedException>(() => reader.Policies.RemoveAttachmentAsync(id, row.Id));
        }

        Ok(await admin.Policies.RemoveAttachmentAsync(id, row.Id));
        var removed = await admin.Db.SchoolPolicyAttachments.AsNoTracking().SingleAsync(a => a.Id == row.Id);
        Assert.NotNull(removed.RemovedAt);                                         // the row is kept
        Assert.Null(await admin.Policies.OpenAttachmentAsync(id, row.Id, false));   // no longer offered
    }

    [Fact]
    public void Policy_text_is_encoded_and_only_headings_lists_and_paragraphs_are_read()
    {
        var html = PolicyText.Render("# Rules\n<script>alert(1)</script>\n\n- One & two\n- <b>bold</b>\n1. First\n2) Second\nLine one\nline two").ToString()!;
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<b>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("<h3>Rules</h3>", html);
        Assert.Contains("<ul><li>One &amp; two</li><li>&lt;b&gt;bold&lt;/b&gt;</li></ul>", html);
        Assert.Contains("<ol><li>First</li><li>Second</li></ol>", html);
        Assert.Contains("<p>Line one<br />line two</p>", html);
    }

    [Fact]
    public async Task Categories_are_unique_renamed_and_removed_only_when_unused()
    {
        var name = "Safeguarding " + DbFixture.Unique();
        using var admin = Admin();
        var added = await admin.Policies.AddCategoryAsync(name);
        Ok(added);
        Assert.False((await admin.Policies.AddCategoryAsync(name)).Succeeded);
        Ok(await admin.Policies.RenameCategoryAsync(added.EntityId!.Value, name + " and child protection"));

        var (policy, _) = await DraftAsync();
        var used = await admin.Db.SchoolPolicies.Where(p => p.Id == policy).Select(p => p.CategoryId).FirstAsync();
        Assert.False((await admin.Policies.RemoveCategoryAsync(used)).Succeeded);
        Ok(await admin.Policies.RemoveCategoryAsync(added.EntityId!.Value));
        Assert.False(await admin.Db.SchoolPolicyCategories.AnyAsync(c => c.Id == added.EntityId));
    }
}
