using System.Globalization;
using ClosedXML.Excel;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Pdf;

namespace SchoolManagement.Web.Services.Excel;

/// <summary>
/// Classes page → Download Summary Excel / Download Students Excel. Built from the same <see cref="ClassRoster"/> and the same
/// rules (<see cref="ClassRosterReports"/>: order, stage, grade, available places, capacity status) as the two PDFs, so both
/// formats always agree. Read-only; student ids are never written.
/// </summary>
public sealed partial class ExcelExportService
{
    private const string NotAssignedText = "Not Assigned";
    private static readonly XLColor Brand = XLColor.FromHtml("#6D28D9");
    private static readonly XLColor Ink = XLColor.FromHtml("#131829");
    private static readonly XLColor Muted = XLColor.FromHtml("#5F6A82");
    private static readonly XLColor Zebra = XLColor.FromHtml("#F7F8FC");
    private static readonly XLColor StatFill = XLColor.FromHtml("#F3EEFF");
    private const string DateTimeFormat = "d mmm yyyy, h:mm AM/PM";

    private static string Assigned(string? name) => string.IsNullOrWhiteSpace(name) || name == ClassRosterReports.NotAssigned ? NotAssignedText : name;

    /// <summary>"Lower Elementary (Grades 1–3)" for a multi-grade group; "KG1", "Pre-K"… for a single grade.</summary>
    private static string GroupLabel(RosterGroup g) => g.Grades.StartsWith("Grade", StringComparison.Ordinal) ? $"{g.Title} ({g.Grades})" : g.Title;

    /// <summary>Title (school · report) and the academic year / export line, as on the PDFs.</summary>
    private static void TitleBlock(IXLWorksheet ws, string title, string schoolName, string? academicYear, int lastColumn)
    {
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 15;
        ws.Cell(1, 1).Style.Font.FontColor = Ink;
        ws.Row(1).Height = 24;
        ws.Cell(2, 1).Value = $"THRYD · {schoolName}" + (string.IsNullOrWhiteSpace(academicYear) ? "" : $" · Academic Year {academicYear}")
            + $" · Exported {SchoolTime.Current.Now:d MMM yyyy, h:mm tt}";
        ws.Cell(2, 1).Style.Font.FontColor = Brand;
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Range(3, 1, 3, Math.Max(1, lastColumn)).Style.Border.TopBorder = XLBorderStyleValues.Medium;
        ws.Range(3, 1, 3, Math.Max(1, lastColumn)).Style.Border.TopBorderColor = Brand;
    }

    /// <summary>An Excel table (filters, banded rows) with the THRYD header colours; returns the table.</summary>
    private static IXLTable DataTable(IXLWorksheet ws, int headerRow, IReadOnlyList<string> headers, int rows, string name)
    {
        for (var i = 0; i < headers.Count; i++) ws.Cell(headerRow, i + 1).Value = headers[i];
        var table = ws.Range(headerRow, 1, headerRow + rows, headers.Count).CreateTable(name);
        table.Theme = XLTableTheme.None;
        table.ShowAutoFilter = true;
        var head = ws.Range(headerRow, 1, headerRow, headers.Count);
        head.Style.Font.Bold = true;
        head.Style.Font.FontColor = HeaderText;
        head.Style.Fill.BackgroundColor = HeaderFill;
        head.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(headerRow).Height = 22;
        for (var r = 1; r <= rows; r++)
        {
            var line = ws.Range(headerRow + r, 1, headerRow + r, headers.Count);
            if (r % 2 == 0) line.Style.Fill.BackgroundColor = Zebra;
            line.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            line.Style.Border.BottomBorderColor = Border;
            line.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(headerRow + r).Height = 18;
        }
        return table;
    }

    private static void Portrait(IXLWorksheet ws, int titleRows)
    {
        ws.PageSetup.PageOrientation = XLPageOrientation.Portrait;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(titleRows, titleRows);
    }

    // ------------------------------------------------------------------ Download Summary Excel

    public byte[] ClassesSummary(ClassRoster r, string schoolName, string? academicYear)
    {
        var placed = ClassRosterReports.Placed(r).ToList();
        var all = placed.Select(x => x.Class).ToList();
        using var wb = new XLWorkbook();

        // Overview: key figures in large type.
        var ov = wb.Worksheets.Add("Overview");
        TitleBlock(ov, "Classes Summary", schoolName, academicYear, 3);
        var info = new (string Label, object Value)[]
        {
            ("School", schoolName), ("Academic Year", academicYear ?? "—"), ("Exported", SchoolTime.Current.Now),
        };
        var row = 4;
        foreach (var (label, value) in info)
        {
            ov.Cell(row, 1).Value = label;
            ov.Cell(row, 1).Style.Font.Bold = true;
            ov.Cell(row, 1).Style.Font.FontColor = Muted;
            if (value is DateTime dt) { ov.Cell(row, 2).Value = dt; ov.Cell(row, 2).Style.DateFormat.Format = DateTimeFormat; }
            else ov.Cell(row, 2).Value = value.ToString();
            ov.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            row++;
        }
        row++;
        ov.Cell(row, 1).Value = "Key statistics";
        ov.Cell(row, 1).Style.Font.Bold = true;
        ov.Cell(row, 1).Style.Font.FontSize = 12;
        row++;
        var stats = new (string Label, int Value)[]
        {
            ("Total classes", all.Count), ("Active classes", all.Count(c => c.IsActive)), ("Inactive classes", all.Count(c => !c.IsActive)),
            ("Total enrolled students", all.Sum(c => c.Students.Count)), ("Total capacity", all.Sum(c => c.Capacity)),
            ("Available places", ClassRosterReports.Free(all)),
        };
        var first = row;
        foreach (var (label, value) in stats)
        {
            ov.Cell(row, 1).Value = label;
            ov.Cell(row, 1).Style.Font.Bold = true;
            ov.Cell(row, 2).Value = value;
            ov.Cell(row, 2).Style.NumberFormat.Format = "#,##0";
            ov.Cell(row, 2).Style.Font.Bold = true;
            ov.Cell(row, 2).Style.Font.FontSize = 14;
            ov.Cell(row, 2).Style.Font.FontColor = Brand;
            ov.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            ov.Row(row).Height = 22;
            row++;
        }
        var block = ov.Range(first, 1, row - 1, 2);
        block.Style.Fill.BackgroundColor = StatFill;
        block.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        block.Style.Border.OutsideBorderColor = Border;
        block.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        block.Style.Border.InsideBorderColor = Border;
        ov.Cell(row + 1, 1).Value = "Homeroom Teachers and Co-Teachers are the current academic year's teaching teams (KG Stage classes). "
            + "“Not Assigned” means no one is recorded. Coordinators are the Management Team's stage coordinators.";
        ov.Cell(row + 1, 1).Style.Font.Italic = true;
        ov.Cell(row + 1, 1).Style.Font.FontColor = Muted;
        // A note (not a data table): wrapped over the two columns so the sheet prints at full size.
        var note = ov.Range(row + 1, 1, row + 1, 2).Merge();
        note.Style.Alignment.WrapText = true;
        note.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ov.Row(row + 1).Height = 48;
        ov.Column(1).Width = 28;
        ov.Column(2).Width = 34;
        ov.Column(3).Width = 4;
        Portrait(ov, 1);

        // Stage Summary: one row per stage group (grade), with totals.
        var st = wb.Worksheets.Add("Stage Summary");
        TitleBlock(st, "Stage Summary", schoolName, academicYear, 7);
        var groups = r.Stages.SelectMany(s => s.Groups.Select(g => (Stage: s.Title, Grade: GroupLabel(g), Classes: g.Classes.ToList(), g.Coordinator)))
            .Concat(r.Other.Count == 0 ? [] : [("Other classes", "No stage", r.Other.ToList(), (string?)null)])
            .ToList();
        var stTable = DataTable(st, 4, ["Stage Name", "Grade", "Number of Classes", "Enrolled Students", "Total Capacity", "Available Places", "Coordinator"],
            groups.Count, "StageSummary");
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var line = 5 + i;
            st.Cell(line, 1).Value = g.Stage;
            st.Cell(line, 2).Value = g.Grade;
            st.Cell(line, 3).Value = g.Classes.Count;
            st.Cell(line, 4).Value = g.Classes.Sum(c => c.Students.Count);
            st.Cell(line, 5).Value = g.Classes.Sum(c => c.Capacity);
            st.Cell(line, 6).Value = ClassRosterReports.Free(g.Classes);
            st.Cell(line, 7).Value = Assigned(g.Coordinator);
        }
        stTable.ShowTotalsRow = true;
        stTable.Field(0).TotalsRowLabel = "Total";
        foreach (var f in new[] { 2, 3, 4, 5 }) stTable.Field(f).TotalsRowFunction = XLTotalsRowFunction.Sum;
        st.Row(5 + groups.Count).Style.Font.Bold = true;
        st.Range(5, 3, 5 + groups.Count, 6).Style.NumberFormat.Format = "#,##0";
        st.SheetView.FreezeRows(4);
        st.Columns(1, 7).AdjustToContents(4, 5 + groups.Count, 12, 60);
        Portrait(st, 4);

        // Class Summary: one row per class, in the Classes pages' order.
        var cs = wb.Worksheets.Add("Class Summary");
        TitleBlock(cs, "Class Summary", schoolName, academicYear, 11);
        DataTable(cs, 4, ["Class Name", "Academic Stage", "Grade", "Enrolled Students", "Class Capacity", "Available Places", "Capacity Status", "Status",
            "Homeroom Teacher", "Co-Teacher", "Stage Coordinator"], placed.Count, "ClassSummary");
        for (var i = 0; i < placed.Count; i++)
        {
            var (c, stage, coordinator) = placed[i];
            var line = 5 + i;
            cs.Cell(line, 1).Value = c.Name;
            cs.Cell(line, 1).Style.Font.Bold = true;
            cs.Cell(line, 2).Value = stage;
            cs.Cell(line, 3).Value = ClassRosterReports.Grade(c);
            cs.Cell(line, 4).Value = c.Students.Count;
            cs.Cell(line, 5).Value = c.Capacity;
            cs.Cell(line, 6).Value = ClassRosterReports.Free(c);
            cs.Cell(line, 7).Value = ClassRosterReports.CapacityNote(c) ?? "Available";
            cs.Cell(line, 8).Value = c.IsActive ? "Active" : "Inactive";
            cs.Cell(line, 9).Value = Assigned(c.Homeroom);
            cs.Cell(line, 10).Value = Assigned(c.CoTeacher);
            cs.Cell(line, 11).Value = Assigned(coordinator);
        }
        cs.SheetView.FreezeRows(4);
        cs.SheetView.FreezeColumns(1);
        cs.Columns(1, 11).AdjustToContents(4, 4 + placed.Count, 12, 60);
        cs.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        cs.PageSetup.PaperSize = XLPaperSize.A4Paper;
        cs.PageSetup.FitToPages(1, 0);
        cs.PageSetup.SetRowsToRepeatAtTop(4, 4);

        ov.SetTabActive();
        return Save(wb);
    }

    // ------------------------------------------------------------------ Download Students Excel

    /// <summary>A valid, unique worksheet name (≤ 31 characters, no : \ / ? * [ ], not "History").</summary>
    private static string SheetName(string name, ISet<string> used)
    {
        var clean = new string(name.Select(ch => ":\\/?*[]".Contains(ch) ? '-' : ch).ToArray()).Trim('\'', ' ');
        if (clean.Length == 0 || clean.Equals("History", StringComparison.OrdinalIgnoreCase)) clean = $"Class {clean}".Trim();
        if (clean.Length > 31) clean = clean[..31];
        var candidate = clean;
        for (var n = 2; used.Contains(candidate); n++)
        {
            var suffix = $" ({n})";
            candidate = (clean.Length + suffix.Length > 31 ? clean[..(31 - suffix.Length)] : clean) + suffix;
        }
        used.Add(candidate);
        return candidate;
    }

    /// <summary>An Excel table name: letters, digits and underscores, unique in the workbook.</summary>
    private static string TableName(string prefix, string name, ISet<string> used)
    {
        var clean = prefix + "_" + new string(name.Select(ch => char.IsAsciiLetterOrDigit(ch) ? ch : '_').ToArray());
        var candidate = clean;
        for (var n = 2; !used.Add(candidate); n++) candidate = $"{clean}_{n}";
        return candidate;
    }

    /// <summary>
    /// Download Students Excel: the Student Register (<see cref="StudentRegister"/>, the PDF's exact data) as one workbook with
    /// a worksheet per class, designed like the PDF page: a light header card on one central axis (the THRYD logo, the class
    /// name, then the academic year and the student count), a navy heading band, hairlines between students. Each sheet is
    /// the Students list of that class: No., Student Name with its mark, REL, Second Language when the class has any,
    /// Dismissal · Parent and Added, in the list's order, with the official list's row colour on the row, its name colour on
    /// the name and the star (★) or other printed mark beside the name. A native Excel table (filters, sorting), a frozen
    /// heading row, and an A4 portrait print of one page per class. No banding, so a coloured row is always the list's.
    /// </summary>
    public byte[] ClassesStudents(StudentRegister register, byte[]? logo)
    {
        const int headerRow = 6;                 // 1 margin, 2–4 the header card, 5 spacer, 6 column headings, 7… students
        const string font = "Segoe UI";          // a clean sans available wherever Excel runs on Windows; the PDF uses Manrope
        const string star = "★";
        static XLColor C(string hex) => XLColor.FromHtml(hex);
        var navy = C(StudentRegisters.Palette.Navy);
        var muted = C(StudentRegisters.Palette.Muted);
        var label = C(StudentRegisters.Palette.Label);
        var rule = C(StudentRegisters.Palette.RowRule);
        var year = StudentRegisters.Year(register.AcademicYear);

        using var wb = new XLWorkbook();
        wb.Style.Font.FontName = font;
        wb.Style.Font.FontSize = 11;
        wb.Properties.Title = year is null ? StudentRegisters.Title : $"{StudentRegisters.Title} — {year}";
        wb.Properties.Author = register.SchoolName ?? "THRYD";
        wb.Properties.Company = register.SchoolName ?? "";
        var sheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tableNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // One name width for every sheet, so the workbook reads the same from class to class; long names stay fully visible.
        var longest = register.Classes.SelectMany(c => c.Students).Select(s => s.FullName.Length + (StudentRegisters.Mark(s) is { } m ? m.Length + 1 : 0))
            .DefaultIfEmpty(0).Max();
        var nameWidth = Math.Clamp(longest * 1.15 + 5, 34, 72);

        foreach (var c in register.Classes)
        {
            var ws = wb.Worksheets.Add(SheetName(c.Name, sheetNames));
            ws.ShowGridLines = false;

            // The register's columns, in the list's order (Second Language only when the class has one), from column B.
            var columns = new List<(string Header, double Width)>
            {
                // Each heading has room beside its filter button.
                (StudentRegisters.NumberHeader, 11), (StudentRegisters.NameHeader, nameWidth), (StudentRegisters.ReligionHeader, 10.5),
            };
            if (c.ShowSecondLanguage) columns.Add((StudentRegisters.LanguageHeader, 25));
            columns.Add((StudentRegisters.ContactHeader, 27));
            columns.Add((StudentRegisters.AddedHeader, 15));
            const int first = 2;
            var lastCol = first + columns.Count - 1;
            int Col(string header) => first + columns.FindIndex(x => x.Header == header);
            ws.Column(1).Width = 2.5;                    // a quiet left margin
            for (var i = 0; i < columns.Count; i++) ws.Column(first + i).Width = columns[i].Width;
            ws.Column(lastCol + 1).Width = 2.5;

            // ---- The header card (rows 2–4), on one central axis like the PDF ----
            ws.Row(1).Height = 8;
            ws.Row(2).Height = 26;
            ws.Row(3).Height = 40;
            ws.Row(4).Height = 30;
            ws.Row(5).Height = 12;
            var card = ws.Range(2, first, 4, lastCol);
            card.Style.Fill.BackgroundColor = C(StudentRegisters.Palette.Card);
            card.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            card.Style.Border.OutsideBorderColor = C(StudentRegisters.Palette.CardBorder);

            // The logo, centred over the table: the table's width in points from the column widths, the picture's offset in pixels.
            if (logo is not null)
            {
                const int logoW = 94, logoH = 18;                       // 640 × 123 px logo, kept in proportion
                using var stream = new MemoryStream(logo);
                var widthPt = Enumerable.Range(first, columns.Count).Sum(k => ColumnPoints(ws.Column(k).Width));
                var offset = Math.Max(0, (widthPt - logoW * 0.75) / 2);
                var col = first;
                while (col < lastCol && offset >= ColumnPoints(ws.Column(col).Width)) { offset -= ColumnPoints(ws.Column(col).Width); col++; }
                var picture = ws.AddPicture(stream).MoveTo(ws.Cell(2, col), (int)Math.Round(offset / 0.75), 10).WithSize(logoW, logoH);
                picture.Placement = ClosedXML.Excel.Drawings.XLPicturePlacement.Move;
                picture.Name = "THRYD";
            }
            else
            {
                var brand = ws.Range(2, first, 2, lastCol).Merge();
                Styled(brand.FirstCell(), "THRYD", 12, navy, bold: true);
                brand.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                brand.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;
            }

            // The class name: the focal point.
            var title = ws.Range(3, first, 3, lastCol).Merge();
            Styled(title.FirstCell(), c.Name, 26, navy, bold: true);
            title.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            title.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            // The academic year and the student count, side by side under it.
            var meta = ws.Range(4, first, 4, lastCol).Merge();
            var info = meta.FirstCell().GetRichText();
            if (register.AcademicYear is { } y)
            {
                info.AddText("ACADEMIC YEAR").SetFontName(font).SetFontSize(8).SetBold().SetFontColor(label);
                info.AddText("   " + y.Trim().Replace('-', '–')).SetFontName(font).SetFontSize(11).SetBold().SetFontColor(navy);
                info.AddText("          ").SetFontName(font).SetFontSize(11);
            }
            info.AddText("STUDENTS").SetFontName(font).SetFontSize(8).SetBold().SetFontColor(label);
            info.AddText("   " + c.Students.Count.ToString(CultureInfo.InvariantCulture)).SetFontName(font).SetFontSize(11).SetBold()
                .SetFontColor(C(StudentRegisters.Palette.AccentInk));
            meta.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            meta.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

            // ---- Column headings: the PDF's navy band, upper-case ----
            for (var i = 0; i < columns.Count; i++) ws.Cell(headerRow, first + i).Value = columns[i].Header.ToUpperInvariant();
            var head = ws.Range(headerRow, first, headerRow, lastCol);
            head.Style.Font.Bold = true;
            head.Style.Font.FontSize = 9.5;
            head.Style.Font.FontColor = XLColor.White;
            head.Style.Fill.BackgroundColor = C(StudentRegisters.Palette.Band);
            head.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            head.Style.Alignment.Indent = 1;
            ws.Cell(headerRow, first).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(headerRow, first).Style.Alignment.Indent = 0;
            ws.Row(headerRow).Height = 26;

            var last = headerRow + Math.Max(1, c.Students.Count);
            if (c.Students.Count > 0)
            {
                for (var i = 0; i < c.Students.Count; i++)
                {
                    var s = c.Students[i];
                    var r = headerRow + 1 + i;
                    var highlight = StudentRegisters.Highlight(s);
                    var nameColor = StudentRegisters.NameColor(s);
                    var text = C(highlight is null ? StudentRegisters.Palette.CellInk : StudentRegisters.Site.HighlightText);
                    var soft = C(highlight is null ? StudentRegisters.Site.Muted : StudentRegisters.Site.HighlightText);
                    var row = ws.Range(r, first, r, lastCol);
                    if (highlight is not null) row.Style.Fill.BackgroundColor = C(highlight);   // the official list's row colour
                    row.Style.Font.FontColor = text;

                    var no = ws.Cell(r, first);
                    if (s.ListNumber is { } number) no.Value = number; else no.Value = StudentRegisters.Dash;
                    no.Style.Font.FontColor = highlight is null ? C(StudentRegisters.Palette.NumberInk) : text;

                    // The name in the list's weight and colour, then its mark as printed: ★ for "*" / "(*)", otherwise the mark itself.
                    var name = ws.Cell(r, Col(StudentRegisters.NameHeader)).GetRichText();
                    name.AddText(s.FullName).SetFontName(font + " Semibold").SetFontSize(10.5)
                        .SetFontColor(C(nameColor ?? (highlight is null ? StudentRegisters.Site.Name : StudentRegisters.Site.HighlightName)));
                    if (StudentRegisters.Mark(s) is { } mark)
                    {
                        if (StudentRegisters.IsStar(s)) name.AddText(" " + star).SetFontName(font).SetFontSize(10.5).SetFontColor(C(StudentRegisters.Site.Star));
                        else name.AddText(" " + mark).SetFontName(font).SetFontSize(10.5).SetBold().SetFontColor(soft);
                    }

                    ws.Cell(r, Col(StudentRegisters.ReligionHeader)).Value = StudentRegisters.Religion(s);
                    if (c.ShowSecondLanguage) ws.Cell(r, Col(StudentRegisters.LanguageHeader)).Value = StudentRegisters.Language(s);
                    ws.Cell(r, Col(StudentRegisters.ContactHeader)).Value = StudentRegisters.Contact(s);
                    var added = ws.Cell(r, Col(StudentRegisters.AddedHeader));
                    added.Value = SchoolTime.Current.ToLocal(s.CreatedAt).Date;   // a real date (sorts and filters), shown as on the list
                    added.Style.DateFormat.Format = "d mmm yyyy";
                    added.Style.Font.FontColor = soft;
                    added.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                    ws.Row(r).Height = 23;
                }
                var body = ws.Range(headerRow + 1, first, last, lastCol);
                body.Style.Font.FontSize = 10;
                body.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                body.Style.Alignment.Indent = 1;
                body.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                body.Style.Border.BottomBorderColor = rule;
                ws.Range(headerRow + 1, first, last, first).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(headerRow + 1, first, last, first).Style.Alignment.Indent = 0;

                var table = ws.Range(headerRow, first, last, lastCol).CreateTable(TableName("Students", c.Name, tableNames));
                table.Theme = XLTableTheme.None;
                table.ShowAutoFilter = true;
                table.ShowRowStripes = false;
            }
            else
            {
                Styled(ws.Cell(headerRow + 1, first + 1), StudentRegisters.EmptyText, 10.5, muted);
                ws.Cell(headerRow + 1, first + 1).Style.Font.Italic = true;
                ws.Cell(headerRow + 1, first + 1).Style.Alignment.Indent = 1;
                ws.Row(headerRow + 1).Height = 26;
                ws.Range(headerRow + 1, first, headerRow + 1, lastCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }

            ws.SheetView.FreezeRows(headerRow);
            ws.SheetView.ZoomScale = 100;
            ws.Cell(headerRow + 1, first + 1).SetActive();

            // Print: A4 portrait, one page per class, like the PDF.
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait;
            ws.PageSetup.PrintAreas.Add(1, 1, last, lastCol + 1);
            ws.PageSetup.FitToPages(1, 1);
            ws.PageSetup.CenterHorizontally = true;
            ws.PageSetup.Margins.Left = ws.PageSetup.Margins.Right = 0.45;
            ws.PageSetup.Margins.Top = 0.45;
            ws.PageSetup.Margins.Bottom = 0.6;
            ws.PageSetup.Margins.Header = 0.25;
            ws.PageSetup.Margins.Footer = 0.25;     // the footer sits below the table, never over its last row
            ws.PageSetup.Footer.Left.AddText("THRYD" + (register.SchoolName is null ? "" : "  ·  " + register.SchoolName)).SetFontSize(8).SetFontColor(muted);
            ws.PageSetup.Footer.Right.AddText(c.Name + (year is null ? "" : "  ·  " + year)).SetFontSize(8).SetFontColor(muted);
        }

        if (wb.Worksheets.Count == 0)
        {
            // A school without classes still gets a valid workbook that says so.
            var ws = wb.Worksheets.Add(StudentRegisters.Title);
            Styled(ws.Cell(2, 2), "No classes are configured yet.", 11, muted);
        }
        wb.Worksheet(1).SetTabActive();
        return Save(wb);

        static void Styled(IXLCell cell, string value, double size, XLColor color, bool bold = false)
        {
            cell.Value = value;
            cell.Style.Font.FontSize = size;
            cell.Style.Font.FontColor = color;
            cell.Style.Font.Bold = bold;
        }

        // A column's width in points for the workbook's Segoe UI 11 (measured in Excel: 5.39 pt a character plus 3.9 pt padding).
        static double ColumnPoints(double width) => 5.388 * width + 3.93;
    }
}
