using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Hr;

namespace SchoolManagement.Tests;

/// <summary>
/// HR → Permissions after the redesign: the same permission keys and grant rules, shown as a catalog grouped by the part of
/// HR each permission opens, with plain names and one-line descriptions. Test database only (Administration mode = Super Admin).
/// </summary>
[Collection("db")]
public partial class HrPermissionsPageTests(DbFixture fx)
{
    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex Token();

    [Fact]
    public void The_permission_keys_are_unchanged_and_the_catalog_describes_each_once()
    {
        // The stored values of the keys (HrPermissionGrants.Permission) are exactly the ones before the redesign.
        Assert.Equal(new Dictionary<string, int>
        {
            ["OverviewView"] = 1, ["DocumentsView"] = 10, ["DocumentsManage"] = 11, ["DocumentsVerify"] = 12, ["DocumentsRemove"] = 13,
            ["DocumentTypesManage"] = 14, ["RequestsView"] = 20, ["RequestsReview"] = 21, ["WorkPlansView"] = 30, ["ReportsView"] = 40, ["ReportsExport"] = 41,
        }, Enum.GetValues<HrPermission>().ToDictionary(p => p.ToString(), p => (int)p));

        Assert.Equal(Enum.GetValues<HrPermission>().Order(), HrPermissions.All.Select(i => i.Permission).Order());   // each key once
        Assert.All(HrPermissions.All, i => Assert.Contains(HrPermissions.Groups, g => g.Key == i.GroupKey));
        Assert.All(HrPermissions.Groups, g => Assert.Contains(HrPermissions.All, i => i.GroupKey == g.Key));       // no empty group
        Assert.Equal(["overview", "documents", "requests", "work-plans", "reports"], HrPermissions.Groups.Select(g => g.Key));
        Assert.Equal(HrPermissions.All.Count, HrPermissions.All.Select(i => i.Name).Distinct().Count());
        Assert.Equal(HrPermissions.All.Count, HrPermissions.All.Select(i => i.Description).Distinct().Count());
        foreach (var i in HrPermissions.All)
            foreach (var key in Enum.GetNames<HrPermission>())
                Assert.DoesNotContain(key, i.Name + " " + i.Description + " " + i.Includes);                       // no internal keys shown

        // The whole-school-only rule (checked by GrantAsync) is the same two permissions as before.
        Assert.Equal([HrPermission.OverviewView, HrPermission.DocumentTypesManage], HrPermissions.All.Where(i => i.WholeSchoolOnly).Select(i => i.Permission));
    }

    [Fact]
    public async Task The_page_lists_every_permission_by_group_and_gives_and_takes_away_as_before()
    {
        var (staffId, staffName) = await fx.NewTeacherAsync();
        var client = fx.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var html = await client.GetStringAsync("/hr/permissions");
        Assert.Contains("<h1 class=\"page-title\">HR Permissions</h1>", html);
        foreach (var g in HrPermissions.Groups) Assert.Contains($"data-pm-group=\"{g.Key}\"", html);
        foreach (var i in HrPermissions.All)
        {
            Assert.Contains(System.Net.WebUtility.HtmlEncode(i.Name), html);
            // The checkbox posts the same value as before, to the grant form (it sits in the catalog, outside the form element).
            Assert.Matches($"<input class=\"pm-row__check\" type=\"checkbox\" id=\"pm-perm-{(int)i.Permission}\" name=\"Permissions\" value=\"{i.Permission}\" form=\"pm-grant\"", html);
        }
        Assert.Contains("id=\"pm-grant\"", html);
        Assert.Contains("action=\"/hr/permissions/grant\"", html);

        // Give two permissions to a staff member through the page, with a department scope.
        var token = Token().Match(html).Groups[1].Value;
        var given = await client.PostAsync("/hr/permissions/grant", new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", token), new("Kind", "StaffMember"), new("StaffMemberId", staffId.ToString()), new("Scope", "Department"),
            new("Permissions", "DocumentsVerify"), new("Permissions", "RequestsReview"),
        ]));
        Assert.Equal(HttpStatusCode.Redirect, given.StatusCode);

        // A whole-school-only permission is still refused for a narrower scope.
        await client.PostAsync("/hr/permissions/grant", new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", token), new("Kind", "StaffMember"), new("StaffMemberId", staffId.ToString()), new("Scope", "Department"),
            new("Permissions", "OverviewView"),
        ]));

        await using (var db = fx.NewContext())
        {
            var grants = await db.HrPermissionGrants.AsNoTracking().Where(g => g.StaffMemberId == staffId).OrderBy(g => g.Permission).ToListAsync();
            Assert.Equal([HrPermission.DocumentsVerify, HrPermission.RequestsReview], grants.Select(g => g.Permission));
            Assert.All(grants, g => Assert.Equal((HrGranteeKind.StaffMember, HrScope.Department, (DateTime?)null), (g.GranteeKind, g.Scope, g.RevokedAt)));
        }

        // The page shows who holds each permission, with a "Take away" for each grant.
        html = await client.GetStringAsync("/hr/permissions");
        int verifyGrant;
        await using (var db = fx.NewContext())
            verifyGrant = await db.HrPermissionGrants.Where(g => g.StaffMemberId == staffId && g.Permission == HrPermission.DocumentsVerify).Select(g => g.Id).SingleAsync();
        Assert.Contains($"action=\"/hr/permissions/{verifyGrant}/revoke\"", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(staffName), html);

        // Checking the person lists both, in plain words.
        var person = await client.GetStringAsync($"/hr/permissions?person={staffId}");
        Assert.Contains("Verify documents", person);
        Assert.Contains("Approve or reject requests", person);

        // Taking one away keeps the record.
        token = Token().Match(html).Groups[1].Value;
        var revoked = await client.PostAsync($"/hr/permissions/{verifyGrant}/revoke", new FormUrlEncodedContent([new("__RequestVerificationToken", token)]));
        Assert.Equal(HttpStatusCode.Redirect, revoked.StatusCode);
        await using (var db = fx.NewContext())
        {
            var row = await db.HrPermissionGrants.AsNoTracking().SingleAsync(g => g.Id == verifyGrant);
            Assert.NotNull(row.RevokedAt);
            Assert.Equal(1, await db.HrPermissionGrants.CountAsync(g => g.StaffMemberId == staffId && g.RevokedAt == null));
        }
    }
}
