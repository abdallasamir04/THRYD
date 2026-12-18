using System.Net;
using System.Text.RegularExpressions;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.Pdf;
using SchoolManagement.Web.Services.Timetables.Revision;
using UglyToad.PdfPig;

namespace SchoolManagement.Tests;

/// <summary>
/// Revision Timetables: the 25 tables of the school's revision PDF, transcribed cell for cell (RevisionTimetables), shown
/// in the Classes page's stages, one page and one PDF per class, read-only and apart from the class timetables.
/// The expected grids below were read from the PDF's own drawing (borders, fills, text) and checked against its pages.
/// </summary>
public class RevisionTimetableCatalogTests
{
    /// <summary>
    /// Every table as printed, row by row (the day column left out): "text/lines[fill][+band]{rows x cols}", "^" = inside a
    /// merged cell, "·" = an empty cell. Fills: green #A8D08D, lime #92D050, sage #C2D69B, forest #70AD47 (all exam cells),
    /// yellow #FFD966, gold #FFCC00 (highlighted).
    /// </summary>
    private static readonly Dictionary<string, string[]> Printed = new()
    {
        ["PreK"] =
        [
            "· | English | English | Break{5x1} | Arabic | Arabic | Music | Math | CB | ·",
            "· | English | English | ^ | Art | Math | Reading | Arabic | Rel | ·",
            "· | English | English | ^ | Science | PE | Math | F | Arabic | ·",
            "· | English | English | ^ | Art | F | Arabic | Math | CB | ·",
            "· | English | English | ^ | Music | Arabic | Math | Science | PE | ·",
        ],
        ["KG1A"] =
        [
            "· | English | English | Break{5x1} | Arabic | PE | Math | CB | Music | ·",
            "· | English | English | ^ | G | Math | Science | Arabic | PE | ·",
            "· | English | English | ^ | Art | Math | Arabic | Arabic | CB | ·",
            "· | English | English | ^ | Music | Math | Science | Arabic | Arabic | ·",
            "· | English | English | ^ | Reading | Arabic | Rel | Art | Math | ·",
        ],
        ["KG1B"] =
        [
            "· | English | English | Break{5x1} | Art | Math | Reading | Arabic | Arabic | ·",
            "· | English | English | ^ | Arabic | Music | Math | G | CB | ·",
            "· | English | English | ^ | Music | Arabic | PE | Science | Math | ·",
            "· | English | English | ^ | Arabic | Arabic | Math | Art | CB | ·",
            "· | English | English | ^ | Arabic | PE | Science | Math | Rel | ·",
        ],
        ["KG2A"] =
        [
            "·{5x1} | English | English | Arabic | Break{5x1} | Music | Math | G | CB | ·",
            "^ | English | English | Arabic | ^ | Reading | Math | PE | Music | ·",
            "^ | English | English | Rel | ^ | Arabic | Arabic | Math | Science | ·",
            "^ | Arabic | English | English | ^ | Math | PE | Science | Art | ·",
            "^ | English | English | Art | ^ | Arabic | Arabic | Math | CB | ·",
        ],
        ["KG2B"] =
        [
            "·{5x1} | English | English | Music | Break{5x1} | CB | Math | Arabic | G | ·",
            "^ | English | English | Arabic | ^ | Rel | PE | Math | CB | ·",
            "^ | English | English | Arabic | ^ | Arabic | Science | Math | Art | ·",
            "^ | Arabic | Arabic | Reading | ^ | English | English | PE | Math | ·",
            "^ | English | English | Arabic | ^ | Music | Math | Science | Art | ·",
        ],
        ["G1A"] =
        [
            "·{5x1} | Math | PE/Exam[green] | Arabic | ·{4x1} | AI[yellow] | Science | English | CB[yellow] | ·",
            "^ | Arabic | F/G/Exam[green]{1x2} | ^ | ^ | English[yellow] | CB/Exam[green] | Math H | G | ·",
            "^ | ESS | English/Exam[green]{1x2} | ^ | ^ | English | Art/Exam[green] | F | Math[yellow] | ·",
            "^ | Science[yellow] | Math/Exam[green]{1x2} | ^ | ^ | Art | ICT/Exam[green] | PE | ESS[yellow] | ·",
            "^ | English | Science/Exam[green]{1x2} | ^ | · | Rel | ESS/Exam[sage][+green]{1x2} | ^ | PE | ·",
        ],
        ["G1B"] =
        [
            "·{5x1} | English | CB[yellow] | PE/Exam[green] | ·{4x1} | Science | Math | Arabic | ESS | ·",
            "^ | English | F/G/Exam[green]{1x2} | ^ | ^ | Arabic | CB/Exam[green] | Art | English[yellow] | ·",
            "^ | English | English/Exam[green]{1x2} | ^ | ^ | AI[yellow] | Art/Exam[green] | Math[yellow] | Music | ·",
            "^ | Math H | Math/Exam[green]{1x2} | ^ | ^ | ESS[yellow] | ICT/Exam[green] | Science[yellow] | Rel | ·",
            "^ | Math | Science/Exam[green]{1x2} | ^ | · | English | ESS/Exam[sage][+green]{1x2} | ^ | Art | ·",
        ],
        ["G2A"] =
        [
            "·{5x1} | Arabic | Science | PE/Exam[green] | ·{4x1} | ESS | English | CB[yellow] | Art | ·",
            "^ | ESS | Arabic | F/G/Exam[green] | ^ | AI[yellow] | CB/Exam[green] | English[yellow] | English[yellow] | ·",
            "^ | English[yellow] | English/Exam[green]{1x2} | ^ | ^ | Arabic | Art/Exam[green] | Math[yellow] | Science | ·",
            "^ | Math[yellow] | Math/Exam[green]{1x2} | ^ | ^ | Science[yellow] | ICT/Exam[green] | ESS[yellow] | Math H | ·",
            "^ | English | Science/Exam[green]{1x2} | ^ | Break | Arabic | ESS/Exam[sage][+green]{1x2} | ^ | PE | ·",
        ],
        ["G2B"] =
        [
            "·{5x1} | AI[yellow] | English | CB[yellow] | ·{4x1} | Math | PE/Exam[green] | Art | Math H | ·",
            "^ | English[yellow] | English[yellow] | F/G/Exam[green] | ^ | Art | CB/Exam[green] | Math | PE | ·",
            "^ | Math[yellow] | English/Exam[green]{1x2} | ^ | ^ | English | Art/Exam[green] | Science | Music | ·",
            "^ | English | Math/Exam[green]{1x2} | ^ | ^ | ESS[yellow] | ICT/Exam[green] | PE | Science[yellow] | ·",
            "^ | Arabic | Science/Exam[green]{1x2} | ^ | · | Science | ESS/Exam[sage][+green]{1x2} | ^ | CB | ·",
        ],
        ["G3A"] =
        [
            "·{5x1} | Science | CB[yellow] | Math | ·{4x1} | English | F/G[yellow] | Math H | PE/Exam[green] | ·",
            "^ | Arabic | English[yellow] | Science | ^ | F/G/Exam[green] | CB/Exam[green] | Music | Rel | ·",
            "^ | AI[yellow] | English/Exam[green]{1x2} | ^ | ^ | Math[yellow] | Art/Exam[green] | Arabic | ESS | ·",
            "^ | Arabic | Math/Exam[green]{1x2} | ^ | ^ | Science[yellow] | ICT/Exam[green] | ESS[gold] | English | ·",
            "^ | ESS[gold] | Science/Exam[green]{1x2} | ^ | · | F/G | ESS/Exam[sage][+green]{1x2} | ^ | Rel | ·",
        ],
        ["G3B"] =
        [
            "·{5x1} | ESS | Math | English | ·{4x1} | Art | F/G[yellow] | CB[yellow] | PE/Exam[green] | ·",
            "^ | English[yellow] | English[yellow] | Math | ^ | F/G/Exam[green] | CB/Exam[green] | Science | Math H | ·",
            "^ | Arabic | English/Exam[green]{1x2} | ^ | ^ | Music | Art/Exam[green] | English | Math[yellow] | ·",
            "^ | ESS[gold] | Math/Exam[green]{1x2} | ^ | ^ | CB | ICT/Exam[green] | Math | Science[gold] | ·",
            "^ | Science[gold] | Science/Exam[green]{1x2} | ^ | · | F/G | ESS/Exam[sage][+green]{1x2} | ^ | AI | ·",
        ],
        ["G4A"] =
        [
            "·{4x1} | Science | English | ESS | Music | ·{4x1} | Arabic | Math | AI | ·",
            "^ | Arabic | PE/Exam[forest][+green] | English | PE | ^ | Science | Math | F/G[yellow] | ·",
            "^ | F/G[yellow] | F/G/Exam[green]{1x2} | ^ | ASS | ^ | CB/Exam[green] | Math[yellow] | PE | ·",
            "^ | English | Math/Exam[green]{1x2} | ^ | Science[yellow] | ^ | Art/Exam[green] | F/G | AI[yellow] | ·",
            "·{2x1} | Science[yellow] | Science/Exam[green]{1x2} | ^ | ESS[yellow] | Break | ICT/Exam[green] | F/G | English[yellow] | ·",
            "^ | English[yellow] | English/Exam[green]{1x2} | ^ | Music | · | ESS/Exam[green]{1x2} | ^ | AI | ·",
        ],
        ["G4B"] =
        [
            "·{4x1} | English | ESS | PE[yellow] | Arabic | ·{4x1} | Math | Science | CB[yellow] | ·",
            "^ | Science | PE/Exam[green] | Arabic | English | ^ | Math | AI[yellow] | F/G[yellow] | ·",
            "^ | F/G[yellow] | F/G/Exam[green]{1x2} | ^ | PE | ^ | CB/Exam[green] | English | Science S | ·",
            "^ | Math[yellow] | Math/Exam[green]{1x2} | ^ | English | ^ | Art/Exam[green] | F/G | Science[yellow] | ·",
            "·{2x1} | ESS[yellow] | Science/Exam[green]{1x2} | ^ | English[yellow] | Break | ICT/Exam[green] | F/G | Music | ·",
            "^ | English[yellow] | English/Exam[green]{1x2} | ^ | Arabic | · | ESS/Exam[green]{1x2} | ^ | CB | ·",
        ],
        ["G5A"] =
        [
            "·{6x1} | Math | Arabic | Science | ASS | ·{4x1} | Rel | CB[gold] | English | ·",
            "^ | PE | PE/Exam[sage][+green] | English | Math | ^ | F/G[gold] | Science | AI | ·",
            "^ | Science | F/G/Exam[sage]{1x2} | ^ | English | ^ | CB/Exam[sage][+green] | ESS | Math[gold] | ·",
            "^ | Math[gold] | Math/Exam[sage]{1x2} | ^ | PE | ^ | Art/Exam[sage] | English | Science[gold] | ·",
            "^ | English[gold] | Science/Exam[sage]{1x2} | ^ | Arabic | Break | ICT/Exam[sage][+green] | Rel | ESS[gold] | ·",
            "^ | Math | English/Exam[sage]{1x2} | ^ | ASS | · | ESS/Exam[sage][+green]{1x2} | ^ | English | ·",
        ],
        ["G5B"] =
        [
            "·{6x1} | ASS | Math | PE | Science | ·{4x1} | Art | English | Rel | ·",
            "^ | CB[gold] | PE/Exam[sage] | PE | English | ^ | F/G[gold] | Arabic | Rel | ·",
            "^ | Arabic | F/G/Exam[sage]{1x2} | ^ | Math[gold] | ^ | CB/Exam[sage][+green] | AI[gold] | Science | ·",
            "^ | ESS[gold] | Math/Exam[sage]{1x2} | ^ | Math | ^ | Art/Exam[sage] | Science[gold] | English | ·",
            "^ | Science[gold] | Science/Exam[sage]{1x2} | ^ | Math | Break | ICT/Exam[sage][+green] | ESS[gold] | English[gold] | ·",
            "^ | ASS | English/Exam[sage]{1x2} | ^ | Science | · | ESS/Exam[sage][+green]{1x2} | ^ | Rel | ·",
        ],
        ["G6A"] =
        [
            "·{6x1} | Arabic | Art | Math | English | ·{4x1} | Science | PE | F/G | ·",
            "^ | F/G[gold] | PE/Exam[sage] | PE | Arabic | ^ | English | CB[gold] | Math M | ·",
            "^ | English | F/G/Exam[sage]{1x2} | ^ | Rel | ^ | CB/Exam[sage][+green] | Math[gold] | Science | ·",
            "^ | English | Math/Exam[sage]{1x2} | ^ | Science[gold] | ^ | Art/Exam[sage] | AI[gold] | ASS | ·",
            "^ | ESS[gold] | Science/Exam[sage]{1x2} | ^ | Science | Break | ICT/Exam[sage][+green] | English[gold] | Rel | ·",
            "^ | Arabic | English/Exam[sage]{1x2} | ^ | English | · | ESS/Exam[sage][+green]{1x2} | ^ | F/G | ·",
        ],
        ["G6B"] =
        [
            "·{6x1} | Math | English | ESS | Science | ·{4x1} | Arabic | PE | F/G | ·",
            "^ | F/G[gold] | PE/Exam[sage] | PE | Art | ^ | Arabic | Math | CB[gold] | ·",
            "^ | AI[gold] | F/G/Exam[sage]{1x2} | ^ | Rel | ^ | CB/Exam[sage][+green] | English | Math[gold] | ·",
            "^ | Science[gold] | Math/Exam[sage]{1x2} | ^ | English | ^ | Art/Exam[sage] | Math | ESS | ·",
            "^ | Arabic | Science/Exam[sage]{1x2} | ^ | English[gold] | Break | ICT/Exam[sage][+green] | ESS[gold] | Rel | ·",
            "^ | Math | English/Exam[sage]{1x2} | ^ | Science | · | ESS/Exam[sage][+green]{1x2} | ^ | F/G | ·",
        ],
        ["G7A"] =
        [
            "·{3x1} | Music | ESS | F/G[gold] | Arabic KH | English | ·{4x1} | Math | CB[gold] | ·",
            "^ | Math | F/G/Exam[sage]{1x2} | ^ | English | Science | ^ | PE[gold] | ASS | ·",
            "^ | Science | PE/Exam[sage] | Math | Arabic | English[gold] | ^ | CB/Exam[+green] | Math M | ·",
            "ESS[gold] | English[gold] | English/Exam[sage]{1x2} | ^ | Math[gold] | Art/Exam[sage] | ^ | Science M | Ai[gold] | ·",
            "·{2x1} | Math[gold] | Math/Exam[sage]{1x2} | ^ | ESS[gold] | ICT/Exam[sage][+green] | Break | Science[gold] | PE | ·",
            "^ | Music | Science/Exam[sage]{1x2} | ^ | Arabic KH | English | · | ESS/Exam[sage][+green]{1x2} | ^ | ·",
        ],
        ["G7B"] =
        [
            "·{3x1} | Art | Science | F/G[gold] | Math | Arabic KH | ·{4x1} | ASS | Rel | ·",
            "^ | Arabic | F/G/Exam[lime]{1x2} | ^ | Science | English | ^ | PE[gold] | CB[gold] | ·",
            "^ | Math | PE/Exam[lime][+sage] | Science | English[gold] | Arabic | ^ | CB/Exam[lime][+green] | Rel | ·",
            "ESS[gold] | English[gold] | English/Exam[lime]{1x2} | ^ | Arabic | Art/Exam[lime] | ^ | Math[gold] | AI[gold] | ·",
            "·{2x1} | Science[gold] | Math/Exam[lime]{1x2} | ^ | ESS[gold] | ICT/Exam[lime][+green] | Break | Arabic | PE | ·",
            "^ | Science[gold] | Science/Exam[lime]{1x2} | ^ | Math | Arabic KH | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G8A"] =
        [
            "·{6x1} | PE[gold] | Rel | English | Science | F/G[gold] | ·{4x1} | Math | Music | ·",
            "^ | English | F/G/Exam[lime]{1x2} | ^ | Science | CB[gold] | ^ | AI[gold] | Arabic | ·",
            "^ | ESS | PE/Exam[lime][+sage] | Arabic | Science A | English[gold] | ^ | CB/Exam[lime][+green] | PE | ·",
            "^ | Math[gold] | English/Exam[lime]{1x2} | ^ | ASS | Art/Exam[lime] | ^ | PE | Arabic KH | ·",
            "^ | Science[gold] | Math/Exam[lime]{1x2} | ^ | ASS | ICT/Exam[lime][+green] | Break | Arabic | ESS[gold] | ·",
            "^ | PE | Science/Exam[lime]{1x2} | ^ | Science | F/G | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G8B"] =
        [
            "·{6x1} | PE[gold] | English | CB[gold] | Math | F/G[gold] | ·{4x1} | Science | Arabic | ·",
            "^ | Science | F/G/Exam[lime]{1x2} | ^ | ASS | English | ^ | Art | Math M | ·",
            "^ | ASS | PE/Exam[lime][+sage] | Math | English[gold] | AI[gold] | ^ | CB/Exam[lime][+green] | PE | ·",
            "^ | ESS[gold] | English/Exam[lime]{1x2} | ^ | Arabic | Art/Exam[lime] | ^ | PE | Math[gold] | ·",
            "^ | Music | Math/Exam[lime]{1x2} | ^ | Arabic | ICT/Exam[lime][+green] | Break | Rel | Science[gold] | ·",
            "^ | PE | Science/Exam[lime]{1x2} | ^ | ESS[gold] | F/G | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G9A"] =
        [
            "·{6x1} | F/G[gold] | ASS | Arabic | English | Science | ·{4x1} | CB[gold] | ESS | ·",
            "^ | English | F/G/Exam[lime]{1x2} | ^ | Math | PE[gold][+sage] | ^ | Arabic KH | AI | ·",
            "^ | English[gold] | PE/Exam[lime][+sage] | AI[gold] | Science | Art[gold] | ^ | CB/Exam[lime][+green] | Rel | ·",
            "^ | Arabic | English/Exam[lime]{1x2} | ^ | ESS[gold] | Art/Exam[lime] | ^ | Rel | Math[gold] | ·",
            "^ | English | Math/Exam[lime]{1x2} | ^ | Science[gold] | ICT/Exam[lime][+green] | Break | PE | Arabic | ·",
            "^ | Math | Science/Exam[lime]{1x2} | ^ | English | Science | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G9B"] =
        [
            "·{6x1} | F/G[gold] | Science | Music | Rel | Math | ·{4x1} | Arabic KH | English | ·",
            "^ | ESS | F/G/Exam[lime]{1x2} | ^ | CB[gold] | PE[gold][+sage] | ^ | Science | Art[gold] | ·",
            "^ | Math | PE/Exam[lime][+sage] | English[gold] | Arabic | Science[gold] | ^ | CB/Exam[lime][+green] | AI[gold] | ·",
            "^ | English | English/Exam[lime]{1x2} | ^ | Science A | Art/Exam[lime] | ^ | Math[gold] | ESS[gold] | ·",
            "^ | Math M | Math/Exam[lime]{1x2} | ^ | Arabic | ICT/Exam[lime][+green] | Break | PE | ASS | ·",
            "^ | Science[gold] | Science/Exam[lime]{1x2} | ^ | Rel | Math | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G10A"] =
        [
            "·{6x1} | English | English | Science | Science | Math | ·{5x1} | Arabic | PE[gold] | ·",
            "^ | Science | PE/Exam[lime][+sage] | Arabic | F/G[gold] | AI[gold] | ^ | PE | Rel | ·",
            "^ | Math[gold] | F/G/Exam[lime]{1x2} | ^ | English | English[gold] | ^ | Arabic KH | Science | ·",
            "^ | Science | Math/Exam[lime]{1x2} | ^ | English[gold] | ICT/Exam[lime][+green] | ^ | ESS[gold] | PE | ·",
            "^ | Math | English/Exam[lime]{1x2} | ^ | Science[gold] | Art/Exam[lime] | ^ | AI | PE | ·",
            "^ | Science[gold] | Science/Exam[lime]{1x2} | ^ | Arabic | Math | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
        ["G10B"] =
        [
            "·{6x1} | Science | Science | Math | English | English | ·{4x1} | PE[gold] | Arabic | ·",
            "^ | AI[gold] | PE/Exam[lime][+sage] | Rel | F/G[gold] | Science | ^ | English | PE | ·",
            "^ | English | F/G/Exam[lime]{1x2} | ^ | ASS | Math[gold] | ^ | Science | ESS[gold] | ·",
            "^ | PE | Math/Exam[lime]{1x2} | ^ | Math | ICT/Exam[lime][+green] | ^ | Science | English[gold] | ·",
            "^ | ASS | English/Exam[lime]{1x2} | ^ | PE | Art/Exam[lime] | Break | Science[gold] | Art | ·",
            "^ | Science[gold] | Science/Exam[lime]{1x2} | ^ | English | English | · | ESS/Exam[lime][+green]{1x2} | ^ | ·",
        ],
    };

    private static readonly Dictionary<string, string> FillKeys = new()
    {
        ["#A8D08D"] = "green", ["#92D050"] = "lime", ["#C2D69B"] = "sage", ["#70AD47"] = "forest", ["#FFD966"] = "yellow", ["#FFCC00"] = "gold",
    };

    private static string[] Grid(RevisionTimetable t)
    {
        var g = Enumerable.Range(0, t.Rows.Count).Select(_ => Enumerable.Repeat("?", t.Columns.Count).ToArray()).ToArray();
        foreach (var c in t.Cells)
        {
            var s = c.Lines.Count == 0 ? "·" : string.Join("/", c.Lines);
            if (c.Fill is not null) s += $"[{FillKeys[c.Fill]}]";
            if (c.Strip is not null) s += $"[+{FillKeys[c.Strip]}]";
            if (c.Rows * c.Cols > 1) s += $"{{{c.Rows}x{c.Cols}}}";
            Assert.Equal("?", g[c.Row][c.Col]);
            g[c.Row][c.Col] = s;
            for (var r = 0; r < c.Rows; r++)
                for (var k = 0; k < c.Cols; k++)
                    if (r > 0 || k > 0)
                    {
                        Assert.Equal("?", g[c.Row + r][c.Col + k]);   // every place covered once: no overlapping cells
                        g[c.Row + r][c.Col + k] = "^";
                    }
        }
        return g.Select(row => string.Join(" | ", row)).ToArray();
    }

    [Fact]
    public void The_25_tables_of_the_revision_PDF_are_the_schools_25_classes_in_PDF_order()
    {
        var all = RevisionTimetables.All;
        Assert.Equal(new[] { "PreK", "KG1A", "KG1B", "KG2A", "KG2B", "G1A", "G1B", "G2A", "G2B", "G3A", "G3B", "G4A", "G4B", "G5A", "G5B",
            "G6A", "G6B", "G7A", "G7B", "G8A", "G8B", "G9A", "G9B", "G10A", "G10B" }, all.Select(t => t.ClassName));
        Assert.Equal(new[] { 1, 2, 2, 3, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23 }, all.Select(t => t.Page));
        Assert.Equal(25, all.Select(t => t.Slug).Distinct().Count());
        Assert.Same(all[5], RevisionTimetables.Find("g1a"));
        Assert.Same(all[5], RevisionTimetables.Find("G1A"));
        Assert.Null(RevisionTimetables.Find("g11a"));
        Assert.Null(RevisionTimetables.Find(null));
        // Every class is in one of the Classes page's stages.
        Assert.All(all, t => Assert.NotNull(ClassStages.Locate(t.ClassName)));
    }

    [Fact]
    public void Every_cell_subject_fill_and_merge_is_as_printed()
    {
        Assert.Equal(Printed.Keys, RevisionTimetables.All.Select(t => t.ClassName));
        foreach (var t in RevisionTimetables.All)
        {
            Assert.Equal(t.Widths.Count, t.Columns.Count + 1);
            Assert.Equal(Printed[t.ClassName], Grid(t));
        }
    }

    [Fact]
    public void Columns_are_Breakfast_eight_periods_and_the_Break_of_each_stage_with_the_printed_times()
    {
        static string Times(RevisionTimetable t) => string.Join(" ", t.Columns.Select(c =>
            (c.Kind switch { RevisionColumnKind.Breakfast => "BF", RevisionColumnKind.Break => "BR", _ => $"P{c.Number}" }) + $"={c.Start:HH:mm}-{c.End:HH:mm}"));
        const string Early = "BF=07:30-07:50 P1=08:00-09:00 P2=09:00-09:45";
        const string Late = "P6=12:30-13:15 P7=13:15-14:00 P8=14:00-14:45";
        var expected = new Dictionary<string, string>
        {
            // Pre-K and KG1: Break after period 2.
            ["PreK KG1A KG1B"] = $"{Early} BR=09:45-10:15 P3=10:15-11:00 P4=11:00-11:45 P5=11:45-12:30 {Late}",
            // KG2 and Grades 1–3: after period 3.
            ["KG2A KG2B G1A G1B G2A G2B G3A G3B"] = $"{Early} P3=09:45-10:30 BR=10:30-11:00 P4=11:00-11:45 P5=11:45-12:30 {Late}",
            // Grades 4–6: after period 4.
            ["G4A G4B G5A G5B G6A G6B"] = $"{Early} P3=09:45-10:30 P4=10:30-11:15 BR=11:15-11:45 P5=11:45-12:30 {Late}",
            // Grades 7–10: after period 5.
            ["G7A G7B G8A G8B G9A G9B G10A G10B"] = $"{Early} P3=09:45-10:30 P4=10:30-11:15 P5=11:15-12:00 BR=12:00-12:30 {Late}",
        };
        foreach (var (classes, times) in expected)
            foreach (var name in classes.Split(' '))
                Assert.Equal(times, Times(RevisionTimetables.Find(name)!));
        Assert.Equal("8:00 AM – 9:00 AM", RevisionTimetables.Find("g1a")!.Columns[1].Times);   // shown 12-hour
    }

    [Fact]
    public void Days_and_dates_are_the_printed_ones_and_no_date_is_invented()
    {
        static string Days(RevisionTimetable t) => string.Join(" ", t.Rows.Select(r => r.DayShort[..2] + (r.Date is { } d ? d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture) : "")));
        foreach (var t in RevisionTimetables.All)
        {
            var grade = t.ClassName.StartsWith('G') ? int.Parse(t.ClassName[1..^1], System.Globalization.CultureInfo.InvariantCulture) : 0;
            var expected = grade switch
            {
                0 => "Su Mo Tu We Th",                                                                 // KG: the ordinary week, no dates
                <= 3 => "Mo14/12/2026 Tu15/12/2026 We16/12/2026 Th17/12/2026 Su20/12/2026",
                <= 7 => "Mo14/12/2026 Tu15/12/2026 We16/12/2026 Th17/12/2026 Su20/12/2026 Mo21/12/2026",
                _ => "Mo Tu We Th Su Mo",                                                              // Grades 8–10 print no dates
            };
            Assert.Equal(expected, Days(t));
            Assert.All(t.Rows.Where(r => r.Date is not null), r => Assert.Equal(r.Day, r.Date!.Value.DayOfWeek));
        }
        Assert.Equal("14 – 20 Dec 2026", RevisionTimetables.Find("g1a")!.DateRange);
        Assert.Equal("14 – 21 Dec 2026", RevisionTimetables.Find("g7b")!.DateRange);
        Assert.Null(RevisionTimetables.Find("g8a")!.DateRange);
        Assert.Null(RevisionTimetables.Find("prek")!.DateRange);
    }

    [Fact]
    public void Colours_are_only_the_PDFs_and_every_green_cell_is_an_exam()
    {
        var cells = RevisionTimetables.All.SelectMany(t => t.Cells).ToList();
        Assert.All(cells.Where(c => c.Fill is not null), c => Assert.True(RevisionPalette.Known(c.Fill!), c.Fill));
        Assert.All(cells.Where(c => c.Strip is not null), c => Assert.True(RevisionPalette.Known(c.Strip!), c.Strip));
        Assert.All(cells.Where(c => RevisionPalette.Of(c.Fill)?.Meaning == "Exam"), c => Assert.True(c.IsExam));
        Assert.All(cells.Where(c => RevisionPalette.Of(c.Fill)?.Meaning == "Highlighted"), c => Assert.False(c.IsExam));
        // Exams: none in KG (the weekly grids); 9 for each class of Grades 1–9 and 8 for Grade 10, as printed.
        Assert.All(RevisionTimetables.All.Take(5), t => Assert.Equal(0, t.Exams));
        Assert.All(RevisionTimetables.All.Skip(5), t => Assert.Equal(t.ClassName.StartsWith("G10", StringComparison.Ordinal) ? 8 : 9, t.Exams));
        Assert.Equal(178, RevisionTimetables.All.Sum(t => t.Exams));
        Assert.Equal(cells.Count(c => c.IsExam), RevisionTimetables.All.Sum(t => t.Exams));
        // The only cells drawn with open edges: G7's Breakfast column around its yellow ESS (right-aligned, as printed).
        Assert.Equal(new[] { "G7A", "G7B" }, RevisionTimetables.All.Where(t => t.Cells.Any(c => c.Open is not null)).Select(t => t.ClassName));
        var ess = RevisionTimetables.Find("g7a")!.At(3, 0)!;
        Assert.Equal(("ESS", "#FFCC00", "both", true, true), (ess.Subject!, ess.Fill!, ess.Open!, ess.AlignEnd, ess.Regular));
    }

    [Fact]
    public void Everything_shown_is_English_and_subjects_keep_their_printed_codes()
    {
        var arabic = new Regex(@"[\u0600-\u06FF\u0750-\u077F\uFB50-\uFDFF\uFE70-\uFEFF]");
        foreach (var t in RevisionTimetables.All)
            foreach (var line in t.Cells.SelectMany(c => c.Lines))
                Assert.DoesNotMatch(arabic, line);
        var codes = RevisionTimetables.All.SelectMany(t => t.Subjects).Distinct().Order(StringComparer.Ordinal).ToList();
        Assert.Equal(new[] { "AI", "ASS", "Ai", "Arabic", "Arabic KH", "Art", "CB", "ESS", "English", "F", "F/G", "G", "ICT", "Math", "Math H", "Math M",
            "Music", "PE", "Reading", "Rel", "Science", "Science A", "Science M", "Science S" }, codes);
        Assert.Equal("Character Building", RevisionTimetables.SubjectName("CB"));
        Assert.Equal("Religion", RevisionTimetables.SubjectName("Rel"));
        Assert.Equal("ICT", RevisionTimetables.SubjectName("ICT"));          // no full name invented
        Assert.Equal("ESS", RevisionTimetables.SubjectName("ESS"));
        // Shown as the class timetables name them: abbreviations spelled out, a letter the PDF does not explain kept as printed.
        Assert.Equal("Character Building", RevisionTimetables.SubjectTitle("CB"));
        Assert.Equal("Second Language", RevisionTimetables.SubjectTitle("F/G"));
        Assert.Equal("AI", RevisionTimetables.SubjectTitle("Ai"));
        Assert.Equal("Math H", RevisionTimetables.SubjectTitle("Math H"));
        Assert.Equal("Arabic KH", RevisionTimetables.SubjectTitle("Arabic KH"));
        Assert.Equal("ESS", RevisionTimetables.SubjectTitle("ESS"));
        // Colours: the class timetables' subject colours, by department (never the PDF's fills).
        Assert.Equal(SubjectColors.For("Math"), RevisionTimetables.Tone("Math H"));
        Assert.Equal(SubjectColors.For("WSD"), RevisionTimetables.Tone("CB"));
        Assert.Equal(SubjectColors.For("Second Language"), RevisionTimetables.Tone("F/G"));
        Assert.Equal(SubjectColors.For("ESS"), RevisionTimetables.Tone("ESS"));
    }
}

/// <summary>Revision Timetables in the app: the list, a page per class, its PDF and the all-in-one PDF.</summary>
[Collection("db")]
public class RevisionTimetablePagesTests(DbFixture fx)
{
    private static readonly Regex ArabicText = new(@"[\u0600-\u06FF\u0750-\u077F\uFB50-\uFDFF\uFE70-\uFEFF]");

    [Fact]
    public async Task The_list_shows_every_revision_timetable_once_in_the_stages_of_the_Classes_page()
    {
        var client = fx.Factory.CreateClient();
        var html = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/revision"));
        Assert.Contains("<li><a href=\"/timetables\">Timetables</a></li><li><span aria-current=\"page\">Revision Timetables</span></li>", html);
        Assert.Contains("<h1 class=\"page-title\">Revision Timetables</h1>", html);
        Assert.Contains("href=\"/timetables\" aria-current=\"page\"", html[..html.IndexOf("</aside>", StringComparison.Ordinal)]);
        Assert.Contains("<dt>Revision timetables</dt><dd class=\"num\">25</dd>", html);
        Assert.Contains("<dt>Revision days</dt><dd>14 Dec – 21 Dec 2026</dd>", html);
        Assert.Contains("href=\"/timetables/revision/pdf\"", html);

        var stages = Regex.Matches(html, "<section class=\"ttc-stage cls-tone--\\w+\" aria-labelledby=\"rev-stage-(?<slug>[\\w-]+)\"").Select(m => m.Groups["slug"].Value).ToList();
        Assert.Equal(new[] { "kg", "elementary", "middle", "high" }, stages);
        var cards = Regex.Matches(html, "<li class=\"ttc-card rev-card\" data-class=\"(?<name>[^\"]+)\">").Select(m => m.Groups["name"].Value).ToList();
        Assert.Equal(RevisionTimetables.All.Select(t => t.ClassName).Order(), cards.Order());
        foreach (var t in RevisionTimetables.All)
        {
            Assert.Contains($"<a class=\"ttc-card__open\" href=\"/timetables/revision/{t.Slug}\"", html);
            Assert.Contains($"href=\"/timetables/revision/{t.Slug}/pdf\"", html);
        }
        // Revision cards are their own: no class timetable links, checkboxes or downloads of the class timetables.
        Assert.DoesNotContain("/timetable/classes/", html);
        Assert.DoesNotContain("data-tt-item", html);
        Assert.DoesNotMatch(ArabicText, html[html.IndexOf("<main", StringComparison.Ordinal)..]);
    }

    [Fact]
    public async Task Each_class_page_shows_every_session_with_its_day_periods_times_and_exam_marks()
    {
        var client = fx.Factory.CreateClient();
        foreach (var t in RevisionTimetables.All)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync(t.PageUrl));
            Assert.Contains("<li><a href=\"/timetables/revision\">Revision Timetables</a></li>", html);
            Assert.Contains($"<li><span aria-current=\"page\">{t.ClassName}</span></li>", html);
            Assert.Contains($"<h1 class=\"page-title\">{t.ClassName}</h1>", html);
            Assert.Contains($"href=\"{t.PdfUrl}\"", html);
            Assert.Contains("data-print", html);
            Assert.Contains("<ul class=\"tt-subjects\" aria-label=\"Subject colours\">", html);
            // Its own design; none of the PDF's fills and no copy of another grid.
            foreach (var old in new[] { "rev-sheet", "rev-cell", "rev-fill", "rev-strip", "#FFCC00", "#A8D08D", "tt--days-rows" }) Assert.DoesNotContain(old, html);
            var grid = html[html.IndexOf("<div class=\"rv-grid\"", StringComparison.Ordinal)..html.IndexOf("<div class=\"rv-agenda\"", StringComparison.Ordinal)];
            var agenda = html[html.IndexOf("<div class=\"rv-agenda\"", StringComparison.Ordinal)..];

            // Columns: Breakfast, periods, Break with their numbers, times and lengths; rows: the PDF's days with their dates.
            Assert.Equal(t.Columns.Count + 1, Regex.Matches(grid, "role=\"columnheader\"").Count);   // + the corner
            foreach (var col in t.Columns)
            {
                Assert.Contains(col.IsBreak ? $"<span class=\"rv-head__label\">{col.Name}</span>" : $"<span class=\"rv-head__num\">{col.Number}</span>", grid);
                Assert.Contains(TimeText.Of(col.Start).Replace(" ", "\u00A0"), grid);
                Assert.Contains($"– {TimeText.Of(col.End).Replace(" ", "\u00A0")}", grid);
                Assert.Contains($"<span class=\"rv-head__mins\">{col.Minutes} min</span>", grid);
            }
            Assert.Equal(t.Rows.Count, Regex.Matches(grid, "role=\"rowheader\"").Count);
            for (var r = 0; r < t.Rows.Count; r++)
            {
                Assert.Contains($"role=\"rowheader\" aria-label=\"{t.DayLabel(r)}\"", grid);
                if (t.Rows[r].Date is { } date) Assert.Contains($"<span class=\"rv-date__num\">{date.Day}</span>", grid);
            }
            Assert.Equal(Enumerable.Range(0, t.Rows.Count).Count(r => t.ExamsOn(r) > 0), Regex.Matches(grid, "class=\"rv-day__exams\"").Count);
            Assert.Equal(t.Rows.Any(r => r.Date is not null), !html.Contains("<strong>Not recorded</strong>"));

            // Every session once, in its subject's colour, over the periods the PDF merges it across, marked as printed.
            var sessions = t.Cells.Where(c => c.Subject is not null).ToList();
            Assert.Equal(sessions.Count, Regex.Matches(grid, "<div class=\"rv-session ").Count);
            foreach (var c in sessions)
            {
                var title = RevisionTimetables.SubjectTitle(c.Subject!);
                var label = $"{t.RowsLabel(c)}, {t.ColumnsLabel(c)} ({t.TimesLabel(c)}): {title}{(title == c.Subject ? "" : $" ({c.Subject})")}"
                    + (c.IsExam ? ", exam" : "") + (c.IsHighlighted ? ", highlighted" : "") + (c.Cols > 1 ? $", {c.Cols} periods, {t.Minutes(c)} minutes" : "");
                var span = c.Cols > 1 ? Regex.Escape($" style=\"grid-column:span {c.Cols}\"") : "";
                var classes = $"rv-session tt-subj--{RevisionTimetables.Tone(c.Subject!)} {(c.IsExam ? "is-exam" : "")} {(c.IsHighlighted ? "is-highlighted" : "")} {(c.Cols > 1 ? "is-long" : "")}";
                Assert.Matches($"<div class=\"rv-cell\" role=\"cell\"{span}>\\s*<div class=\"{Regex.Escape(classes)}\"\\s+aria-label=\"{Regex.Escape(label)}\"", grid);
                Assert.Contains($"aria-label=\"{label}\"", agenda);
            }
            Assert.Equal(t.Exams, Regex.Matches(grid, "class=\"rv-badge rv-badge--exam\"").Count);
            Assert.Equal(sessions.Count(c => c.IsHighlighted), Regex.Matches(grid, "class=\"rv-badge rv-badge--flag\"").Count);
            Assert.Equal(sessions.Count(c => c.Cols > 1), Regex.Matches(grid, "class=\"rv-session__segments\"").Count);
            var free = t.Rows.Select((_, r) => t.Columns.Select((col, i) => !col.IsBreak && t.Covering(r, i)?.Subject is null).Count(x => x)).Sum();
            Assert.Equal(free, Regex.Matches(grid, "<div class=\"rv-free\" role=\"cell\"").Count);
            // Narrow screens: one agenda card per day with the same sessions.
            Assert.Equal(t.Rows.Count, Regex.Matches(agenda, "<section class=\"rv-agenda__day ").Count);
            Assert.Equal(sessions.Count, Regex.Matches(agenda, "<div class=\"rv-session ").Count);
            Assert.DoesNotMatch(ArabicText, html[html.IndexOf("<main", StringComparison.Ordinal)..]);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/timetables/revision/g11z")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/timetables/revision/g11z/pdf")).StatusCode);

        // Spot checks against the PDF: G1A Tuesday periods 2–3 = one F/G exam; G7A Thursday Breakfast = the yellow ESS, the
        // other Breakfasts two bars; G8A (no dates) numbers its six days; Pre-K: one Break bar down the week, no dates.
        var g1a = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/revision/g1a"));
        Assert.Contains("aria-label=\"Tuesday 15 Dec, Periods 2–3 (9:00 AM – 10:30 AM): Second Language (F/G), exam, 2 periods, 90 minutes\"", g1a);
        var g7a = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/revision/g7a"));
        Assert.Contains("aria-label=\"Thursday 17 Dec, Breakfast (7:30 AM – 7:50 AM): ESS, highlighted\"", g7a);
        Assert.Contains("style=\"grid-row:span 3\"\n                         aria-label=\"Breakfast, Monday 14 Dec – Wednesday 16 Dec, 7:30 AM – 7:50 AM\"", g7a.Replace("\r", ""));
        Assert.Contains("aria-label=\"Breakfast, Sunday 20 Dec – Monday 21 Dec, 7:30 AM – 7:50 AM\"", g7a);
        var g8a = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/revision/g8a"));
        Assert.Contains("role=\"rowheader\" aria-label=\"Day 1 · Monday\"", g8a);
        Assert.Contains("role=\"rowheader\" aria-label=\"Day 6 · Monday\"", g8a);
        var prek = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/revision/prek"));
        Assert.Contains("aria-label=\"Break, every day, 9:45 AM – 10:15 AM\"", prek);
        Assert.Matches("<span class=\"week-nav__eyebrow\">Revision days</span>\\s*<strong>Not recorded</strong>", prek);
        Assert.Contains("role=\"rowheader\" aria-label=\"Sunday\"", prek);
    }

    [Fact]
    public async Task Each_revision_timetable_downloads_as_its_own_landscape_PDF_and_all_of_them_as_one()
    {
        var client = fx.Factory.CreateClient();
        foreach (var t in RevisionTimetables.All.Where(t => t.ClassName is "PreK" or "G1A" or "G7A" or "G8A" or "G10B"))
        {
            var response = await client.GetAsync(t.PdfUrl);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal($"Revision_Timetable_{t.ClassName}.pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
            using var pdf = PdfDocument.Open(await response.Content.ReadAsByteArrayAsync());
            var page = Assert.Single(pdf.GetPages());
            Assert.True(page.Width > page.Height);
            var text = Regex.Replace(page.Text, @"\s+", "");
            Assert.Contains("RevisionTimetable", text);
            Assert.Contains($"Class:{t.ClassName}", text);
            foreach (var subject in t.Subjects) Assert.Contains(RevisionTimetables.SubjectTitle(subject).Replace(" ", ""), text);
            Assert.Contains("Lesson", text);
            if (t.NumbersDays) Assert.Contains("Day6", text);
            Assert.Equal(t.Exams > 0, text.Contains("Exam"));
            Assert.Equal(t.Cells.Any(c => c.IsHighlighted), text.Contains("Highlightedintheschool"));
            if (t.Cells.FirstOrDefault(c => c.Subject is not null && c.Cols > 1) is { } longOne)
                Assert.Contains($"{t.ColumnsLabel(longOne)}·{t.Minutes(longOne)}min".Replace(" ", ""), text);
            foreach (var row in t.Rows) Assert.Contains(row.DayName, text);
            Assert.Contains("8:00AM–9:00AM", text);
            Assert.DoesNotMatch(ArabicText, page.Text);
        }
        var all = await client.GetAsync("/timetables/revision/pdf");
        Assert.Equal("Revision_Timetables.pdf", all.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        using var doc = PdfDocument.Open(await all.Content.ReadAsByteArrayAsync());
        Assert.Equal(25, doc.NumberOfPages);
        var classes = doc.GetPages().Select(p => Regex.Match(Regex.Replace(p.Text, @"\s+", ""), @"Class:(\w+?)·").Groups[1].Value).ToList();
        Assert.Equal(RevisionTimetables.All.Select(t => t.ClassName), classes);
    }

    [Fact]
    public async Task The_landing_page_and_categories_count_the_revision_timetables()
    {
        var client = fx.Factory.CreateClient();
        var home = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables"));
        Assert.Contains("<span class=\"cls-card__value num\">25</span><span class=\"cls-card__label\">Revision timetables</span>", home);
        Assert.Contains("<span class=\"cls-card__value\">14 Dec – 21 Dec 2026</span><span class=\"cls-card__label\">Revision days</span>", home);
        var categories = WebUtility.HtmlDecode(await client.GetStringAsync("/timetables/categories"));
        var card = categories[categories.IndexOf("href=\"/timetables/revision\"", StringComparison.Ordinal)..];
        Assert.Contains("<span class=\"hub-card__meta\">25 timetables</span>", card[..card.IndexOf("</a>", StringComparison.Ordinal)]);
    }
}
