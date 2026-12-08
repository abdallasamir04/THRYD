using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace SchoolManagement.Web.Services.Accounts;

/// <summary>
/// The approved sign-in limits (configuration section "RateLimits:Login"): at most 600 attempts per client IP address and at
/// most 10 attempts per e-mail address within 5 minutes. Sliding windows (one segment per minute, no queue), so a burst at a
/// window boundary cannot double the limit. Applies to the sign-in form submission only.
/// </summary>
public sealed class LoginRateLimitOptions
{
    public const string Section = "RateLimits:Login";

    public int PerIpPermitLimit { get; set; } = 600;
    public int PerEmailPermitLimit { get; set; } = 10;
    public int WindowMinutes { get; set; } = 5;
}

/// <summary>Which limit refused an attempt (internal only: the page never says which).</summary>
public enum LoginLimit
{
    None = 0,
    IpAddress = 1,
    Email = 2,
}

/// <summary>
/// Counts sign-in attempts per IP address and per normalised e-mail (every attempt, including unknown addresses, so the
/// answer never reveals whether an account exists). Attempts refused here never reach the password check, so they never add to
/// the account lockout counter. Partitions that stay idle are released by the limiter, so random addresses cannot exhaust
/// memory. In-memory: correct for one server instance.
/// </summary>
public sealed class LoginRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> _ip;
    private readonly PartitionedRateLimiter<string> _email;
    private readonly ConcurrentDictionary<string, DateTime> _audited = new();
    private readonly TimeSpan _window;

    public LoginRateLimiter(IOptions<LoginRateLimitOptions> options)
    {
        var o = options.Value;
        _window = TimeSpan.FromMinutes(Math.Max(1, o.WindowMinutes));
        _ip = Create(Math.Max(1, o.PerIpPermitLimit), _window);
        _email = Create(Math.Max(1, o.PerEmailPermitLimit), _window);
    }

    private static PartitionedRateLimiter<string> Create(int permits, TimeSpan window) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            SegmentsPerWindow = Math.Max(1, (int)window.TotalMinutes),
            QueueLimit = 0,
            AutoReplenishment = true,
        }));

    /// <summary>The e-mail key: trimmed and upper-cased invariantly, as Identity normalises addresses.</summary>
    public static string EmailKey(string? email) => (email ?? "").Trim().ToUpperInvariant();

    /// <summary>
    /// Counts one attempt against both limits. Both are always counted (an attempt refused by one still uses the other), so
    /// spreading attempts across addresses or IPs never helps.
    /// </summary>
    public LoginLimit TryAttempt(string? ipAddress, string? email)
    {
        using var ip = _ip.AttemptAcquire("ip:" + (ipAddress ?? "unknown"));
        using var mail = _email.AttemptAcquire("email:" + EmailKey(email));
        if (!ip.IsAcquired) return LoginLimit.IpAddress;
        if (!mail.IsAcquired) return LoginLimit.Email;
        return LoginLimit.None;
    }

    /// <summary>True at most once per partition per window, so an attack cannot flood the audit table.</summary>
    public bool ShouldAudit(LoginLimit limit, string? ipAddress, string? email)
    {
        var key = limit == LoginLimit.IpAddress ? "ip:" + ipAddress : "email:" + EmailKey(email);
        var now = DateTime.UtcNow;
        if (_audited.Count > 10_000)
            foreach (var old in _audited.Where(p => now - p.Value >= _window).Select(p => p.Key).ToList()) _audited.TryRemove(old, out _);
        var due = true;
        _audited.AddOrUpdate(key, now, (_, last) =>
        {
            if (now - last < _window) { due = false; return last; }
            return now;
        });
        return due;
    }

    public void Dispose()
    {
        _ip.Dispose();
        _email.Dispose();
    }
}
