using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace SchoolManagement.Tests;

/// <summary>
/// Controllers, view components and the global access filter are created per request, not when the app starts, so a service
/// missing from Program.cs would only fail when its page is first opened. Every constructor dependency must be registered.
/// </summary>
[Collection("db")]
public sealed class ServiceRegistrationTests(DbFixture fx)
{
    [Fact]
    public void Every_controller_view_component_and_filter_dependency_is_registered()
    {
        var isService = fx.Factory.Services.GetRequiredService<IServiceProviderIsService>();
        var types = typeof(Program).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                        && (typeof(ControllerBase).IsAssignableFrom(t) || typeof(ViewComponent).IsAssignableFrom(t)
                            || t == typeof(SchoolManagement.Web.Services.Accounts.StaffAccessFilter)))
            .ToList();
        Assert.Contains(types, t => t.Name == "StudentAffairsController");   // the scan reaches the newest module's controllers

        var missing = types
            .SelectMany(t => t.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(c => c.GetParameters())
                .Where(p => !p.HasDefaultValue && !isService.IsService(p.ParameterType))
                .Select(p => $"{t.Name}({p.ParameterType.Name} {p.Name})"))
            .Distinct()
            .ToList();
        Assert.True(missing.Count == 0, "Not registered: " + string.Join(", ", missing));
    }
}
