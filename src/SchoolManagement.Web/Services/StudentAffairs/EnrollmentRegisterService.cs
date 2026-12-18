using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.Pdf;

namespace SchoolManagement.Web.Services.StudentAffairs;

public sealed class RegisterQuery
{
    public int? AcademicYearId { get; set; }
    public string? Grade { get; set; }
    public int? ClassId { get; set; }

    /// <summary>"current", "left" or "" (all).</summary>
    public string? State { get; set; }
    public string? Search { get; set; }

    /// <summary>True: the active students who have no register number yet (and the entries filters do not apply).</summary>
    public bool Missing { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record RegisterRow(int EntryId, int Number, int StudentId, string FullName, string? FullNameAr, DateOnly? BirthDate, string? Guardian,
    DateOnly? EnrolledOn, string? YearName, string? GradeAtEntry, string? ClassAtEntry, string CurrentClass, StudentStatus Status,
    DateOnly? LeftOn, string? LeavingReason, RegisterEntrySource Source, DateTime AssignedAt, string? AssignedBy);

public sealed class RegisterPage
{
    public required RegisterQuery Query { get; init; }
    public PagedResult<RegisterRow>? Entries { get; init; }
    public PagedResult<SaStudentRow>? MissingStudents { get; init; }
    public required int EntryCount { get; init; }
    public required int MissingCount { get; init; }
    public required int? NextNumber { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Years { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }
    public required IReadOnlyList<(string Code, string Label)> Grades { get; init; }
    public required bool CanManage { get; init; }
    public required bool CanExport { get; init; }
}

public sealed class RegisterAssignForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public int? AcademicYearId { get; set; }

    /// <summary>The joining date when the school has it on record; left empty otherwise (never guessed).</summary>
    public DateOnly? EnrolledOn { get; set; }
    [StringLength(EnrollmentRegisterEntry.NotesMaxLength)] public string? Notes { get; set; }

    public IReadOnlyList<(int Id, string Name)> Years { get; set; } = [];
    public int? NextNumber { get; set; }
    public DateOnly? RecordedAdmissionDate { get; set; }
}

public interface IEnrollmentRegisterService
{
    Task<RegisterPage> ListAsync(RegisterQuery query, CancellationToken ct = default);
    Task<RegisterAssignForm?> AssignFormAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> AssignAsync(RegisterAssignForm form, CancellationToken ct = default);
    Task<(byte[] Pdf, string FileName)> PdfAsync(RegisterQuery query, CancellationToken ct = default);
}

/// <summary>
/// The general enrolment register (سجل القيد العام; research §11): one permanent number per student, given in order and never
/// changed, reused or renumbered. New students get theirs when enrolled from Admissions; a student enrolled before the register
/// existed gets the next number only when an authorised person assigns it (the historical numbering is the school's, not THRYD's).
/// </summary>
public sealed class EnrollmentRegisterService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ICurrentUser user)
    : IEnrollmentRegisterService
{
    public const string RecordType = "RegisterEntry";
    public const string Series = "REGISTER";
    public const string FirstNumberSetting = "StudentAffairs.Register.FirstNumber";
    private const int PageSize = 50;

    /// <summary>
    /// The next register number, taken atomically (MERGE under HOLDLOCK on the counter row: two clerks can never receive the
    /// same number, and a rolled-back enrolment returns it). Call inside the transaction that saves the entry.
    /// </summary>
    public static async Task<int> TakeNumberAsync(SchoolDbContext db, CancellationToken ct)
    {
        var first = await FirstNumberAsync(db, ct);
        return (await db.Database.SqlQueryRaw<int>(
            """
            MERGE [SerialCounters] WITH (HOLDLOCK) AS t
            USING (SELECT {0} AS [SeriesKey], 0 AS [Year]) AS s ON t.[SeriesKey] = s.[SeriesKey] AND t.[Year] = s.[Year]
            WHEN MATCHED THEN UPDATE SET [NextValue] = t.[NextValue] + 1
            WHEN NOT MATCHED THEN INSERT ([SeriesKey], [Year], [NextValue]) VALUES ({0}, 0, {1} + 1)
            OUTPUT ISNULL(deleted.[NextValue], {1}) AS [Value];
            """, Series, first).ToListAsync(ct)).Single();
    }

    /// <summary>The number the register starts at (Settings; 1 when not set). Only used before the first number is given.</summary>
    public static async Task<int> FirstNumberAsync(SchoolDbContext db, CancellationToken ct)
    {
        var raw = await db.Settings.AsNoTracking().Where(s => s.Key == FirstNumberSetting).Select(s => s.Value).FirstOrDefaultAsync(ct);
        return int.TryParse(raw, out var n) && n > 0 ? n : 1;
    }

    /// <summary>The number the next assignment will receive (a preview: the real one is taken when saving).</summary>
    public static async Task<int> PeekNumberAsync(SchoolDbContext db, CancellationToken ct) =>
        await db.SerialCounters.AsNoTracking().Where(c => c.SeriesKey == Series && c.Year == 0).Select(c => (int?)c.NextValue).FirstOrDefaultAsync(ct)
            ?? await FirstNumberAsync(db, ct);

    /// <summary>Adds the register entry of a student enrolled from Admissions (inside the enrolment's transaction).</summary>
    public static async Task<EnrollmentRegisterEntry> AddForEnrollmentAsync(SchoolDbContext db, Student student, int? academicYearId, DateOnly enrolledOn,
        string? gradeCode, string className, ICurrentUser user, CancellationToken ct)
    {
        var entry = new EnrollmentRegisterEntry
        {
            RegisterNumber = await TakeNumberAsync(db, ct), Student = student, Source = RegisterEntrySource.NewEnrollment, EnrolledOn = enrolledOn,
            AcademicYearId = academicYearId, GradeAtEntry = gradeCode, ClassAtEntry = className,
            AssignedAt = SchoolTime.Current.UtcNow, AssignedBy = user.AccountName(), AssignedByStaffId = user.StaffId, UpdatedBy = user.AccountName(),
        };
        db.EnrollmentRegister.Add(entry);
        return entry;
    }

    private IQueryable<RegisterRow> Rows(IQueryable<EnrollmentRegisterEntry> q) => q.Select(e => new RegisterRow(e.Id, e.RegisterNumber, e.StudentId,
        e.Student.FullName, db.StudentRegistrations.Where(r => r.StudentId == e.StudentId).Select(r => r.FullNameAr).FirstOrDefault(), e.Student.BirthDate,
        db.StudentGuardians.Where(l => l.StudentId == e.StudentId && l.EndedAt == null).OrderByDescending(l => l.IsPrimary).ThenBy(l => l.Id).Select(l => l.Guardian.FullName).FirstOrDefault(),
        e.EnrolledOn, e.AcademicYear != null ? e.AcademicYear.Name : null, e.GradeAtEntry, e.ClassAtEntry, e.Student.SchoolClass.Name, e.Student.Status,
        e.LeftOn, e.LeavingReason, e.Source, e.AssignedAt, e.AssignedBy));

    private async Task<(IQueryable<EnrollmentRegisterEntry> Entries, StudentReach Reach)> FilteredAsync(RegisterQuery query, StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        var q = reach.Filter(db.EnrollmentRegister.AsNoTracking(), e => e.Student.SchoolClassId);
        if (query.AcademicYearId is { } y) q = q.Where(e => e.AcademicYearId == y);
        if (SaText.Clean(query.Grade, 10) is { } grade) q = q.Where(e => e.GradeAtEntry == grade);
        if (query.ClassId is { } cid) q = q.Where(e => e.Student.SchoolClassId == cid);
        q = query.State switch
        {
            "current" => q.Where(e => e.LeftOn == null && e.Student.Status == StudentStatus.Active),
            "left" => q.Where(e => e.LeftOn != null || e.Student.Status != StudentStatus.Active),
            _ => q,
        };
        var term = TextNormalizer.CleanText(query.Search);
        if (!string.IsNullOrEmpty(term))
            q = int.TryParse(term, out var number) ? q.Where(e => e.RegisterNumber == number) : q.Where(e => e.Student.FullName.Contains(term));
        return (q, reach);
    }

    public async Task<RegisterPage> ListAsync(RegisterQuery query, CancellationToken ct = default)
    {
        var (entries, reach) = await FilteredAsync(query, StudentAffairsPermission.RegisterView, ct);
        var missingQ = reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active && !db.EnrollmentRegister.Any(e => e.StudentId == s.Id)), s => s.SchoolClassId);
        if (query.Missing && query.ClassId is { } mc) missingQ = missingQ.Where(s => s.SchoolClassId == mc);
        var missingCount = await missingQ.CountAsync(ct);
        var entryCount = await reach.Filter(db.EnrollmentRegister.AsNoTracking(), e => e.Student.SchoolClassId).CountAsync(ct);

        PagedResult<RegisterRow>? entryPage = null;
        PagedResult<SaStudentRow>? missingPage = null;
        if (query.Missing)
        {
            var term = TextNormalizer.CleanText(query.Search);
            if (!string.IsNullOrEmpty(term)) missingQ = missingQ.Where(s => s.FullName.Contains(term));
            var total = await missingQ.CountAsync(ct);
            query.Page = Paging.ClampPage(query.Page, total, PageSize);
            missingPage = new PagedResult<SaStudentRow>
            {
                Items = await SaStudents.Rows(missingQ.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)
                    .Skip((query.Page - 1) * PageSize).Take(PageSize)).ToListAsync(ct),
                TotalCount = total, Page = query.Page, PageSize = PageSize,
            };
        }
        else
        {
            var total = await entries.CountAsync(ct);
            query.Page = Paging.ClampPage(query.Page, total, PageSize);
            entryPage = new PagedResult<RegisterRow>
            {
                Items = await Rows(entries.OrderBy(e => e.RegisterNumber).Skip((query.Page - 1) * PageSize).Take(PageSize)).ToListAsync(ct),
                TotalCount = total, Page = query.Page, PageSize = PageSize,
            };
        }

        var canManage = await access.HasAsync(StudentAffairsPermission.RegisterManage, ct);
        return new RegisterPage
        {
            Query = query, Entries = entryPage, MissingStudents = missingPage, EntryCount = entryCount, MissingCount = missingCount,
            NextNumber = canManage ? await PeekNumberAsync(db, ct) : null,
            Years = (await db.AcademicYears.AsNoTracking().OrderByDescending(y => y.Name).Select(y => new { y.Id, y.Name }).ToListAsync(ct)).Select(y => (y.Id, y.Name)).ToList(),
            Classes = (await reach.Filter(db.Classes.AsNoTracking().Where(c => c.IsActive), c => c.Id).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => new { c.Id, c.Name }).ToListAsync(ct)).Select(c => (c.Id, c.Name)).ToList(),
            Grades = GradeStage.Options(),
            CanManage = canManage, CanExport = await access.HasAsync(StudentAffairsPermission.RegisterExport, ct),
        };
    }

    public async Task<RegisterAssignForm?> AssignFormAsync(int studentId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RegisterManage, studentId, ct);
        if (student is null) return null;
        var recorded = await db.StudentRegistrations.AsNoTracking().Where(r => r.StudentId == studentId).Select(r => r.AdmissionDate).FirstOrDefaultAsync(ct);
        return new RegisterAssignForm
        {
            StudentId = studentId, StudentName = $"{student.FullName} · {student.ClassName}", RecordedAdmissionDate = recorded, EnrolledOn = recorded,
            Years = (await db.AcademicYears.AsNoTracking().OrderByDescending(y => y.Name).Select(y => new { y.Id, y.Name }).ToListAsync(ct)).Select(y => (y.Id, y.Name)).ToList(),
            NextNumber = await PeekNumberAsync(db, ct),
        };
    }

    public async Task<ServiceResult> AssignAsync(RegisterAssignForm form, CancellationToken ct = default)
    {
        var row = await SaStudents.FindAsync(db, access, StudentAffairsPermission.RegisterManage, form.StudentId, ct);
        if (row is null) return ServiceResult.Fail("", "This student no longer exists.");
        if (row.Status != StudentStatus.Active) return ServiceResult.Fail("", "Only a current student can be given a register number here.");
        if (await db.EnrollmentRegister.AnyAsync(e => e.StudentId == form.StudentId, ct)) return ServiceResult.Fail("", "This student already has a register number.");
        var today = SchoolTime.Current.Today;
        if (form.EnrolledOn is { } on && on > today) return ServiceResult.Fail(nameof(form.EnrolledOn), "The joining date cannot be in the future.");
        if (form.AcademicYearId is { } y && !await db.AcademicYears.AnyAsync(a => a.Id == y, ct)) return ServiceResult.Fail(nameof(form.AcademicYearId), "Choose a school year.");

        var student = await db.Students.FirstAsync(s => s.Id == form.StudentId, ct);
        EnrollmentRegisterEntry entry;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            entry = new EnrollmentRegisterEntry
            {
                RegisterNumber = await TakeNumberAsync(db, ct), StudentId = student.Id, Source = RegisterEntrySource.ExistingStudent,
                EnrolledOn = form.EnrolledOn, AcademicYearId = form.AcademicYearId, Notes = SaText.Clean(form.Notes, EnrollmentRegisterEntry.NotesMaxLength),
                // Grade and class are those of today: the register does not invent where the student was when they joined.
                GradeAtEntry = null, ClassAtEntry = null,
                AssignedAt = SchoolTime.Current.UtcNow, AssignedBy = user.AccountName(), AssignedByStaffId = user.StaffId, UpdatedBy = user.AccountName(),
            };
            db.EnrollmentRegister.Add(entry);
            await db.SaveChangesAsync(ct);
            var summary = $"Register number {entry.RegisterNumber} given (student enrolled before the register)" + (entry.EnrolledOn is { } d ? $"; joined {d:d MMM yyyy}" : "; joining date not recorded");
            activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, student.Id, "Register number given", summary);
            activity.Add(ErpModule.StudentAffairs, RecordType, entry.Id, "Number given", summary);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The unique index on the student is the second guard: two clerks assigning at once; the number is rolled back.
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "This student was given a register number by someone else at the same time. Reload the page.");
        }
        return ServiceResult.Ok(entry.Id);
    }

    public async Task<(byte[] Pdf, string FileName)> PdfAsync(RegisterQuery query, CancellationToken ct = default)
    {
        query.Missing = false;
        var (entries, _) = await FilteredAsync(query, StudentAffairsPermission.RegisterExport, ct);
        var rows = await Rows(entries.OrderBy(e => e.RegisterNumber)).ToListAsync(ct);
        var header = await OfficialHeader.LoadAsync(db, ct);
        var filters = new List<(string Label, string? Value)>();
        if (query.AcademicYearId is { } y) filters.Add(("العام الدراسي:", await db.AcademicYears.Where(a => a.Id == y).Select(a => a.Name).FirstOrDefaultAsync(ct)));
        if (SaText.Clean(query.Grade, 10) is { } g) filters.Add(("الصف عند القيد:", g));
        if (query.ClassId is { } c) filters.Add(("الفصل الحالي:", await db.Classes.Where(x => x.Id == c).Select(x => x.Name).FirstOrDefaultAsync(ct)));
        if (query.State == "current") filters.Add(("المقيدون حاليًا", null));
        if (query.State == "left") filters.Add(("المحولون والمنقطعون", null));
        activity.Add(ErpModule.StudentAffairs, RecordType, 0, "Register printed",
            $"{rows.Count} entries{(filters.Count == 0 ? "" : " · " + string.Join(" · ", filters.Select(f => f.Value is null ? f.Label : $"{f.Label} {f.Value}")))}");
        await db.SaveChangesAsync(ct);
        var printedBy = user.AccountName();
        var pdf = RegisterPdf.Render(header, rows, filters, SchoolTime.Current.Now, printedBy);
        return (pdf, $"enrolment-register-{SchoolTime.Current.Today:yyyy-MM-dd}.pdf");
    }
}

/// <summary>The printable Arabic register: A4 landscape, right to left, numbered pages with the school's header.</summary>
public static class RegisterPdf
{
    private static readonly string[] Fonts = ["Noto Sans Arabic", "Manrope", "Lato"];

    /// <summary>True when the text has no Arabic letters (a year such as "2026–2027", a class code, a date or a Latin name): such a
    /// value is laid out left to right, otherwise the right-to-left page reverses its parts ("2027–2026").</summary>
    public static bool IsLatin(string? text) => !string.IsNullOrEmpty(text) && !text.Any(ch => ch is >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F' or >= '\uFB50' and <= '\uFEFF');

    /// <summary>A table cell: Arabic text right to left, a Latin or numeric value left to right (still right-aligned with the column).</summary>
    private static void Value(IContainer cell, string text, float? size = null, string? color = null)
    {
        var block = IsLatin(text) ? cell.ContentFromLeftToRight().AlignRight().Text(text) : cell.Text(text);
        if (size is { } s) block.FontSize(s);
        if (color is not null) block.FontColor(color);
    }

    private static string Status(RegisterRow r) => r.LeftOn is not null || r.Status != StudentStatus.Active
        ? r.Status switch { StudentStatus.Transferred => "محول", StudentStatus.Graduated => "متخرج", _ => "غير مقيد" }
        : "مقيد";

    public static byte[] Render(OfficialHeader header, IReadOnlyList<RegisterRow> rows, IReadOnlyList<(string Label, string? Value)> filters, DateTime printedAt, string? printedBy)
    {
        PdfExportService.EnsureConfigured();
        const string notRecorded = "غير مسجل";
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(24);
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(x => x.FontFamily(Fonts).FontSize(8.5f).FontColor("#131829").LineHeight(1.25f));
            page.Header().PaddingBottom(8).Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("جمهورية مصر العربية").SemiBold();
                        c.Item().Text(header.DirectorateAr ?? $"المديرية التعليمية: {notRecorded}");
                        c.Item().Text(header.AdministrationAr ?? $"الإدارة التعليمية: {notRecorded}");
                        c.Item().Text(header.SchoolNameAr ?? $"المدرسة: {notRecorded}").SemiBold();
                    });
                    row.RelativeItem().AlignCenter().AlignMiddle().Column(c =>
                    {
                        c.Item().AlignCenter().Text("سجل القيد العام").FontSize(16).Bold();
                        // Each filter is a label and its value side by side; a Latin or numeric value gets its own left-to-right box
                        // (inside one Arabic line the bidi algorithm prints "2026–2027" as "2027–2026", and the PDF text engine
                        // ignores left-to-right marks: found in the P1 rehearsal).
                        if (filters.Count > 0) c.Item().AlignCenter().Row(r =>
                        {
                            for (var i = 0; i < filters.Count; i++)
                            {
                                if (i > 0) r.AutoItem().PaddingHorizontal(4).Text("·").FontSize(8.5f).FontColor("#3d4458");
                                r.AutoItem().Text(filters[i].Label).FontSize(8.5f).FontColor("#3d4458");
                                if (filters[i].Value is { } v) Value(r.AutoItem().PaddingRight(3), v, 8.5f, "#3d4458");
                            }
                        });
                    });
                    row.RelativeItem().AlignLeft().Column(c =>
                    {
                        c.Item().AlignLeft().Text($"تاريخ الطباعة: {printedAt.ToString("yyyy/MM/dd " + TimeText.Pattern, System.Globalization.CultureInfo.InvariantCulture)}").FontSize(8);
                        c.Item().AlignLeft().Text($"طُبع بواسطة: {(string.IsNullOrWhiteSpace(printedBy) ? notRecorded : printedBy)}").FontSize(8);
                        c.Item().AlignLeft().Text($"عدد القيود: {rows.Count}").FontSize(8);
                    });
                });
                col.Item().PaddingTop(6).LineHorizontal(0.8f).LineColor("#9aa1b2");
            });
            page.Content().Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(42);   // number
                    c.RelativeColumn(3.2f); // name
                    c.ConstantColumn(58);   // birth
                    c.RelativeColumn(2.2f); // guardian
                    c.ConstantColumn(58);   // enrolled
                    c.ConstantColumn(58);   // year
                    c.ConstantColumn(64);   // grade/class at entry
                    c.ConstantColumn(48);   // current class
                    c.ConstantColumn(50);   // status
                    c.ConstantColumn(58);   // left on
                    c.RelativeColumn(2f);   // leaving reason
                });
                static IContainer Cell(IContainer c) => c.Border(0.4f).BorderColor("#c9cdd8").PaddingVertical(3).PaddingHorizontal(4);
                static IContainer Head(IContainer c) => Cell(c).Background("#eef0f5");
                t.Header(h =>
                {
                    foreach (var title in new[] { "رقم القيد", "اسم الطالب", "تاريخ الميلاد", "ولي الأمر", "تاريخ القيد", "العام الدراسي", "الصف/الفصل عند القيد", "الفصل الحالي", "الحالة", "تاريخ الترك", "سبب الترك" })
                        h.Cell().Element(Head).Text(title).SemiBold().FontSize(8);
                });
                foreach (var r in rows)
                {
                    t.Cell().Element(Cell).Text(r.Number.ToString()).SemiBold();
                    if (r.FullNameAr is { } ar) Value(t.Cell().Element(Cell), ar);
                    else t.Cell().Element(Cell).Column(c =>
                    {
                        // No Arabic name recorded: say so, and show the recorded name on its own line (never a guessed Arabic name).
                        c.Item().Text($"الاسم العربي: {notRecorded}").FontColor("#5b6275");
                        Value(c.Item(), r.FullName);
                    });
                    Value(t.Cell().Element(Cell), r.BirthDate is { } b ? b.ToString("yyyy/MM/dd") : notRecorded);
                    Value(t.Cell().Element(Cell), r.Guardian ?? notRecorded);
                    Value(t.Cell().Element(Cell), r.EnrolledOn is { } e ? e.ToString("yyyy/MM/dd") : notRecorded);
                    Value(t.Cell().Element(Cell), r.YearName ?? notRecorded);
                    Value(t.Cell().Element(Cell), r.ClassAtEntry ?? r.GradeAtEntry ?? notRecorded);
                    Value(t.Cell().Element(Cell), r.CurrentClass);
                    t.Cell().Element(Cell).Text(Status(r));
                    Value(t.Cell().Element(Cell), r.LeftOn is { } l ? l.ToString("yyyy/MM/dd") : "—");
                    Value(t.Cell().Element(Cell), r.LeavingReason ?? "—");
                }
            });
            page.Footer().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text("أرقام القيد دائمة: لا يعاد استخدامها ولا يعاد ترقيمها.").FontSize(7.5f).FontColor("#5b6275");
                row.RelativeItem().AlignLeft().Text(x =>
                {
                    x.DefaultTextStyle(s => s.FontSize(8));
                    x.Span("صفحة ");
                    x.CurrentPageNumber();
                    x.Span(" من ");
                    x.TotalPages();
                });
            });
        })).GeneratePdf();
    }
}
