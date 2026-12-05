using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.Hr;

/// <summary>One card of the HR landing page: a section with its own page. The whole card is the link.</summary>
public sealed record HrCard(string Key, string Title, string Description, string Icon, string Href, string? Meta = null, string Tone = "neutral");

public sealed record HrCardGroup(string Key, string Title, string Description, IReadOnlyList<HrCard> Cards);

/// <summary>A compact "needs attention" item: a real count, linking to the filtered page that shows it.</summary>
public sealed record HrAttention(string Label, int Count, string Href, string Tone);

/// <summary>
/// The HR section cards of the HR Overview page: the HR sections the person may open (HR → Permissions, plus the school's
/// organizational structure) and the person's own documents and requests. <see cref="Attention"/> is null when the person holds none of the permissions it
/// counts; empty when nothing needs attention.
/// </summary>
public sealed record HrHome(IReadOnlyList<HrCardGroup> Groups, IReadOnlyList<HrAttention>? Attention)
{
    public bool IsEmpty => Groups.All(g => g.Cards.Count == 0);
}

public interface IHrHomeService
{
    Task<HrHome> BuildAsync(CancellationToken ct = default);
}

/// <summary>
/// Builds the HR landing page from the person's permissions. A card is shown only for a page the person can open: HR
/// sections follow the HR permissions; the linked school modules follow their own existing rules (the Super Admin, or anyone
/// while sign-in is off; Organization also for holders of the organizational-structure grant). Nothing is granted here.
/// </summary>
public sealed class HrHomeService(SchoolDbContext db, IHrAccess access, ICurrentUser user, IOptionsMonitor<AccountOptions> accounts,
    IStaffAccessEvaluator evaluator, ISchoolTimeService? time = null) : IHrHomeService
{
    private readonly ISchoolTimeService _time = time ?? SchoolTime.Current;

    public async Task<HrHome> BuildAsync(CancellationToken ct = default)
    {
        var held = new HashSet<HrPermission>();
        foreach (var p in Enum.GetValues<HrPermission>())
            if (await access.HasAsync(p, ct)) held.Add(p);
        bool Has(HrPermission p) => held.Contains(p);

        var docs = Has(HrPermission.DocumentsView) || Has(HrPermission.DocumentsManage) || Has(HrPermission.DocumentsVerify) || Has(HrPermission.DocumentsRemove);
        var requestsReview = await access.ReachAsync(HrPermission.RequestsReview, ct);
        var requests = Has(HrPermission.RequestsView) || Has(HrPermission.RequestsReview);

        // Counts shown on the cards and in the attention line: real data, within the person's own scope.
        int? awaitingDecision = null, awaitingVerification = null, expired = null;
        if (Has(HrPermission.RequestsReview))
            awaitingDecision = await requestsReview.Filter(db.HrRequests.AsNoTracking(), r => r.StaffMemberId)
                .CountAsync(r => r.Status == HrRequestStatus.Submitted && r.StaffMemberId != (user.StaffId ?? 0), ct);
        if (Has(HrPermission.DocumentsVerify))
            awaitingVerification = await (await access.ReachAsync(HrPermission.DocumentsVerify, ct)).Filter(CurrentDocuments(), d => d.StaffMemberId)
                .CountAsync(d => d.Status == StaffDocumentStatus.Pending && d.StaffMemberId != (user.StaffId ?? 0), ct);
        if (docs)
        {
            var today = _time.Today;
            expired = await (await DocumentReachAsync(ct)).Filter(CurrentDocuments(), d => d.StaffMemberId).CountAsync(d => d.ExpiryDate < today, ct);
        }

        // The HR landing page: navigation cards only, in a fixed order. Descriptions are kept to two short lines so every card
        // has the same layout. Overview opens the workforce dashboard (its own page).
        var sections = new List<HrCard>();
        if (Has(HrPermission.OverviewView))
            sections.Add(new("overview", "Overview", "Workforce, attendance, workload and HR activity.", "dashboard", "/hr/overview"));
        if (docs)
            sections.Add(new("documents", "Documents Center", "Staff documents, verification and expiry dates.", "folder",
                "/hr/documents", awaitingVerification > 0 ? $"{awaitingVerification} awaiting verification" : null, awaitingVerification > 0 ? "warning" : "neutral"));
        else if (Has(HrPermission.DocumentTypesManage))
            sections.Add(new("documents", "Document categories", "Approved categories, required ones and expiry.", "folder",
                "/hr/documents/categories"));
        if (requests)
            sections.Add(new("requests", "Requests", "Review, return and decide on staff requests.", "send",
                "/hr/requests", awaitingDecision > 0 ? $"{awaitingDecision} awaiting decision" : null, awaitingDecision > 0 ? "info" : "neutral"));
        if (Has(HrPermission.WorkPlansView))
            sections.Add(new("work-plans", "Work Plans", "Each person's timetable, duties and tasks.", "calendar-days",
                "/hr/work-plans"));
        if (Has(HrPermission.ReportsView))
            sections.Add(new("reports", "Reports", "Staff and HR reports, with Excel export.", "chart",
                "/hr/reports"));
        // Organization: the school's existing organizational structure (its own page and rules). Staff, departments,
        // attendance and workload are not repeated as cards: the Overview charts link into those modules.
        var open = !accounts.CurrentValue.RequireAuthentication || user.IsSuperAdmin;
        if (open || await evaluator.AllowsAsync(StaffAccessRule.OrgStructure, ct))
            sections.Add(new("organization", "Organization", "Tiers, units, positions and who holds them.", "network",
                "/management/org-chart"));
        if (user.IsSuperAdmin)
            sections.Add(new("permissions", "Permissions", "Who may see and change HR information.", "lock",
                "/hr/permissions"));

        var mine = new List<HrCard>();
        if (user.StaffId is { } me)
        {
            var myOpen = await db.HrRequests.AsNoTracking().CountAsync(r => r.StaffMemberId == me && (r.Status == HrRequestStatus.Submitted || r.Status == HrRequestStatus.Returned), ct);
            var myReturned = await db.HrRequests.AsNoTracking().CountAsync(r => r.StaffMemberId == me && r.Status == HrRequestStatus.Returned, ct);
            mine.Add(new("my-documents", "My Documents", "Upload your documents and follow verification.", "file-text", $"/hr/documents/staff/{me}"));
            mine.Add(new("my-requests", "My Requests", "Ask HR for something and follow each step.", "inbox", "/hr/requests/mine",
                myReturned > 0 ? $"{myReturned} returned to you" : myOpen > 0 ? $"{myOpen} open" : null, myReturned > 0 ? "warning" : "neutral"));
        }

        var groups = new List<HrCardGroup>();
        if (sections.Count > 0) groups.Add(new("hr", "HR sections", "Open a section to work in it.", sections));
        if (mine.Count > 0) groups.Add(new("mine", "Your own", "Always yours: no permission needed.", mine));

        List<HrAttention>? attention = null;
        if (awaitingDecision is not null || awaitingVerification is not null || expired is not null)
        {
            attention = [];
            if (awaitingDecision > 0) attention.Add(new("Requests awaiting a decision", awaitingDecision.Value, "/hr/requests", "info"));
            if (awaitingVerification > 0) attention.Add(new("Documents awaiting verification", awaitingVerification.Value, "/hr/documents?state=pending", "warning"));
            if (expired > 0) attention.Add(new("Expired documents", expired.Value, "/hr/documents?state=expired", "danger"));
        }
        return new HrHome(groups, attention);
    }

    private IQueryable<StaffDocument> CurrentDocuments() =>
        db.StaffDocuments.AsNoTracking().Where(d => d.ReplacedById == null && d.RemovedAt == null && d.StaffMember.ArchivedAt == null);

    private async Task<HrReach> DocumentReachAsync(CancellationToken ct)
    {
        var reaches = new List<HrReach>();
        foreach (var p in new[] { HrPermission.DocumentsView, HrPermission.DocumentsManage, HrPermission.DocumentsVerify, HrPermission.DocumentsRemove })
            reaches.Add(await access.ReachAsync(p, ct));
        return reaches.Any(r => r.All) ? HrReach.Everyone : new HrReach(false, reaches.SelectMany(r => r.StaffIds).ToHashSet());
    }
}
