using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SchoolManagement.Tests;

/// <summary>
/// Forms marked <c>data-loading</c> show the pressed button as busy while the browser sends the form. A disabled button is
/// left out of the data the browser sends, so app.js copies the pressed button's name and value into a hidden field before
/// disabling it. Without that copy (before 17 Dec 2026) the browser-posted forms lost it: Finalize on a doctor consultation
/// saved a draft, Save amendment was treated as a draft save, and the timetable preview's Add / Remove / Break / Save did nothing.
/// The behaviour report recovered it through its own chosenIntent field; the HR review and the Floor Audit inspection are
/// posted by the AJAX path, which adds the pressed button itself. These tests pin the copy in the served script and the
/// five forms whose buttons carry the action (intent, submit, verified, Op). The browser behaviour is checked with Edge
/// (record: docs/erp/FORM_SUBMITTER_FIX_2026-12-17.md).
/// </summary>
[Collection("db")]
public sealed class FormSubmitterTests(DbFixture fx)
{
    [Fact]
    public async Task The_served_script_keeps_the_pressed_button_before_showing_it_busy()
    {
        var js = await fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }).GetStringAsync("/js/app.js");
        var hold = js[js.IndexOf("function holdSubmitter(", StringComparison.Ordinal)..];
        hold = hold[..hold.IndexOf("\n    }", StringComparison.Ordinal)];
        // The copy is a hidden field with the pressed button's own name and value, written before the button is disabled.
        Assert.Contains("copy.type = \"hidden\"", hold);
        Assert.Contains("copy.name = pressed.name", hold);
        Assert.Contains("copy.value = pressed.value", hold);
        Assert.True(hold.IndexOf("form.appendChild(copy)", StringComparison.Ordinal) < hold.IndexOf("setBusy(button, true)", StringComparison.Ordinal));
        // An earlier copy never adds a second value (a page restored from the back/forward cache is released too).
        Assert.Contains("input[data-submitter-copy]", hold);
        Assert.Contains("window.addEventListener(\"pageshow\"", js);
        // Both browser-submitted paths (data-loading / confirmed, and the old-browser fallback) go through the copy;
        // the button is no longer disabled directly there.
        Assert.Contains("form.hasAttribute(\"data-loading\")) holdSubmitter(form, submitter, e.submitter);", js);
        Assert.Contains("holdSubmitter(form, submitter, e.submitter); Unsaved.suspend(); form.submit();", js);
        Assert.DoesNotContain("form.hasAttribute(\"data-loading\")) setBusy(", js);
        // AJAX forms add the pressed button to their own request, as before.
        Assert.Contains("if (submitter && submitter.name) data.append(submitter.name, submitter.value);", js);
    }

    [Theory]
    [InlineData("HealthClinic/Day/Consultation.cshtml", "intent", new[] { "draft", "finalize", "amend" })]
    [InlineData("Behaviour/ReportForm.cshtml", "intent", new[] { "draft", "final" })]
    [InlineData("FloorAudit/InspectionForm.cshtml", "submit", new[] { "correct", "save-stay", "save", "complete" })]
    [InlineData("HrDocuments/DocumentReview.cshtml", "verified", new[] { "true", "false" })]
    [InlineData("TimetableUpload/Preview.cshtml", "Op", new[] { "check", "save", "add-period" })]
    public void The_five_forms_whose_buttons_carry_the_action_are_covered(string view, string name, string[] values)
    {
        var html = File.ReadAllText(Path.Combine(RepositoryRoot()!, "src", "SchoolManagement.Web", "Views", view));
        Assert.Matches(new Regex("<form [^>]*data-loading"), html);
        foreach (var value in values)
            Assert.Contains($"type=\"submit\" name=\"{name}\" value=\"{value}\"", html);
    }

    private static string? RepositoryRoot([System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
    {
        static string? Up(string? dir)
        {
            while (dir is not null && !File.Exists(Path.Combine(dir, "SchoolManagement.sln"))) dir = Path.GetDirectoryName(dir);
            return dir;
        }
        return Up(AppContext.BaseDirectory) ?? (sourceFile.Length > 0 ? Up(Path.GetDirectoryName(sourceFile)) : null);
    }
}
