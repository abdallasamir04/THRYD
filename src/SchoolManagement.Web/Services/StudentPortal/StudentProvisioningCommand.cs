using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>
/// "provision-student-accounts [--apply]": the same provisioning as Students → Student accounts → Create all accounts, run
/// from the command line as the dedicated Super Admin account (<see cref="AccountOptions.SuperAdminEmail"/>), so that account
/// is the workbook's creator and can download it from /students/accounts. Without "--apply" it is a dry run that changes
/// nothing. With "--apply" it creates the planned accounts (existing accounts and their passwords are never touched, so it is
/// safe to run again), then reads the stored workbook back and checks it against the database: every class sheet + Summary
/// last, each student on their own class's sheet, every address unique and equal to the account's, every password present
/// and accepted by the account, existing accounts absent, no password in the Summary, totals reconciled.
/// Prints counts only: never a password, and no student names.
/// </summary>
public static class StudentProvisioningCommand
{
    public const string Name = "provision-student-accounts";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        var apply = args.Contains("--apply");
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<SchoolDbContext>();
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var service = sp.GetRequiredService<IStudentAccountService>();
        var store = sp.GetRequiredService<ICredentialExportStore>();
        var options = sp.GetRequiredService<IOptions<AccountOptions>>().Value;

        var admin = await users.FindByEmailAsync(options.SuperAdminEmail);
        if (admin is null || !await users.IsInRoleAsync(admin, AppRoles.SuperAdmin))
        {
            Console.Error.WriteLine("The dedicated Super Admin account was not found. Nothing was changed.");
            return 2;
        }
        var actor = new Actor(admin.Id, string.IsNullOrWhiteSpace(admin.DisplayName) ? "Super Admin" : admin.DisplayName);

        var preview = await service.PreviewAsync();
        Console.WriteLine($"Dry run: considered {preview.Considered}, active {preview.Active}, to create {preview.ToCreate}, existing {preview.Existing}, "
            + $"not active (skipped) {preview.Skipped}, needs review {preview.NeedsReview}; compound names {preview.Compound}, numbered addresses {preview.Numbered}, "
            + $"numbered because a staff account has the plain address {preview.StaffConflicts}.");
        var classes = await db.Classes.AsNoTracking().Where(c => c.IsActive || c.Students.Any()).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new { c.Id, c.Name }).ToListAsync();
        Console.WriteLine($"{"Class",-12}{"Students",9}{"Create",8}{"Existing",9}{"Skipped",8}{"Review",7}");
        foreach (var c in classes)
        {
            var r = preview.Rows.Where(x => x.ClassId == c.Id).ToList();
            Console.WriteLine($"{c.Name,-12}{r.Count,9}{r.Count(x => x.Outcome == "Create"),8}{r.Count(x => x.Outcome == "Existing"),9}{r.Count(x => x.Outcome == "Skipped"),8}{r.Count(x => x.Outcome == "Needs review"),7}");
        }
        Console.WriteLine($"{"Total",-12}{preview.Rows.Count,9}{preview.ToCreate,8}{preview.Existing,9}{preview.Skipped,8}{preview.NeedsReview,7}");
        foreach (var r in preview.Rows.Where(x => x.Outcome == "Needs review"))
            Console.WriteLine($"  Needs review: student #{r.StudentId} ({r.ClassName}): {r.Reason}");
        var planned = preview.Rows.Where(r => r.Email is not null).Select(r => r.Email!).ToList();
        Console.WriteLine($"Planned addresses unique: {planned.Count == planned.Distinct(StringComparer.OrdinalIgnoreCase).Count()}; "
            + $"already used by an account: {await db.Users.CountAsync(u => u.Email != null && planned.Contains(u.Email))}.");

        if (!apply)
        {
            Console.WriteLine("Dry run only: nothing was changed. Run again with --apply to create the accounts.");
            return 0;
        }
        if (preview.ToCreate == 0)
        {
            Console.WriteLine("No active student without an account: nothing to create.");
            return 0;
        }

        var accountsBefore = await db.Users.CountAsync();
        var existingBefore = await db.Users.AsNoTracking().Where(u => u.StudentId != null).Select(u => new { u.Id, u.PasswordHash }).ToListAsync();
        var result = await service.ProvisionAllAsync(actor);
        if (!result.Ok)
        {
            Console.Error.WriteLine("Provisioning refused: " + result.Error);
            return 3;
        }
        Console.WriteLine($"Provisioning: issued {result.Issued}, failed {result.Failed}; workbook verification by the service: {result.Verification ?? "passed"}.");

        // ---------------- independent check of the stored workbook against the database
        var problems = new List<string>();
        var export = await db.CredentialExports.AsNoTracking().SingleAsync(e => e.Id == result.ExportId);
        if (export.Status != CredentialExportStatus.Ready) problems.Add($"export status is {export.Status}");
        if (export.CreatedByUserId != admin.Id) problems.Add("the export's creator is not the Super Admin account");
        var bytes = await store.ReadAsync(export.Id) ?? [];
        using var book = new XLWorkbook(new MemoryStream(bytes));
        var sheets = book.Worksheets.OrderBy(w => w.Position).ToList();
        if (sheets.Count != classes.Count + 1) problems.Add($"{sheets.Count} sheets, expected {classes.Count + 1}");
        if (sheets[^1].Name != StudentCredentialsWorkbook.SummarySheet) problems.Add("Summary is not the last sheet");

        var accounts = await db.Users.AsNoTracking().Where(u => u.StudentId != null)
            .Select(u => new { u.Id, u.Email, StudentId = u.StudentId!.Value, ClassId = u.Student!.SchoolClassId, u.Student.FullName }).ToListAsync();
        var byEmail = accounts.ToDictionary(a => a.Email!, StringComparer.OrdinalIgnoreCase);
        var existingIds = existingBefore.Select(e => e.Id).ToHashSet();
        var rows = 0;
        var passwords = new List<string>();
        var emails = new List<string>();
        var sheetNames = StudentCredentialsWorkbook.SheetNames(classes.Select(c => new WorkbookClass(c.Id, c.Name)).ToList());
        foreach (var (ws, cls) in sheets.Take(classes.Count).Zip(classes))
        {
            if (ws.Name != sheetNames[cls.Id]) problems.Add($"sheet {ws.Position} is not the class at that position");
            if ((ws.Cell(2, 1).GetString(), ws.Cell(2, 2).GetString(), ws.Cell(2, 3).GetString()) != ("Student Name", "Login Email", "Password"))
                problems.Add($"sheet {ws.Name}: header row");
            for (var r = 3; r <= (ws.LastRowUsed()?.RowNumber() ?? 2); r++)
            {
                rows++;
                var (name, email, password) = (ws.Cell(r, 1).GetString(), ws.Cell(r, 2).GetString(), ws.Cell(r, 3).GetString());
                emails.Add(email);
                passwords.Add(password);
                if (!byEmail.TryGetValue(email, out var account)) { problems.Add($"sheet {ws.Name} row {r}: no such account"); continue; }
                if (account.ClassId != cls.Id) problems.Add($"sheet {ws.Name} row {r}: the student is in another class");
                if (account.FullName != name) problems.Add($"sheet {ws.Name} row {r}: the name differs from the student record");
                if (existingIds.Contains(account.Id)) problems.Add($"sheet {ws.Name} row {r}: an existing account got a password");
                if (password.Length != PasswordGenerator.Length) problems.Add($"sheet {ws.Name} row {r}: password length");
                var user = await users.FindByIdAsync(account.Id);
                if (user is null || !await users.CheckPasswordAsync(user, password)) problems.Add($"sheet {ws.Name} row {r}: the password does not open the account");
            }
        }
        if (rows != result.Issued) problems.Add($"{rows} credential rows, {result.Issued} issued");
        if (emails.Distinct(StringComparer.OrdinalIgnoreCase).Count() != emails.Count) problems.Add("an address appears twice");
        if (passwords.Distinct(StringComparer.Ordinal).Count() != passwords.Count) problems.Add("a password appears twice");
        var summaryText = string.Join("\n", sheets[^1].CellsUsed().Select(c => c.GetString()));
        if (passwords.Any(p => summaryText.Contains(p, StringComparison.Ordinal))) problems.Add("a password appears in the Summary");
        foreach (var before in existingBefore)
            if (await db.Users.AsNoTracking().Where(u => u.Id == before.Id).Select(u => u.PasswordHash).SingleAsync() != before.PasswordHash)
                problems.Add("an existing student account's password changed");
        var created = await db.Users.CountAsync() - accountsBefore;
        if (created != result.Issued) problems.Add($"{created} accounts added, {result.Issued} issued");
        var studentRole = await db.Roles.Where(r => r.Name == AppRoles.Student).Select(r => r.Id).SingleAsync();
        var inRole = await db.UserRoles.CountAsync(ur => ur.RoleId == studentRole);
        if (inRole != accounts.Count) problems.Add($"{inRole} accounts in the Student role, {accounts.Count} student accounts");
        if (await db.Users.AnyAsync(u => u.StudentId != null && u.StaffMemberId != null)) problems.Add("an account is linked to a student and a staff member");
        if (accounts.Select(a => a.StudentId).Distinct().Count() != accounts.Count) problems.Add("a student has two accounts");
        var audit = await db.AccountAuditEvents.AsNoTracking().Select(e => (e.Detail ?? "") + "\n" + (e.NewValue ?? "") + "\n" + (e.OldValue ?? "")).ToListAsync();
        if (passwords.Any(p => audit.Any(a => a.Contains(p, StringComparison.Ordinal)))) problems.Add("a password appears in the audit log");

        Console.WriteLine($"Workbook: export {export.Id[..8]}…, {sheets.Count} sheets ({classes.Count} classes + Summary), {rows} credential rows, file {bytes.Length:N0} bytes.");
        Console.WriteLine($"Accounts: {created} created now; {accounts.Count} student accounts in all; {inRole} in the Student role.");
        if (problems.Count == 0)
        {
            Console.WriteLine("Independent verification: passed (every password opens its account; no password outside the class sheets).");
            return 0;
        }
        foreach (var p in problems.Take(50)) Console.Error.WriteLine("  Verification problem: " + p);
        return 4;
    }
}
