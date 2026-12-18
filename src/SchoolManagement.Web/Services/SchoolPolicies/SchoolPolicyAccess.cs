using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.SchoolPolicies;

/// <summary>School Policies permissions. Numbers are stored in <see cref="ModuleAccessGrant.Permission"/>: never reuse one.</summary>
public enum SchoolPolicyPermission
{
    /// <summary>See every policy, drafts and archived ones included (published policies need no permission).</summary>
    ViewAll = 1,

    /// <summary>Add policies, edit them, attach documents, manage categories.</summary>
    Manage = 10,

    /// <summary>Publish a policy, or take it back to draft.</summary>
    Publish = 20,

    /// <summary>Archive a policy that is no longer active, or restore it to draft.</summary>
    Archive = 30,
}

/// <summary>
/// School Policies permissions of the person in this request (typed wrapper over <see cref="IModuleAccess"/>). The Super Admin
/// holds every permission; anyone else holds only what the Super Admin gives on School Policies → Permissions. Reading a
/// published policy needs no permission: every staff account may read the policies in force.
/// </summary>
public interface ISchoolPolicyAccess
{
    bool IsSuperAdmin { get; }
    int? StaffId { get; }
    Task<bool> HasAsync(SchoolPolicyPermission permission, CancellationToken ct = default);

    /// <summary>Any School Policies permission: the person manages policies and sees drafts and archived ones.</summary>
    Task<bool> ManagesAsync(CancellationToken ct = default);

    Task EnsureAsync(SchoolPolicyPermission permission, CancellationToken ct = default);
}

public sealed class SchoolPolicyAccess(IModuleAccess access) : ISchoolPolicyAccess
{
    public bool IsSuperAdmin => access.IsSuperAdmin;
    public int? StaffId => access.StaffId;

    public Task<bool> HasAsync(SchoolPolicyPermission permission, CancellationToken ct = default) =>
        access.HasAsync(ErpModule.SchoolPolicies, (int)permission, ct);

    public Task<bool> ManagesAsync(CancellationToken ct = default) => access.AnyAsync(ErpModule.SchoolPolicies, ct);

    public async Task EnsureAsync(SchoolPolicyPermission permission, CancellationToken ct = default)
    {
        if (!await HasAsync(permission, ct)) throw new ModuleAccessDeniedException();
    }
}

/// <summary>What the person may do in School Policies (decided once per page).</summary>
public sealed record SchoolPolicyRights(bool ViewAll, bool Manage, bool Publish, bool Archive, bool SuperAdmin)
{
    public bool Manager => ViewAll || Manage || Publish || Archive;

    public static async Task<SchoolPolicyRights> OfAsync(ISchoolPolicyAccess access, CancellationToken ct)
    {
        var manage = await access.HasAsync(SchoolPolicyPermission.Manage, ct);
        var publish = await access.HasAsync(SchoolPolicyPermission.Publish, ct);
        var archive = await access.HasAsync(SchoolPolicyPermission.Archive, ct);
        var viewAll = await access.HasAsync(SchoolPolicyPermission.ViewAll, ct);
        return new SchoolPolicyRights(viewAll || manage || publish || archive, manage, publish, archive, access.IsSuperAdmin);
    }
}

/// <summary>The School Policies permission catalog (Permissions page). No role templates: permissions are given one by one.</summary>
public static class SchoolPolicyCatalog
{
    private static ModulePermissionInfo P(SchoolPolicyPermission p, string name, string description, ModulePermissionAction action) =>
        new((int)p, "Policies", name, description, action);

    public static readonly ModuleCatalog Catalog = new(ErpModule.SchoolPolicies, "School Policies", "/school-policies",
    [
        P(SchoolPolicyPermission.ViewAll, "View all policies", "See draft and archived policies as well as published ones, with their history.", ModulePermissionAction.View),
        P(SchoolPolicyPermission.Manage, "Add and edit policies", "Add policies, edit their text and details, attach documents and manage the categories.", ModulePermissionAction.Change),
        P(SchoolPolicyPermission.Publish, "Publish policies", "Publish a policy so every staff member can read it, or take it back to draft.", ModulePermissionAction.Decide),
        P(SchoolPolicyPermission.Archive, "Archive policies", "Archive a policy that is no longer active, or restore it to draft.", ModulePermissionAction.Decide),
    ],
    []);
}
