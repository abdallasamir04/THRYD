using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SchoolManagement.Web.Common;
using P = SchoolManagement.Web.Services.Pdf.StudentRegisters.Palette;
using S = SchoolManagement.Web.Services.Pdf.StudentRegisters.Site;
using I = SchoolManagement.Web.Services.Pdf.StudentRegisters.Icons;

namespace SchoolManagement.Web.Services.Pdf;

/// <summary>
/// Download Students PDF: one A4 portrait page per class, light theme. A compact, centred THRYD header (the logo, the class
/// as the focal point, then the academic year and the student count), and the class's students: No., Student Name, REL and
/// — when the class has any — Second Language, in the Students list's order, with the official list's indicators exactly as
/// the website shows them (row colour, name colour, star or other mark beside the name; <see cref="StudentRegisters"/>).
///
/// One page per class: the rows share the page's table area (22–24 pt rows, names 10–10.5 pt, up to 35 students); a larger
/// class is set in two side-by-side halves (rows of 16 pt or more up to about 76 students). Only beyond that is the table
/// reduced as a whole (ScaleToFit) to stay on its page; no student is ever left out.
/// </summary>
public sealed partial class PdfExportService
{
    /// <summary>Height the student rows may use on a page (A4 portrait, less margins, the header, the headings and the footer).</summary>
    private const float RegisterRowsArea = 606f;
    private const float RegisterRowMax = 24f;
    private const float RegisterRowMinSingle = 17f;   // below this a class is set in two halves
    private const float RegisterRowMinDouble = 14f;
    private const float RegisterHalvesGap = 14f;

    // The light header: a cool white card washed with the brand's cyan and violet, frosted chips.
    private const string CardFrom = "#F7FAFE", CardMid = "#EEF4FC", CardTo = "#F3F1FD";
    private const string CardBorder = P.CardBorder;
    private const string ChipFill = "#D9FFFFFF";      // 85% white
    private const string ChipBorder = "#E1E9F4";
    private const string BrandCyan = "#14A6E0", BrandBlue = "#4F6EF0", BrandViolet = "#6A4BE0";
    private const string LabelInk = P.Label;
    private const string HeadBand = P.Band;
    private const string RowRule = P.RowRule;
    private const string CellInk = P.CellInk;
    private const string NumberInk = P.NumberInk;

    public Task<byte[]> RenderStudentRegisterAsync(StudentRegister register, CancellationToken ct = default)
    {
        _ = Setup.Value;
        var logo = Logo();
        var year = StudentRegisters.Year(register.AcademicYear);
        var now = SchoolTime.Now;

        var document = Document.Create(container =>
        {
            foreach (var c in register.Classes)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.MarginHorizontal(40);
                    page.MarginTop(30);
                    page.MarginBottom(24);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily(FontStack).FontSize(10).FontColor(S.Text).LineHeight(1.2f));
                    page.Header().Element(x => RegisterHeader(x, c, register.AcademicYear, logo));
                    page.Content().PaddingTop(14).ScaleToFit().Element(x => RegisterBody(x, c));   // reduced only past ~76 students
                    page.Footer().Element(f => RegisterFooter(f, c, register.SchoolName, year));
                });
            }
        });
        document.WithMetadata(new DocumentMetadata
        {
            Title = year is null ? StudentRegisters.Title : $"{StudentRegisters.Title} — {year}",
            Author = register.SchoolName ?? "THRYD",
            Subject = $"{register.Classes.Count} classes, {register.TotalStudents} students",
            Creator = "THRYD",
            Producer = "THRYD School Management",
            CreationDate = new DateTimeOffset(now, SchoolTime.Current.OffsetAt()),
            ModifiedDate = new DateTimeOffset(now, SchoolTime.Current.OffsetAt()),
        });
        return Task.FromResult(document.GeneratePdf());
    }

    /// <summary>
    /// The class header: on the left the class name (largest), a short brand-gradient accent, then the academic year and the
    /// student count side by side in two frosted chips; on the right the THRYD logo. A light card with a fine border and soft shadow.
    /// </summary>
    private static void RegisterHeader(IContainer container, RegisterClass c, string? academicYear, byte[]? logo) =>
        container
            .Shadow(new BoxShadowStyle { Color = "#1217233B", Blur = 12, OffsetY = 3, Spread = 0 })
            .CornerRadius(12).Border(0.75f).BorderColor(CardBorder)
            .BackgroundLinearGradient(120, [CardFrom, CardMid, CardTo])
            .Layers(layers =>
            {
                // Soft, symmetric washes of the brand colours: cyan from the right, violet from the left.
                layers.Layer().BackgroundLinearGradient(0, ["#00FFFFFF", "#00FFFFFF", "#2214A6E0"]);
                layers.Layer().BackgroundLinearGradient(0, ["#186A4BE0", "#006A4BE0", "#006A4BE0"]);
                layers.PrimaryLayer().PaddingVertical(14).PaddingHorizontal(22).Row(row =>
                {
                    // Left: the class name (largest), its accent, then the academic year and the student count.
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(t => t.Span(Iso(c.Name)).FontSize(32).ExtraBold().FontColor(P.Navy).LineHeight(1.05f));
                        col.Item().PaddingTop(5).Width(36).Height(2.5f).CornerRadius(1.25f).BackgroundLinearGradient(0, [BrandCyan, BrandBlue, BrandViolet]);
                        col.Item().PaddingTop(10).Row(chips =>
                        {
                            chips.Spacing(8);
                            if (academicYear is not null)
                                chips.AutoItem().Element(x => Chip(x, "ACADEMIC YEAR", t =>
                                    t.Span(academicYear.Trim().Replace('-', '–')).FontSize(10.5f).ExtraBold().FontColor(P.Navy)));
                            chips.AutoItem().Element(x => Chip(x, "STUDENTS", t =>
                                t.Span(c.Students.Count.ToString(CultureInfo.InvariantCulture)).FontSize(10.5f).ExtraBold().FontColor(P.AccentInk)));
                        });
                    });
                    // Right: the THRYD logo, sized to balance the class name, centred vertically.
                    row.AutoItem().AlignMiddle().Element(x =>
                    {
                        if (logo is not null) x.Width(146).Height(28).Image(logo).FitArea();
                        else x.Text(t => t.Span("THRYD").FontSize(20).ExtraBold().FontColor(P.Navy));
                    });
                });
            });

    /// <summary>A frosted pill: a small caps label and its value on one line.</summary>
    private static void Chip(IContainer container, string label, Action<TextDescriptor> value) =>
        container.CornerRadius(9).Background(ChipFill).Border(0.75f).BorderColor(ChipBorder)
            .PaddingVertical(4).PaddingHorizontal(11).Row(row =>
            {
                row.AutoItem().AlignMiddle().Text(t => t.Span(label).FontSize(6.4f).ExtraBold().LetterSpacing(0.12f).FontColor(LabelInk));
                row.AutoItem().PaddingLeft(7).AlignMiddle().Text(value);
            });

    /// <summary>
    /// The class's rows on its one page: a single table while rows of 17 pt or more fit (35 students), otherwise two halves
    /// side by side (the second continuing the first), each with its own heading band.
    /// </summary>
    private static void RegisterBody(IContainer container, RegisterClass c)
    {
        var n = c.Students.Count;
        if (n == 0)
        {
            container.Column(col =>
            {
                col.Item().Element(x => RegisterTable(x, c, [], RegisterRowMax, 10.5f, wide: true));
                col.Item().PaddingTop(18).AlignCenter().Text(t => t.Span(StudentRegisters.EmptyText).FontSize(10.5f).Italic().FontColor(S.Muted));
            });
            return;
        }
        var single = RegisterRowsArea / n;
        if (single >= RegisterRowMinSingle)
        {
            var row = Math.Min(RegisterRowMax, single);
            container.Element(x => RegisterTable(x, c, c.Students, row, row >= 20 ? 10.5f : 10f, wide: true));
            return;
        }
        var half = (n + 1) / 2;
        var rowHalf = Math.Clamp(RegisterRowsArea / half, RegisterRowMinDouble, RegisterRowMax);
        var nameSize = rowHalf >= 16 ? 9.5f : 9f;
        container.Row(r =>
        {
            r.Spacing(RegisterHalvesGap);
            r.RelativeItem().Element(x => RegisterTable(x, c, c.Students.Take(half).ToList(), rowHalf, nameSize, wide: false));
            r.RelativeItem().Element(x => RegisterTable(x, c, c.Students.Skip(half).ToList(), rowHalf, nameSize, wide: false));
        });
    }

    /// <summary>
    /// No., Student Name, REL and — when the class has any — Second Language: a navy heading band with rounded top corners,
    /// one row per student separated by hairlines, the official list's row colour behind a highlighted row, its name colour on
    /// the name and the star (the website's icon and amber) or other mark right after the name.
    /// </summary>
    private static void RegisterTable(IContainer container, RegisterClass c, IReadOnlyList<StudentRow> students, float rowHeight, float nameSize, bool wide)
    {
        var lang = c.ShowSecondLanguage;
        var cellSize = nameSize - 1;
        var padH = wide ? 12f : 7f;
        container.CornerRadiusTopLeft(8).CornerRadiusTopRight(8).Table(t =>
        {
            t.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(wide ? 46 : 30);              // No.
                cols.RelativeColumn();                            // Student Name
                cols.ConstantColumn(wide ? 58 : 36);              // REL
                if (lang) cols.ConstantColumn(wide ? 120 : 64);   // Second Language
            });
            t.Header(h =>
            {
                Head(h.Cell(), StudentRegisters.NumberHeader, center: true);
                Head(h.Cell(), StudentRegisters.NameHeader);
                Head(h.Cell(), StudentRegisters.ReligionHeader);
                if (lang) Head(h.Cell(), wide ? StudentRegisters.LanguageHeader : "Language");
            });

            foreach (var s in students)
            {
                var highlight = StudentRegisters.Highlight(s);
                var nameColor = StudentRegisters.NameColor(s);
                var fill = highlight ?? "#FFFFFF";
                var ink = highlight is null ? CellInk : S.HighlightText;

                Cell(t.Cell(), fill).AlignCenter().Text(x => x.Span(StudentRegisters.Number(s)).FontSize(cellSize).FontColor(highlight is null ? NumberInk : S.HighlightText));
                Cell(t.Cell(), fill).Text(x =>
                {
                    x.Span(Iso(s.FullName)).FontSize(nameSize).SemiBold().FontColor(nameColor ?? (highlight is null ? S.Name : S.HighlightName));
                    if (StudentRegisters.Mark(s) is { } mark)
                    {
                        x.Span(" ").FontSize(nameSize);
                        if (StudentRegisters.IsStar(s))
                            x.Element(e => e.Width(nameSize).Height(nameSize).Svg(I.Svg(I.Star, S.Star, filled: true)), TextInjectedElementAlignment.Middle);
                        else
                            x.Span(mark).FontSize(nameSize).ExtraBold().FontColor(highlight is null ? S.Muted : S.HighlightText);
                    }
                });
                Cell(t.Cell(), fill).Text(x => x.Span(StudentRegisters.Religion(s)).FontSize(cellSize).FontColor(ink));
                if (lang)
                {
                    var language = StudentRegisters.Language(s);
                    Cell(t.Cell(), fill).Text(x => x.Span(language).FontSize(cellSize)
                        .FontColor(language == StudentRegisters.Dash && highlight is null ? S.Faint : ink));
                }
            }
        });

        void Head(IContainer cell, string label, bool center = false)
        {
            var band = cell.Background(HeadBand).MinHeight(26).PaddingHorizontal(padH).AlignMiddle();
            (center ? band.AlignCenter() : band.AlignLeft())
                .Text(x => x.Span(label.ToUpperInvariant()).FontSize(7.8f).Bold().FontColor(P.HeadText).LetterSpacing(0.08f));
        }

        // The hairline sits inside the cell, so the next row's background never paints over half of it.
        IContainer Cell(IContainer cell, string fill) =>
            cell.ShowEntire().Background(fill).BorderBottom(0.75f).BorderColor(RowRule).BorderAlignmentInside()
                .MinHeight(rowHeight).PaddingHorizontal(padH).PaddingVertical(2).AlignMiddle();
    }

    /// <summary>A minimal footer: the brand (and school) on the left, the class and the academic year on the right.</summary>
    private static void RegisterFooter(IContainer container, RegisterClass c, string? school, string? year) =>
        container.PaddingTop(8).BorderTop(0.5f).BorderColor(P.Rule).PaddingTop(5).Row(row =>
        {
            row.RelativeItem().Text(t =>
            {
                t.Span("THRYD").FontSize(7.5f).ExtraBold().FontColor(P.Navy);
                if (school is not null) t.Span("  ·  " + Iso(school)).FontSize(7.5f).FontColor(P.Muted);
            });
            row.AutoItem().Text(t =>
            {
                t.Span(Iso(c.Name)).FontSize(7.5f).SemiBold().FontColor(P.Navy);
                if (year is not null) t.Span("  ·  " + year).FontSize(7.5f).FontColor(P.Muted);
            });
        });
}
