namespace SchoolManagement.Web.Services.Timetables.Official;

/// <summary>
/// <c>dotnet run -- import-official-timetable</c>: a dry run against the configured database (everything is checked and
/// rolled back); add <c>--apply</c> to commit. Prints the report and exits (non-zero when anything failed).
/// </summary>
public static class OfficialTimetableCommand
{
    public const string Name = "import-official-timetable";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        var apply = args.Contains("--apply");
        using var scope = app.Services.CreateScope();
        var r = await scope.ServiceProvider.GetRequiredService<OfficialTimetableImporter>().RunAsync(apply);
        Console.WriteLine($"Official timetable import from {SchoolTimetablePdf.SourceFile} ({SchoolTimetablePdf.PdfPages} pages, {SchoolTimetablePdf.Classes.Count} classes) — {(r.Applied ? "APPLIED" : "dry run, rolled back")}");
        foreach (var line in r.Lines) Console.WriteLine("  " + line);
        Console.WriteLine($"  School periods changed: {r.SchoolPeriodsChanged}, removed: {r.SchoolPeriodsRemoved}; class periods: {r.ClassPeriodsAdded}; breaks added: {r.BreaksAdded}");
        Console.WriteLine($"  Classes updated: {r.ClassesUpdated}, unchanged: {r.ClassesUnchanged}; lessons created: {r.LessonsCreated}, ended: {r.LessonsEnded}; teachers assigned: {r.TeachersAssigned}");
        Console.WriteLine("  Verification:");
        foreach (var line in r.Verification) Console.WriteLine("    " + line);
        foreach (var e in r.Errors) Console.WriteLine("  ERROR " + e);
        return r.Errors.Count == 0 ? 0 : 1;
    }
}
