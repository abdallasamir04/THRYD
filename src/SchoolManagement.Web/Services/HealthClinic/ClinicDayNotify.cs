using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.StudentAffairs;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ providers (no credential is invented)

/// <summary>What a provider answered for one message. Delivered is reported only when the provider itself confirmed delivery.</summary>
public sealed record ProviderResult(DeliveryAttemptResult Result, string? Detail, string? ProviderMessageId = null);

/// <summary>A channel that can carry a guardian message. <see cref="Configured"/> is false until the school enters real credentials.</summary>
public interface IGuardianMessageProvider
{
    NotificationChannel Channel { get; }
    bool Configured { get; }
    string Name { get; }
    Task<ProviderResult> SendAsync(string recipient, string body, CancellationToken ct);
}

/// <summary>Notification provider settings (appsettings "HealthClinic:Notifications"). Empty means not configured.</summary>
public sealed class ClinicNotificationOptions
{
    public const string Section = "HealthClinic:Notifications";
    public int MaxAttempts { get; set; } = 3;
    public SmtpSettings Email { get; set; } = new();

    public sealed class SmtpSettings
    {
        public string? Host { get; set; }
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string? From { get; set; }
    }
}

/// <summary>E-mail through the school's SMTP server, when configured. "Sent to provider" means the server accepted it; e-mail has no delivery receipt.</summary>
public sealed class SmtpGuardianProvider(IOptionsMonitor<ClinicNotificationOptions> options) : IGuardianMessageProvider
{
    public NotificationChannel Channel => NotificationChannel.Email;
    public string Name => "E-mail (SMTP)";
    public bool Configured => options.CurrentValue.Email is { Host.Length: > 0, From.Length: > 0 };

    public async Task<ProviderResult> SendAsync(string recipient, string body, CancellationToken ct)
    {
        var s = options.CurrentValue.Email;
        if (!Configured) return new(DeliveryAttemptResult.NoProvider, "E-mail is not configured.");
        try
        {
            using var client = new SmtpClient(s.Host, s.Port) { EnableSsl = s.EnableSsl };
            if (!string.IsNullOrEmpty(s.UserName)) client.Credentials = new NetworkCredential(s.UserName, s.Password);
            using var message = new MailMessage(s.From!, recipient, "School clinic", body);
            await client.SendMailAsync(message, ct);
            return new(DeliveryAttemptResult.SentToProvider, "Accepted by the e-mail server (no delivery receipt).");
        }
        catch (Exception e) when (e is SmtpException or InvalidOperationException or FormatException)
        {
            return new(DeliveryAttemptResult.Failed, ModuleActivityLog.Cut(e.Message, NotificationDeliveryAttempt.DetailMaxLength));
        }
    }
}

/// <summary>
/// A channel THRYD knows of but has no integration or credentials for (Egyptian SMS gateway, WhatsApp Business, a guardian portal).
/// It never pretends to send.
/// </summary>
public sealed class UnconfiguredProvider(NotificationChannel channel, string name) : IGuardianMessageProvider
{
    public NotificationChannel Channel => channel;
    public string Name => name;
    public bool Configured => false;
    public Task<ProviderResult> SendAsync(string recipient, string body, CancellationToken ct) => Task.FromResult(new ProviderResult(DeliveryAttemptResult.NoProvider, $"{name} is not configured."));
}

// ============================================================================ the notification service

public sealed class ManualContactForm
{
    public GuardianContactChannel? Channel { get; set; }
    public GuardianContactOutcome? Outcome { get; set; }
    public bool Responded { get; set; }
    public string? Note { get; set; }
}

public sealed record NotificationRow(int Id, DateTime At, int StudentId, string StudentName, int? VisitId, string? VisitNumber, string GuardianName, string? GuardianPhone,
    string? Recipient, ClinicNotificationEvent Event, string Language, NotificationChannel? Channel, NotificationStatus Status, int Attempts, string? LastError,
    DateTime? DeliveredAt, DateTime? ManualAt, string? ManualBy, GuardianContactOutcome? ManualOutcome, bool? Responded, bool RequiresResponse, string? Body, string Version);

public sealed class NotificationsPage
{
    public required IReadOnlyList<NotificationRow> Rows { get; init; }
    public required IReadOnlyList<(string Name, bool Configured, NotificationChannel Channel)> Providers { get; init; }
    public string? Filter { get; init; }
    public bool CanSend { get; init; }
    public int MaxAttempts { get; init; }
}

public sealed record TemplateRow(ClinicNotificationEvent Event, string Language, string Body, bool Custom);

public interface IClinicNotificationService
{
    /// <summary>
    /// Prepares a message to the student's guardians for a visit event (general wording only) and tries to send it at once. Never
    /// throws to the caller: a messaging problem never undoes or delays clinical work. Returns how many messages were prepared.
    /// </summary>
    Task<int> PrepareForVisitAsync(int visitId, ClinicNotificationEvent ev, bool requiresResponse, CancellationToken ct = default);
    Task<ServiceResult> SendAsync(int visitId, ClinicNotificationEvent ev, int? guardianId, CancellationToken ct = default);
    Task<NotificationsPage> PageAsync(string? filter, int? visitId, CancellationToken ct = default);
    Task<ServiceResult> RetryAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> ManualContactAsync(int id, ManualContactForm form, CancellationToken ct = default);
    Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default);

    /// <summary>Sends what is due (background; no permission: system work). Returns the number of attempts made.</summary>
    Task<int> DispatchDueAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TemplateRow>> TemplatesAsync(CancellationToken ct = default);
    Task<ServiceResult> SaveTemplateAsync(ClinicNotificationEvent ev, string language, string? body, CancellationToken ct = default);
    string Render(ClinicNotificationEvent ev, string language, string template, string studentName, DateTime atUtc, string? clinicPhone);
}

public sealed class ClinicNotificationService(ClinicDayKit kit, IEnumerable<IGuardianMessageProvider> providers, IOptionsMonitor<ClinicNotificationOptions> options,
    ILogger<ClinicNotificationService> logger) : IClinicNotificationService
{
    public const string RecordType = "GuardianNotification";

    /// <summary>Health &amp; Clinic is English-only (owner decision, 16 Dec 2026): guardian messages and their templates are in English.</summary>
    public const string ClinicMessageLanguage = "en";
    private const string Table = "GuardianNotifications";
    private SchoolManagement.Web.Data.SchoolDbContext Db => kit.Db;

    /// <summary>Built-in wording (no diagnosis, no clinical detail). {student}, {time} and {phone} are filled in.</summary>
    public static string DefaultTemplate(ClinicNotificationEvent ev, string language) => ev switch
        {
            ClinicNotificationEvent.Arrived => "School clinic: {student} came to the clinic at {time}.",
            ClinicNotificationEvent.IllnessOrFever => "School clinic: {student} is feeling unwell and is being cared for in the clinic ({time}).",
            ClinicNotificationEvent.Injury => "School clinic: {student} had a minor injury and was seen in the clinic at {time}.",
            ClinicNotificationEvent.Observation => "School clinic: {student} is resting under observation in the clinic since {time}.",
            ClinicNotificationEvent.MedicationGiven => "School clinic: {student} was given a medicine in the clinic at {time}, as authorized.",
            ClinicNotificationEvent.CollectionRequired => "School clinic: please come to collect {student}. Contact the clinic{phone}.",
            ClinicNotificationEvent.HeadInjury => "School clinic: {student} had a knock to the head at {time} and was checked in the clinic. Please contact the clinic{phone}.",
            ClinicNotificationEvent.HospitalReferral => "School clinic: {student} is being referred to hospital ({time}). Please contact the school immediately{phone}.",
            ClinicNotificationEvent.Discharged => "School clinic: {student} left the clinic at {time}.",
            ClinicNotificationEvent.ReturnedToClass => "School clinic: {student} returned to class at {time}.",
            ClinicNotificationEvent.FollowUpRequired => "School clinic: a follow-up is needed for {student}. Please contact the clinic{phone}.",
            ClinicNotificationEvent.AdverseReaction => "School clinic: {student} needs your attention after a medicine given at school. Please contact the clinic{phone}.",
            ClinicNotificationEvent.MedicationError => "School clinic: please contact the clinic about a medicine for {student}{phone}.",
            _ => "School clinic: please contact the clinic about {student}{phone}.",
        };

    public string Render(ClinicNotificationEvent ev, string language, string template, string studentName, DateTime atUtc, string? clinicPhone) =>
        template.Replace("{student}", studentName, StringComparison.Ordinal)
            .Replace("{time}", ClinicDayKit.Time(atUtc), StringComparison.Ordinal)
            .Replace("{phone}", string.IsNullOrWhiteSpace(clinicPhone) ? "" : $" on {clinicPhone}", StringComparison.Ordinal);

    private async Task<string> TemplateAsync(ClinicNotificationEvent ev, string language, CancellationToken ct) =>
        await Db.ClinicNotificationTemplates.AsNoTracking().Where(t => t.Event == ev && t.Language == language && t.IsActive).Select(t => t.Body).FirstOrDefaultAsync(ct)
        ?? DefaultTemplate(ev, language);

    public async Task<int> PrepareForVisitAsync(int visitId, ClinicNotificationEvent ev, bool requiresResponse, CancellationToken ct = default)
    {
        try
        {
            var v = await Db.ClinicVisits.AsNoTracking().Where(x => x.Id == visitId).Select(x => new { x.Id, x.StudentId, x.Student.FullName }).FirstOrDefaultAsync(ct);
            if (v is null) return 0;
            var links = await StudentRecordService.GuardianLinksAsync(Db, v.StudentId, ct);
            var chosen = links.Where(l => l.IsPrimary || l.IsEmergencyContact).ToList();
            if (chosen.Count == 0) chosen = links.ToList();
            if (chosen.Count == 0) return 0;
            // The same event is not prepared twice for the same guardian within a visit (a double click, a retry of the clinical action).
            var existing = await Db.GuardianNotifications.AsNoTracking().Where(n => n.VisitId == visitId && n.Event == ev && n.Status != NotificationStatus.Cancelled)
                .Select(n => n.GuardianId).ToListAsync(ct);
            var ids = new List<int>();
            foreach (var g in chosen.Where(g => !existing.Contains(g.GuardianId)).DistinctBy(g => g.GuardianId))
                ids.Add(await CreateAsync(v.StudentId, v.FullName, visitId, g.GuardianId, g.Email, g.Phone, ev, requiresResponse, ct));
            foreach (var id in ids) await TryDispatchAsync(id, ct);
            return ids.Count;
        }
        catch (Exception e) when (e is DbUpdateException or InvalidOperationException)
        {
            // Messaging never undoes or blocks the clinical action that triggered it.
            Db.ChangeTracker.Clear();
            logger.LogWarning(e, "Guardian notification for visit {VisitId} could not be prepared.", visitId);
            return 0;
        }
    }

    private async Task<int> CreateAsync(int studentId, string studentName, int? visitId, int guardianId, string? email, string phone, ClinicNotificationEvent ev, bool requiresResponse,
        CancellationToken ct)
    {
        const string language = ClinicMessageLanguage;
        var phoneLine = await Db.ClinicProfiles.AsNoTracking().Select(p => p.Phone).FirstOrDefaultAsync(ct);
        var now = SchoolTime.Current.UtcNow;
        var body = Render(ev, language, await TemplateAsync(ev, language, ct), studentName, now, phoneLine);
        var n = new GuardianNotification
        {
            StudentId = studentId, VisitId = visitId, GuardianId = guardianId, Event = ev, Language = language, RequiresResponse = requiresResponse,
            Status = NotificationStatus.Prepared, NextAttemptAt = now, CreatedBy = kit.Actor() ?? "System", UpdatedBy = kit.Actor() ?? "System",
            Recipient = ModuleActivityLog.Cut(string.IsNullOrWhiteSpace(email) ? phone : email, GuardianNotification.RecipientMaxLength),
        };
        n.Body = kit.Seal(body, Table, nameof(n.Body), n.RecordKey)!;
        Db.GuardianNotifications.Add(n);
        await Db.SaveChangesAsync(ct);
        if (visitId is { } vid && await Db.ClinicVisits.FirstOrDefaultAsync(x => x.Id == vid, ct) is { } visit)
            kit.Event(visit, ClinicVisitEventKind.NotificationPrepared, $"Guardian notification prepared: {ClinicDayLabels.NotificationEvent(ev)}");
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, n.Id, "Prepared", ClinicDayLabels.NotificationEvent(ev));
        await Db.SaveChangesAsync(ct);
        return n.Id;
    }

    /// <summary>One attempt: the first configured provider whose channel fits the recipient; none → Pending (manual contact).</summary>
    private async Task TryDispatchAsync(int id, CancellationToken ct)
    {
        var n = await Db.GuardianNotifications.Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n is null || n.Status is NotificationStatus.Delivered or NotificationStatus.Cancelled or NotificationStatus.SentToProvider || n.ManualContactAt is not null) return;
        var now = SchoolTime.Current.UtcNow;
        var max = Math.Clamp(options.CurrentValue.MaxAttempts, 1, 10);
        var email = n.Guardian.Email;
        var configured = providers.Where(p => p.Configured).ToList();
        var provider = configured.FirstOrDefault(p => p.Channel == NotificationChannel.Email && !string.IsNullOrWhiteSpace(email))
            ?? configured.FirstOrDefault(p => p.Channel != NotificationChannel.Email && !string.IsNullOrWhiteSpace(n.Guardian.Phone));
        n.Attempts += 1;
        n.LastAttemptAt = now;
        ProviderResult result;
        if (provider is null)
        {
            result = new ProviderResult(DeliveryAttemptResult.NoProvider, "No message provider is configured: contact the guardian by phone and record the call.");
            n.Status = NotificationStatus.Pending;
            n.NextAttemptAt = null;
            n.Channel = null;
        }
        else
        {
            var recipient = provider.Channel == NotificationChannel.Email ? email! : n.Guardian.Phone;
            n.Channel = provider.Channel;
            n.Recipient = ModuleActivityLog.Cut(recipient, GuardianNotification.RecipientMaxLength);
            result = await provider.SendAsync(recipient, kit.Open(n.Body, Table, nameof(n.Body), n.RecordKey) ?? "", ct);
            switch (result.Result)
            {
                case DeliveryAttemptResult.Delivered:
                    n.Status = NotificationStatus.Delivered;
                    n.DeliveredAt = now;
                    n.NextAttemptAt = null;
                    break;
                case DeliveryAttemptResult.SentToProvider:
                    n.Status = NotificationStatus.SentToProvider;
                    n.NextAttemptAt = null;
                    break;
                default:
                    n.Status = NotificationStatus.Failed;
                    n.NextAttemptAt = n.Attempts < max ? now.AddMinutes(n.Attempts * 2) : null;
                    break;
            }
            n.ProviderMessageId = result.ProviderMessageId ?? n.ProviderMessageId;
        }
        n.LastError = result.Result is DeliveryAttemptResult.Failed or DeliveryAttemptResult.NoProvider ? ModuleActivityLog.Cut(result.Detail, GuardianNotification.ErrorMaxLength) : null;
        n.UpdatedBy = kit.Actor() ?? "System";
        Db.NotificationDeliveryAttempts.Add(new NotificationDeliveryAttempt
        {
            NotificationId = n.Id, Attempt = n.Attempts, Channel = n.Channel, Result = result.Result, At = now,
            Detail = ModuleActivityLog.Cut(result.Detail, NotificationDeliveryAttempt.DetailMaxLength), ProviderMessageId = result.ProviderMessageId,
        });
        await Db.SaveChangesAsync(ct);
    }

    public async Task<int> DispatchDueAsync(CancellationToken ct = default)
    {
        var now = SchoolTime.Current.UtcNow;
        var ids = await Db.GuardianNotifications.AsNoTracking()
            .Where(n => (n.Status == NotificationStatus.Prepared || n.Status == NotificationStatus.Failed) && n.NextAttemptAt != null && n.NextAttemptAt <= now && n.ManualContactAt == null)
            .OrderBy(n => n.NextAttemptAt).Select(n => n.Id).Take(50).ToListAsync(ct);
        foreach (var id in ids) await TryDispatchAsync(id, ct);
        return ids.Count;
    }

    public async Task<ServiceResult> SendAsync(int visitId, ClinicNotificationEvent ev, int? guardianId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.NotificationsSend, ct);
        if (!Enum.IsDefined(ev)) return ServiceResult.Fail("ev", "Choose what the guardian is told about.");
        var v = await Db.ClinicVisits.AsNoTracking().Where(x => x.Id == visitId && x.Status != ClinicVisitStatus.Voided).Select(x => new { x.Id, x.StudentId, x.Student.FullName }).FirstOrDefaultAsync(ct);
        if (v is null) return ServiceResult.Fail("", ClinicDayKit.VisitGone);
        if (guardianId is { } gid)
        {
            var g = (await StudentRecordService.GuardianLinksAsync(Db, v.StudentId, ct)).FirstOrDefault(l => l.GuardianId == gid);
            if (g is null) return ServiceResult.Fail("guardianId", "Choose one of the student's guardians.");
            var id = await CreateAsync(v.StudentId, v.FullName, v.Id, g.GuardianId, g.Email, g.Phone, ev, ev is ClinicNotificationEvent.CollectionRequired or ClinicNotificationEvent.HospitalReferral, ct);
            await TryDispatchAsync(id, ct);
            return ServiceResult.Ok(id);
        }
        var count = await PrepareForVisitAsync(v.Id, ev, ev is ClinicNotificationEvent.CollectionRequired or ClinicNotificationEvent.HospitalReferral, ct);
        return count == 0 ? ServiceResult.Fail("", "No message was prepared: the student has no linked guardian, or this event was already prepared for every guardian.") : ServiceResult.Ok(v.Id);
    }

    public async Task<NotificationsPage> PageAsync(string? filter, int? visitId, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAnyAsync(ct, ClinicPermission.NotificationsView, ClinicPermission.NotificationsSend);
        var q = Db.GuardianNotifications.AsNoTracking();
        if (visitId is { } vid) q = q.Where(n => n.VisitId == vid);
        q = filter switch
        {
            "failed" => q.Where(n => n.Status == NotificationStatus.Failed),
            "pending" => q.Where(n => (n.Status == NotificationStatus.Pending || n.Status == NotificationStatus.Prepared) && n.ManualContactAt == null),
            "today" => q.Where(n => n.CreatedAt >= SchoolTime.Current.StartOfDayUtc(SchoolTime.Current.Today)),
            _ => q,
        };
        var rows = await q.OrderByDescending(n => n.CreatedAt).Take(200)
            .Select(n => new
            {
                n.Id, n.CreatedAt, n.StudentId, Student = n.Student.FullName, n.VisitId, VisitNumber = n.Visit != null ? n.Visit.Number : null, Guardian = n.Guardian.FullName,
                n.Guardian.Phone, n.Recipient, n.Event, n.Language, n.Channel, n.Status, n.Attempts, n.LastError, n.DeliveredAt, n.ManualContactAt, n.ManualContactBy, n.ManualOutcome,
                n.GuardianResponded, n.RequiresResponse, n.Body, n.RecordKey, n.RowVersion,
            }).ToListAsync(ct);
        var canSend = await kit.Clinic.HasAsync(ClinicPermission.NotificationsSend, ct);
        await kit.Recorder.RecordAsync(visitId is null ? RecordType : ClinicVisitService.RecordType, visitId ?? 0, "Guardian notifications", SensitiveAccessAction.View, null, ct: ct);
        return new NotificationsPage
        {
            Rows = rows.Select(n => new NotificationRow(n.Id, n.CreatedAt, n.StudentId, n.Student, n.VisitId, n.VisitNumber, n.Guardian, n.Phone, n.Recipient, n.Event, n.Language, n.Channel,
                n.Status, n.Attempts, n.LastError, n.DeliveredAt, n.ManualContactAt, n.ManualContactBy, n.ManualOutcome, n.GuardianResponded, n.RequiresResponse,
                canSend ? kit.Open(n.Body, Table, nameof(GuardianNotification.Body), n.RecordKey) : null, SaVersion.Encode(n.RowVersion))).ToList(),
            Providers = providers.Select(p => (p.Name, p.Configured, p.Channel)).ToList(), Filter = filter, CanSend = canSend,
            MaxAttempts = Math.Clamp(options.CurrentValue.MaxAttempts, 1, 10),
        };
    }

    public async Task<ServiceResult> RetryAsync(int id, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.NotificationsSend, ct);
        var n = await Db.GuardianNotifications.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ServiceResult.Fail("", "This notification no longer exists.");
        if (n.Status is not (NotificationStatus.Failed or NotificationStatus.Pending or NotificationStatus.Prepared)) return ServiceResult.Fail("", "Only a failed or pending notification is retried.");
        if (n.Attempts >= 10) return ServiceResult.Fail("", "This notification was tried too many times: contact the guardian by phone.");
        await TryDispatchAsync(n.Id, ct);
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, n.Id, "Retried", ClinicDayLabels.NotificationStatusText(n.Status));
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(n.Id);
    }

    public async Task<ServiceResult> ManualContactAsync(int id, ManualContactForm form, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.NotificationsSend, ct);
        var n = await Db.GuardianNotifications.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ServiceResult.Fail("", "This notification no longer exists.");
        if (form.Channel is not { } ch || !Enum.IsDefined(ch)) return ServiceResult.Fail(nameof(form.Channel), "Say how the guardian was contacted.");
        if (form.Outcome is not { } outcome || !Enum.IsDefined(outcome)) return ServiceResult.Fail(nameof(form.Outcome), "Say what happened.");
        n.ManualContactAt = SchoolTime.Current.UtcNow;
        n.ManualContactBy = kit.Actor();
        n.ManualChannel = ch;
        n.ManualOutcome = outcome;
        n.GuardianResponded = form.Responded;
        n.ResponseNote = kit.Seal(SaText.Clean(form.Note, GuardianNotification.NoteMaxLength), Table, nameof(n.ResponseNote), n.RecordKey);
        n.NextAttemptAt = null;
        n.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, n.Id, "Manual contact recorded", $"{ch} · {outcome}");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(n.Id);
    }

    public async Task<ServiceResult> CancelAsync(int id, string? reason, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.NotificationsSend, ct);
        var n = await Db.GuardianNotifications.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ServiceResult.Fail("", "This notification no longer exists.");
        if (n.Status is NotificationStatus.Delivered or NotificationStatus.SentToProvider or NotificationStatus.Cancelled)
            return ServiceResult.Fail("", "This notification has already left THRYD or was cancelled.");
        var clean = SaText.Clean(reason, GuardianNotification.ErrorMaxLength);
        if (clean is null) return ServiceResult.Fail("reason", "Give the reason the notification is cancelled.");
        n.Status = NotificationStatus.Cancelled;
        n.NextAttemptAt = null;
        n.LastError = $"Cancelled: {clean}";
        n.UpdatedBy = kit.Actor();
        kit.Activity.Add(ErpModule.HealthClinic, RecordType, n.Id, "Cancelled", clean);
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok(n.Id);
    }

    public async Task<IReadOnlyList<TemplateRow>> TemplatesAsync(CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        var custom = await Db.ClinicNotificationTemplates.AsNoTracking().Where(t => t.IsActive).ToListAsync(ct);
        return Enum.GetValues<ClinicNotificationEvent>().SelectMany(ev => new[] { ClinicMessageLanguage }.Select(lang =>
        {
            var c = custom.FirstOrDefault(t => t.Event == ev && t.Language == lang);
            return new TemplateRow(ev, lang, c?.Body ?? DefaultTemplate(ev, lang), c is not null);
        })).ToList();
    }

    public async Task<ServiceResult> SaveTemplateAsync(ClinicNotificationEvent ev, string language, string? body, CancellationToken ct = default)
    {
        await kit.Clinic.EnsureAsync(ClinicPermission.SetupManage, ct);
        if (!Enum.IsDefined(ev) || language != ClinicMessageLanguage) return ServiceResult.Fail("", "Choose a message event.");
        var clean = SaText.Clean(body, ClinicNotificationTemplate.BodyMaxLength);
        var row = await Db.ClinicNotificationTemplates.FirstOrDefaultAsync(t => t.Event == ev && t.Language == language, ct);
        if (clean is null || clean == DefaultTemplate(ev, language))
        {
            if (row is not null) row.IsActive = false;
        }
        else
        {
            if (!clean.Contains("{student}", StringComparison.Ordinal)) return ServiceResult.Fail("body", "Keep {student} in the message so the guardian knows which child it is about.");
            if (row is null) Db.ClinicNotificationTemplates.Add(row = new ClinicNotificationTemplate { Event = ev, Language = language, CreatedBy = kit.Actor() });
            row.Body = clean;
            row.IsActive = true;
            row.UpdatedBy = kit.Actor();
        }
        kit.Activity.Add(ErpModule.HealthClinic, "ClinicNotificationTemplate", (int)ev, "Template saved", $"{ClinicDayLabels.NotificationEvent(ev)} ({language})");
        await Db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}

/// <summary>Retries due guardian notifications every minute while the clinic module is on (never blocks clinical work).</summary>
public sealed class ClinicNotificationDispatcher(IServiceScopeFactory scopes, IOptionsMonitor<HealthClinicOptions> clinic, ILogger<ClinicNotificationDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { return; }
        while (!stoppingToken.IsCancellationRequested)
        {
            if (clinic.CurrentValue.Enabled && !clinic.CurrentValue.RecordsLocked)
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IClinicNotificationService>();
                    var n = await service.DispatchDueAsync(stoppingToken);
                    if (n > 0) logger.LogInformation("Clinic notifications: {Count} delivery attempt(s).", n);
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { logger.LogError(ex, "Clinic notification dispatch failed."); }
            }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); } catch (OperationCanceledException) { return; }
        }
    }
}
