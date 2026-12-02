using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.Pdf;

/// <summary>A rendered School Calendar PDF and its download name.</summary>
public sealed record SchoolCalendarPdfFile(byte[] Bytes, string FileName);

public interface ISchoolCalendarPdf
{
    /// <summary>
    /// The whole academic year's School Calendar as an A4 portrait PDF in the dark theme; null when the year does not
    /// exist (or there is no academic year at all).
    /// </summary>
    Task<SchoolCalendarPdfFile?> RenderAsync(int? yearId, CancellationToken ct = default);
}

/// <summary>
/// School Calendar → Download PDF. Reads exactly what the School Calendar page shows (<see cref="ISchoolCalendarService.PageAsync"/>):
/// every month of the year (the quarters' dates decide them), each month's Sunday–Saturday grid with its coloured dates and
/// Friday / Saturday shading, and the month's event lines with their dates, colours, notes and flags — then the entries listed
/// outside the calendar months (hidden entries stay out, as on the calendar). Printed in the website's dark theme: a branded
/// header on the first page, a compact one on the others, and "Page x of y" in every footer. A month card is never split
/// across pages unless it is taller than a whole page; an event line is never split.
/// </summary>
public sealed class SchoolCalendarPdf(ISchoolCalendarService calendar, ISettingsService settings, IWebHostEnvironment env) : ISchoolCalendarPdf
{
    private const string LogoPath = "img/logo-dark.png"; // the THRYD logo for dark backgrounds
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private static readonly string[] FontStack = ["Manrope", "Noto Sans Arabic", "Lato"];
    private static readonly string[] Dow = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    // The website's dark theme (css/app.css :root[data-theme="dark"]).
    private const string PageBg = "#0E1422";
    private const string Surface = "#161F32";
    private const string SurfaceSoft = "#1C2639";
    private const string Border = "#2A3650";
    private const string BorderSubtle = "#233048";
    private const string Text = "#EEF2F8";
    private const string Strong = "#FFFFFF";
    private const string Muted = "#A7B2C4";
    private const string Faint = "#8A95A9";
    private const string PrimaryInk = "#A9BBFF";
    private const string PrimarySoft = "#212E53";
    private const string WarningInk = "#F5B453";
    private const string WarningSoft = "#3A3127";

    // Friday / Saturday column shading of the print (css/school-calendar.css, dark: 7% tints over the card surface).
    private const string Fri = "#26273B";
    private const string Sat = "#202A3F";

    /// <summary>The printed colours as the dark theme shows them (css/school-calendar.css): background and text.</summary>
    private static readonly IReadOnlyDictionary<CalendarColor, (string Bg, string Ink)> Palette = new Dictionary<CalendarColor, (string, string)>
    {
        [CalendarColor.Yellow] = ("#E8CD2A", "#221D00"),
        [CalendarColor.DarkTeal] = ("#1D7370", "#FFFFFF"),
        [CalendarColor.Green] = ("#4E8A5B", "#FFFFFF"),
        [CalendarColor.LightGreen] = ("#B6D8AC", "#1A3318"),
        [CalendarColor.Blue] = ("#5C82C4", "#FFFFFF"),
        [CalendarColor.Orange] = ("#D19555", "#2B1804"),
        [CalendarColor.Red] = ("#B9384E", "#FFFFFF"),
        [CalendarColor.Pink] = ("#E6C1C9", "#45202A"),
        [CalendarColor.Gray] = ("#C7CCD6", "#20242E"),
    };

    private static byte[]? _logo;

    public async Task<SchoolCalendarPdfFile?> RenderAsync(int? yearId, CancellationToken ct = default)
    {
        var page = await calendar.PageAsync(yearId, ct);
        // PageAsync falls back to the current year for an unknown id: a download names its year, so that would be the wrong one.
        if (page.YearId is null || page.YearName is null || (yearId is not null && page.YearId != yearId)) return null;
        var profile = await settings.GetProfileAsync(ct);
        var bytes = Render(page, profile.SchoolName, SchoolTime.Now, Logo());
        return new SchoolCalendarPdfFile(bytes, PdfFileName.From(["School Calendar", page.YearName]));
    }

    private byte[]? Logo()
    {
        if (_logo is not null) return _logo;
        var file = env.WebRootFileProvider.GetFileInfo(LogoPath);
        if (!file.Exists) return null;
        using var stream = file.CreateReadStream();
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return _logo = ms.ToArray();
    }

    /// <summary>"2026-2027" → "2026–2027".</summary>
    public static string YearLabel(string yearName) => yearName.Replace('-', '–').Replace('/', '–');

    // ------------------------------------------------------------------ document

    public static byte[] Render(SchoolCalendarPage cal, string schoolName, DateTime exported, byte[]? logo)
    {
        PdfExportService.EnsureConfigured();
        var year = YearLabel(cal.YearName ?? "");
        var other = cal.Unplaced.Where(r => !r.Event.IsHidden).ToList();
        var lines = cal.Months.Sum(m => m.Rows.Count) + other.Count;
        var marked = cal.Months.SelectMany(m => m.Weeks).SelectMany(w => w).Count(d => d.InMonth && d.Color != CalendarColor.None);
        var span = cal.Months.Count == 0 ? null
            : $"{cal.Months[0].Month.ToString("MMM yyyy", C)} – {cal.Months[^1].Month.ToString("MMM yyyy", C)}";

        var document = Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(30);
            page.MarginTop(26);
            page.MarginBottom(20);
            page.PageColor(PageBg);
            page.DefaultTextStyle(x => x.FontFamily(FontStack).FontSize(9).FontColor(Text).LineHeight(1.25f));

            page.Header().Column(h =>
            {
                h.Item().ShowOnce().Element(c => Hero(c, schoolName, year, exported, logo, span, cal.Months.Count, lines, marked));
                h.Item().SkipOnce().Element(c => CompactHeader(c, schoolName, year));
            });

            page.Content().PaddingTop(10).Column(col =>
            {
                col.Spacing(8);
                if (cal.Months.Count == 0)
                    col.Item().Element(c => Card(c).Padding(18).AlignCenter().Text(t =>
                    {
                        t.AlignCenter();
                        t.Span("No quarter dates yet. ").Bold().FontColor(Strong);
                        t.Span("The year's months appear once its quarter dates are set.").FontColor(Muted);
                    }));
                foreach (var month in cal.Months)
                    col.Item().PreventPageBreak().Element(c => Month(c, month));
                if (other.Count > 0)
                    col.Item().PreventPageBreak().Element(c => Other(c, other));
            });

            page.Footer().Element(c => Footer(c, year));
        }));
        document.WithMetadata(new DocumentMetadata
        {
            Title = $"School Calendar — {year}",
            Author = schoolName,
            Subject = "School Calendar",
            Creator = "THRYD",
            Producer = "THRYD School Management",
            CreationDate = new DateTimeOffset(exported, SchoolTime.Current.OffsetAt()),
            ModifiedDate = new DateTimeOffset(exported, SchoolTime.Current.OffsetAt()),
        });
        return document.GeneratePdf();
    }

    private static IContainer Card(IContainer c) => c.Border(0.75f).BorderColor(Border).CornerRadius(10).Background(Surface);

    // ------------------------------------------------------------------ header and footer

    private static void Hero(IContainer container, string school, string year, DateTime exported, byte[]? logo,
        string? span, int months, int lines, int marked) =>
        container.CornerRadius(12).BackgroundLinearGradient(135, ["#1A1F45", "#1D2459", "#13294D"])
            .Border(0.75f).BorderColor("#2E3A66").PaddingHorizontal(18).PaddingTop(13).PaddingBottom(11).Column(card =>
        {
            // Main area: school, title and subtitle on the left; the logo and the academic year on the right.
            card.Item().Row(row =>
            {
                row.RelativeItem().Column(t =>
                {
                    t.Item().Text(PdfExportService.Iso(school.ToUpperInvariant())).FontSize(8).ExtraBold().LetterSpacing(0.12f).FontColor(PrimaryInk);
                    t.Item().PaddingTop(2).Text("School Calendar").FontSize(24).ExtraBold().FontColor(Strong).LineHeight(1.1f);
                    t.Item().PaddingTop(1).Text("Academic Year Events & Important Dates").FontSize(10).SemiBold().FontColor("#C9D3E6");
                });
                row.AutoItem().AlignMiddle().Column(r =>
                {
                    if (logo is not null) r.Item().AlignRight().Width(94).Height(18).Image(logo).FitArea(); // 640×123 px
                    r.Item().PaddingTop(logo is null ? 0 : 8).AlignRight().CornerRadius(8).Background("#14FFFFFF")
                        .Border(0.75f).BorderColor("#2EFFFFFF").PaddingVertical(4).PaddingHorizontal(10).Column(p =>
                        {
                            p.Item().AlignRight().Text("ACADEMIC YEAR").FontSize(6.2f).ExtraBold().LetterSpacing(0.12f).FontColor(Muted);
                            p.Item().AlignRight().Text(year).FontSize(14).ExtraBold().FontColor(Strong);
                        });
                });
            });
            // One compact information row, each fact once.
            card.Item().PaddingTop(10).Text(t =>
            {
                var first = true;
                void Fact(string? label, string value, string? unit = null)
                {
                    if (!first) t.Span("   ·   ").FontSize(8).FontColor("#5D6B8C");
                    first = false;
                    if (label is not null) t.Span(label + " ").FontSize(7.8f).FontColor(Muted);
                    t.Span(value).FontSize(8).Bold().FontColor(Strong);
                    if (unit is not null) t.Span(" " + unit).FontSize(7.8f).FontColor(Muted);
                }
                Fact("Exported:", exported.ToString("d MMM yyyy", C));
                if (span is not null) Fact("Coverage:", span);
                Fact(null, months.ToString(C), months == 1 ? "Month" : "Months");
                Fact(null, lines.ToString(C), lines == 1 ? "Event" : "Events");
                Fact(null, marked.ToString(C), marked == 1 ? "Coloured Date" : "Coloured Dates");
            });
        });

    /// <summary>The website's brand gradient as a thin rule (violet → blue → teal).</summary>
    private static void Rule(IContainer c) => c.Row(rule =>
    {
        rule.RelativeItem(3).Height(2).Background("#5B3FD9");
        rule.RelativeItem(2).Height(2).Background("#4F6EF0");
        rule.RelativeItem(1).Height(2).Background("#0E9BB5");
    });

    private static void CompactHeader(IContainer container, string school, string year) =>
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Text(t =>
                {
                    t.Span(PdfExportService.Iso(school)).FontSize(9.5f).ExtraBold().FontColor(Strong);
                    t.Span("   ·   School Calendar").FontSize(8.5f).SemiBold().FontColor(Muted);
                });
                row.AutoItem().AlignMiddle().Text(t =>
                {
                    t.Span("Academic Year ").FontSize(8).FontColor(Muted);
                    t.Span(year).FontSize(9).ExtraBold().FontColor(PrimaryInk);
                });
            });
            col.Item().PaddingTop(7).Element(Rule);
        });

    private static void Footer(IContainer container, string year) =>
        container.PaddingTop(8).BorderTop(0.6f).BorderColor(Border).PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text("School Calendar").FontSize(7.5f).Bold().FontColor(Muted);
            row.RelativeItem().AlignCenter().Text($"Academic Year {year}").FontSize(7.5f).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(t =>
            {
                t.Span("Page ").FontSize(7.5f).FontColor(Muted);
                t.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(Text);
                t.Span(" of ").FontSize(7.5f).FontColor(Muted);
                t.TotalPages().FontSize(7.5f).Bold().FontColor(Text);
            });
        });

    private static void Flag(IContainer c, string text, string bg, string ink) =>
        c.AlignMiddle().CornerRadius(7).Background(bg).PaddingHorizontal(6).PaddingVertical(1.5f)
            .Text(text).FontSize(6.5f).ExtraBold().LetterSpacing(0.05f).FontColor(ink);

    // ------------------------------------------------------------------ one month

    private static void Month(IContainer container, CalendarMonth m)
    {
        var first = m.Month;

        // A month taller than a whole page continues on the next one: its heading is repeated there, marked "continued".
        Card(container).PaddingHorizontal(12).PaddingTop(8).PaddingBottom(9).Decoration(card =>
        {
            void Head(IContainer c, bool continued) => c.Row(head =>
            {
                head.RelativeItem().Text(t =>
                {
                    t.Span(first.ToString("MMMM", C)).FontSize(13).ExtraBold().FontColor(Strong);
                    t.Span("  " + first.Year.ToString(C)).FontSize(13).Bold().FontColor(Muted);
                });
                head.AutoItem().AlignMiddle().Row(tags =>
                {
                    tags.Spacing(5);
                    if (continued) { tags.AutoItem().Element(x => Flag(x, "CONTINUED", SurfaceSoft, Muted)); return; }
                    tags.AutoItem().Element(x => Flag(x, m.Rows.Count == 0 ? "NO EVENTS" : m.Rows.Count == 1 ? "1 EVENT" : $"{m.Rows.Count} EVENTS", SurfaceSoft, Muted));
                });
            });
            card.Before().Column(col =>
            {
                col.Item().ShowOnce().Element(c => Head(c, continued: false));
                col.Item().SkipOnce().Element(c => Head(c, continued: true));
                col.Item().PaddingTop(6).LineHorizontal(0.6f).LineColor(BorderSubtle);
            });
            card.Content().PaddingTop(6).Row(row =>
            {
                row.ConstantItem(186).Element(c => Grid(c, m));
                row.ConstantItem(12);
                row.RelativeItem().Column(ev =>
                {
                    ev.Spacing(2.5f);
                    if (m.Rows.Count == 0)
                        ev.Item().PaddingTop(4).Text("No events this month.").FontSize(8.5f).Italic().FontColor(Faint);
                    foreach (var r in m.Rows) ev.Item().Element(c => EventLine(c, r));
                });
            });
        });
    }

    /// <summary>The month's Sunday–Saturday grid: Friday and Saturday shaded, coloured dates as printed.</summary>
    private static void Grid(IContainer container, CalendarMonth m) =>
        container.Table(t =>
        {
            t.ColumnsDefinition(cd => { for (var i = 0; i < 7; i++) cd.RelativeColumn(); });
            for (var i = 0; i < 7; i++)
            {
                var cell = t.Cell().Padding(1).CornerRadius(4);
                if (i == 5) cell = cell.Background(Fri);
                else if (i == 6) cell = cell.Background(Sat);
                cell.PaddingVertical(2).AlignCenter().Text(Dow[i].ToUpperInvariant()).FontSize(6.2f).ExtraBold().LetterSpacing(0.04f).FontColor(Faint);
            }
            foreach (var week in m.Weeks)
                for (var i = 0; i < 7; i++)
                {
                    var d = week[i];
                    var cell = t.Cell().Padding(1).CornerRadius(4);
                    if (!d.InMonth) { cell.Height(16); continue; }
                    var marked = d.Color != CalendarColor.None;
                    if (marked) cell = cell.Background(Palette[d.Color].Bg);
                    else if (i == 5) cell = cell.Background(Fri);
                    else if (i == 6) cell = cell.Background(Sat);
                    var text = cell.Height(16).AlignCenter().AlignMiddle().Text(d.Date.Day.ToString(C)).FontSize(8);
                    if (marked) text.ExtraBold().FontColor(Palette[d.Color].Ink);
                    else text.SemiBold().FontColor(Text);
                }
        });

    /// <summary>
    /// One event line as on the page: the date (or the date as printed) and the name, the whole line in the event's colour
    /// unless only part of the name is coloured; then its notes, its "continued" note and its flags. Never split across pages.
    /// </summary>
    private static void EventLine(IContainer container, CalendarRow row)
    {
        var e = row.Event;
        var accentAt = !e.IsPtc && e.AccentText is { Length: > 0 } a ? e.Title.IndexOf(a, StringComparison.OrdinalIgnoreCase) : -1;
        var whole = !e.IsPtc && e.Color != CalendarColor.None && accentAt < 0;
        var (bg, ink) = whole ? Palette[e.Color] : (e.IsPtc ? PrimarySoft : SurfaceSoft, Text);
        var sub = whole ? ink : Muted;
        var notes = e.Notes?.Trim();

        container.PreventPageBreak().CornerRadius(6).Background(bg).PaddingVertical(2.6f).PaddingHorizontal(8).Row(r =>
        {
            r.ConstantItem(62).Text(PdfExportService.Iso(row.DateText)).FontSize(8.5f).ExtraBold().FontColor(whole ? ink : Strong);
            r.RelativeItem().Column(body =>
            {
                body.Item().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(9).SemiBold().FontColor(ink).LineHeight(1.2f));
                    if (e.IsPtc) t.Span("PTC  ").FontSize(7.5f).ExtraBold().FontColor(PrimaryInk);
                    if (accentAt >= 0)
                    {
                        var (abg, aink) = Palette.TryGetValue(e.Color, out var p) ? p : (SurfaceSoft, Text);
                        if (accentAt > 0) t.Span(PdfExportService.Iso(e.Title[..accentAt]));
                        t.Span(PdfExportService.Iso(" " + e.Title.Substring(accentAt, e.AccentText!.Length) + " ")).ExtraBold().BackgroundColor(abg).FontColor(aink);
                        if (accentAt + e.AccentText.Length < e.Title.Length) t.Span(PdfExportService.Iso(e.Title[(accentAt + e.AccentText.Length)..]));
                    }
                    else t.Span(PdfExportService.Iso(e.Title));
                });
                if (!string.IsNullOrEmpty(notes))
                    body.Item().PaddingTop(2).Text(PdfExportService.Iso(notes)).FontSize(7.8f).FontColor(sub);
                if (row.ContinuationText is not null)
                    body.Item().PaddingTop(1).Text(row.ContinuationText).FontSize(7.5f).Italic().FontColor(sub);
                if (e.NeedsConfirmation)
                    body.Item().PaddingTop(3).AlignLeft().Element(c =>
                    {
                        if (whole) Flag(c, "TO CONFIRM", "#D9FFFFFF", "#5C3A00");
                        else Flag(c, "TO CONFIRM", WarningSoft, WarningInk);
                    });
            });
        });
    }

    // ------------------------------------------------------------------ entries outside the calendar months

    private static void Other(IContainer container, IReadOnlyList<CalendarRow> rows) =>
        Card(container).PaddingHorizontal(12).PaddingTop(8).PaddingBottom(9).Column(col =>
        {
            col.Item().Text(t =>
            {
                t.Span("Other dates").FontSize(14).ExtraBold().FontColor(Strong);
                t.Span("   listed outside the year's calendar months").FontSize(8.5f).FontColor(Muted);
            });
            col.Item().PaddingTop(6).LineHorizontal(0.6f).LineColor(BorderSubtle);
            col.Item().PaddingTop(6).Column(ev =>
            {
                ev.Spacing(2.5f);
                // Outside the month cards a date needs its month and year: "4 Aug 2027", "28 Jul – 2 Aug 2027", "Date to confirm · Aug 2027".
                foreach (var r in rows)
                    ev.Item().Element(c => EventLine(c, r with
                    {
                        DateText = r.Event.StartDate is { } s && r.Event.DateLabel is null
                            ? SchoolCalendarService.RangeText(s, r.Event.LastDate!.Value, withMonth: true) + " " + r.Event.LastDate!.Value.Year.ToString(C)
                            : $"{r.DateText} · {r.Event.ListMonth.ToString("MMM yyyy", C)}",
                    }));
            });
        });
}
