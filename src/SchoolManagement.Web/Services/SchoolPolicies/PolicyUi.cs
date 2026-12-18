using System.Globalization;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.SchoolPolicies;

/// <summary>Labels and formats of the School Policies pages.</summary>
public static class PolicyUi
{
    public const string NotRecorded = "Not recorded";

    public static string Status(SchoolPolicyStatus status) => status switch
    {
        SchoolPolicyStatus.Draft => "Draft",
        SchoolPolicyStatus.Published => "Published",
        SchoolPolicyStatus.Archived => "Archived",
        _ => status.ToString(),
    };

    public static string Badge(SchoolPolicyStatus status) => status switch
    {
        SchoolPolicyStatus.Published => "badge badge--success",
        SchoolPolicyStatus.Draft => "badge badge--warning",
        _ => "badge badge--neutral",
    };

    public static string Icon(SchoolPolicyStatus status) => status switch
    {
        SchoolPolicyStatus.Published => "check-circle",
        SchoolPolicyStatus.Draft => "pencil",
        _ => "inbox",
    };

    public static string Day(DateOnly? day) => day is { } d ? d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : NotRecorded;

    /// <summary>The value of a date input (yyyy-MM-dd), empty when there is no date.</summary>
    public static string Iso(DateOnly? day) => day is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
}
