namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// How the three source workbooks are laid out, found by inspecting every cell (including hidden rows, merged ranges and
/// unlabelled columns) on 8 Dec 2026. Shown in Staff Records → Review as an informational audit; nothing here changes data.
/// </summary>
public static class StaffWorkbookFindings
{
    public sealed record Finding(string Where, string What, string Handling);

    public static readonly IReadOnlyList<Finding> All =
    [
        new("Staff list · current employees", "Row 1 is hidden; rows 2–9 are merged title blocks; the table header is row 10 and an autofilter covers A10:F126.",
            "Title rows are not data. Every row from 11 on was read cell by cell."),
        new("Staff list · current employees", "Column A (\"M\") is a formula (=ROW()-10): a running number, not an employee number.",
            "Shown as the list's No.; never used to identify a person."),
        new("Staff list · current employees", "Columns D, E and F were saved without headers in the 7 Dec copy; the 8 Dec copy heads them المؤهل (qualification), phone and start date.",
            "The stored cells were relabelled from the newer headers; their values were not changed."),
        new("Staff list · current employees", "The header row is repeated at row 63, and cell O115 holds a stray \"M\" far outside the table.",
            "The repeated header is skipped; O115 is kept under Unclassified source information."),
        new("Staff list · current employees", "Rows 127–137 list 11 entries named \"Nany\"; rows 138–177 are numbered but empty.",
            "The Nany rows are kept as unmatched rows (no staff records created); empty rows hold no data."),
        new("Staff list · current employees", "Start dates in column F are typed as day|month|year (for example 9|11|2026).",
            "Read day first; any value that could be read two ways is offered for confirmation, never applied."),
        new("Staff list · other sheets", "Sheet2 is an empty January 2026 attendance template; Sheet3 is an older teacher list.",
            "Sheet2 holds no data; Sheet3 values are kept as source evidence only."),
        new("Hiring report · new employees", "The header cell A10 contains the text \"M+A10:J11\" (a broken formula), and the Contract header sits in I11, on a second header row.",
            "Columns were identified from both header rows; Contract is read from column I."),
        new("Hiring report · new employees", "The header rows are repeated at rows 18–19 and 42; rows 65–106 hold stray numbers in column A only.",
            "Repeated headers and number-only rows are not data."),
        new("Hiring report · new employees", "Some dates were typed day/month but stored by Excel as month/day (the Staff List confirms the intended day, e.g. 10|8|2026 vs Excel 8 Oct 2026).",
            "Both readings are shown and no date is applied without a decision."),
        new("Older hiring report", "Row 20 repeats \"Employee Name\" across all 16,384 columns; cell A12 holds a stray \"h\"; Contract values are written تم (done).",
            "The older copy is kept as evidence only; the current hiring report is the source of record."),
    ];
}
