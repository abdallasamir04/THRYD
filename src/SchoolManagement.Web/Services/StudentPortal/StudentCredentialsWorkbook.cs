using System.Globalization;
using ClosedXML.Excel;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentPortal;

public sealed record WorkbookClass(int Id, string Name);

/// <summary>One student's credentials, issued in this operation (the only place a password ever appears).</summary>
public sealed record IssuedCredential(int StudentId, int ClassId, string FullName, int? ListNumber, string Email, string Password);

/// <summary>Counts of one class in the Summary sheet (no passwords).</summary>
public sealed record ClassCount(int ClassId, string ClassName, int Students, int Active, int Issued, int Existing, int Failed, int Skipped, int NeedsReview);

/// <summary>A student who got no credentials, and why (Summary sheet; no passwords).</summary>
public sealed record CredentialProblem(string FullName, string ClassName, string Outcome, string Reason);

/// <summary>Everything the Summary sheet reports. Never holds a password.</summary>
public sealed class CredentialSummary
{
    public CredentialExportKind Kind { get; init; }
    public DateTime GeneratedAtUtc { get; init; }
    public string GeneratedBy { get; init; } = "";
    public int Considered { get; init; }
    public int Active { get; init; }
    public int Issued { get; init; }
    public int Existing { get; init; }
    public int Failed { get; init; }
    public int Skipped { get; init; }
    public int NeedsReview { get; init; }
    public int NumberedAddresses { get; init; }
    public int CompoundNames { get; init; }
    public int StaffConflicts { get; init; }
    public IReadOnlyList<ClassCount> PerClass { get; init; } = [];
    public IReadOnlyList<CredentialProblem> Problems { get; init; } = [];
}

/// <summary>
/// The student login credentials workbook (Decisions 6 and 21): one worksheet for every class, in class order, each with only
/// its own students who were given credentials in this operation (Student Name | Login Email | Password), then a final
/// "Summary" worksheet with totals and per-class counts and no passwords. A normal .xlsx (not encrypted). Every cell is text
/// with a quote prefix, so a password starting with = + - @ is never read as a formula.
/// </summary>
public static class StudentCredentialsWorkbook
{
    public const string SummarySheet = "Summary";
    public static readonly string[] Headers = ["Student Name", "Login Email", "Password"];
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static string FileName(DateTime generatedUtc) =>
        $"THRYD_Student_Login_Credentials_{SchoolTime.Current.ToLocal(generatedUtc).ToString("yyyy-MM-dd_HHmm", C)}.xlsx";

    public static string KindLabel(CredentialExportKind k) => k switch
    {
        CredentialExportKind.Provisioning => "Account creation (all students)",
        CredentialExportKind.CreateAccount => "Account creation (one student)",
        CredentialExportKind.ResetPassword => "Password reset (one student)",
        CredentialExportKind.ClassReset => "Password reset (one class)",
        _ => "Unknown",
    };

    /// <summary>A valid, unique worksheet name for a class (Excel: at most 31 characters, none of : \ / ? * [ ]).</summary>
    public static IReadOnlyDictionary<int, string> SheetNames(IReadOnlyList<WorkbookClass> classes)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { SummarySheet };
        var result = new Dictionary<int, string>();
        foreach (var c in classes)
        {
            var clean = new string(c.Name.Where(ch => ":\\/?*[]".IndexOf(ch) < 0).ToArray()).Trim().Trim('\'');
            if (clean.Length == 0) clean = "Class " + c.Id.ToString(C);
            if (clean.Length > 31) clean = clean[..31];
            var name = clean;
            for (var n = 2; !used.Add(name); n++) name = (clean.Length > 27 ? clean[..27] : clean) + " (" + n.ToString(C) + ")";
            result[c.Id] = name;
        }
        return result;
    }

    private static void Text(IXLCell cell, string value)
    {
        cell.Style.NumberFormat.Format = "@";
        cell.Style.IncludeQuotePrefix = true;
        cell.SetValue(value);
    }

    public static byte[] Build(IReadOnlyList<WorkbookClass> classes, IReadOnlyList<IssuedCredential> issued, CredentialSummary summary)
    {
        using var wb = new XLWorkbook();
        wb.Properties.Author = "";
        wb.Properties.Company = "";
        wb.Properties.Title = "Student login credentials";
        var local = SchoolTime.Current.ToLocal(summary.GeneratedAtUtc).ToString("yyyy-MM-dd " + TimeText.Pattern, C);
        var names = SheetNames(classes);
        var byClass = issued.GroupBy(r => r.ClassId).ToDictionary(g => g.Key, g => g
            .OrderBy(r => r.ListNumber ?? int.MaxValue).ThenBy(r => r.FullName, StringComparer.OrdinalIgnoreCase).ToList());

        foreach (var c in classes)
        {
            var ws = wb.Worksheets.Add(names[c.Id]);
            Text(ws.Cell(1, 1), $"CONFIDENTIAL — {c.Name} — Student login credentials — generated {local} (school time)");
            ws.Range(1, 1, 1, 3).Merge();
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#9B1C1C");
            for (var i = 0; i < Headers.Length; i++) Text(ws.Cell(2, i + 1), Headers[i]);
            var header = ws.Range(2, 1, 2, 3);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
            var row = 3;
            foreach (var r in byClass.GetValueOrDefault(c.Id) ?? [])
            {
                Text(ws.Cell(row, 1), r.FullName);
                Text(ws.Cell(row, 2), r.Email);
                Text(ws.Cell(row, 3), r.Password);
                ws.Cell(row, 3).Style.Font.FontName = "Consolas";
                row++;
            }
            var table = ws.Range(2, 1, Math.Max(2, row - 1), 3);
            table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Range(2, 1, Math.Max(2, row - 1), 3).SetAutoFilter();
            ws.Column(1).Width = 38;
            ws.Column(2).Width = 40;
            ws.Column(3).Width = 28;
            ws.SheetView.FreezeRows(2);
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.SetRowsToRepeatAtTop(2, 2);
        }

        WriteSummary(wb.Worksheets.Add(SummarySheet), summary, local);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void WriteSummary(IXLWorksheet ws, CredentialSummary s, string local)
    {
        var r = 1;
        void Line(string label, string value)
        {
            Text(ws.Cell(r, 1), label);
            Text(ws.Cell(r, 2), value);
            ws.Cell(r, 1).Style.Font.Bold = true;
            r++;
        }
        Text(ws.Cell(r, 1), "CONFIDENTIAL — Student login credentials — Summary (contains no passwords)");
        ws.Cell(r, 1).Style.Font.Bold = true;
        r += 2;
        Line("Generated at", local + " (school time)");
        Line("Generated by", s.GeneratedBy);
        Line("Operation", KindLabel(s.Kind));
        r++;
        Line("Students considered", s.Considered.ToString(C));
        Line("Active students", s.Active.ToString(C));
        Line(s.Kind is CredentialExportKind.ResetPassword or CredentialExportKind.ClassReset ? "Passwords reset" : "Accounts created", s.Issued.ToString(C));
        Line("Accounts already existing", s.Existing.ToString(C));
        Line("Failed", s.Failed.ToString(C));
        Line("Skipped (not active)", s.Skipped.ToString(C));
        Line("Needs review", s.NeedsReview.ToString(C));
        r++;
        Line("Numbered addresses", s.NumberedAddresses.ToString(C));
        Line("Compound-name rule applied", s.CompoundNames.ToString(C));
        Line("Numbered because of a staff address", s.StaffConflicts.ToString(C));
        r++;

        string[] perClass = ["Class", "Students", "Active", "Credentials in this file", "Existing accounts", "Failed", "Skipped (not active)", "Needs review"];
        for (var i = 0; i < perClass.Length; i++) { Text(ws.Cell(r, i + 1), perClass[i]); ws.Cell(r, i + 1).Style.Font.Bold = true; }
        ws.Range(r, 1, r, perClass.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF7");
        r++;
        foreach (var c in s.PerClass)
        {
            Text(ws.Cell(r, 1), c.ClassName);
            int[] values = [c.Students, c.Active, c.Issued, c.Existing, c.Failed, c.Skipped, c.NeedsReview];
            for (var i = 0; i < values.Length; i++) ws.Cell(r, i + 2).SetValue(values[i]);
            r++;
        }
        Text(ws.Cell(r, 1), "Total");
        ws.Cell(r, 1).Style.Font.Bold = true;
        int[] totals = [s.PerClass.Sum(c => c.Students), s.PerClass.Sum(c => c.Active), s.PerClass.Sum(c => c.Issued), s.PerClass.Sum(c => c.Existing),
            s.PerClass.Sum(c => c.Failed), s.PerClass.Sum(c => c.Skipped), s.PerClass.Sum(c => c.NeedsReview)];
        for (var i = 0; i < totals.Length; i++) { ws.Cell(r, i + 2).SetValue(totals[i]); ws.Cell(r, i + 2).Style.Font.Bold = true; }
        r += 2;

        if (s.Problems.Count > 0)
        {
            string[] head = ["Student Name", "Class", "Outcome", "Reason"];
            Text(ws.Cell(r, 1), "Students without credentials in this file (no passwords)");
            ws.Cell(r, 1).Style.Font.Bold = true;
            r++;
            for (var i = 0; i < head.Length; i++) { Text(ws.Cell(r, i + 1), head[i]); ws.Cell(r, i + 1).Style.Font.Bold = true; }
            r++;
            foreach (var p in s.Problems)
            {
                Text(ws.Cell(r, 1), p.FullName); Text(ws.Cell(r, 2), p.ClassName); Text(ws.Cell(r, 3), p.Outcome); Text(ws.Cell(r, 4), p.Reason);
                r++;
            }
            r++;
        }
        Text(ws.Cell(r, 1), "Keep this file private: store it only in an owner-only folder, never e-mail it or put it on a shared drive.");
        ws.Column(1).Width = 40;
        for (var i = 2; i <= 8; i++) ws.Column(i).Width = 18;
    }

    /// <summary>
    /// Reads the saved file back: one sheet per class in order then Summary last, the exact headers, each class sheet with
    /// exactly its own issued students, every password present where expected and none anywhere in the Summary.
    /// Returns null when correct, else what is wrong.
    /// </summary>
    public static string? Verify(byte[] content, IReadOnlyList<WorkbookClass> classes, IReadOnlyList<IssuedCredential> issued)
    {
        using var wb = new XLWorkbook(new MemoryStream(content));
        var names = SheetNames(classes);
        var sheets = wb.Worksheets.OrderBy(w => w.Position).ToList();
        if (sheets.Count != classes.Count + 1) return $"Expected {classes.Count + 1} worksheets, found {sheets.Count}.";
        if (sheets[^1].Name != SummarySheet) return "The Summary worksheet is not the last one.";
        for (var i = 0; i < classes.Count; i++)
        {
            var ws = sheets[i];
            if (ws.Name != names[classes[i].Id]) return $"Worksheet {i + 1} should be {names[classes[i].Id]}.";
            for (var h = 0; h < Headers.Length; h++)
                if (ws.Cell(2, h + 1).GetString() != Headers[h]) return $"{ws.Name}: wrong column headers.";
            var expected = issued.Where(r => r.ClassId == classes[i].Id).ToDictionary(r => r.Email, StringComparer.OrdinalIgnoreCase);
            var last = ws.LastRowUsed()?.RowNumber() ?? 2;
            if (last - 2 != expected.Count) return $"{ws.Name}: expected {expected.Count} students, found {last - 2}.";
            for (var row = 3; row <= last; row++)
            {
                var email = ws.Cell(row, 2).GetString();
                if (!expected.TryGetValue(email, out var cred) || cred.Password != ws.Cell(row, 3).GetString() || cred.FullName != ws.Cell(row, 1).GetString())
                    return $"{ws.Name}: row {row} does not match the generated credentials.";
            }
        }
        var summaryText = string.Join("\n", sheets[^1].CellsUsed().Select(c => c.GetString()));
        if (issued.Any(r => summaryText.Contains(r.Password, StringComparison.Ordinal))) return "The Summary worksheet contains a password.";
        return null;
    }
}
