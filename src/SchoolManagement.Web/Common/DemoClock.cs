using System.Globalization;

namespace SchoolManagement.Web.Common;

/// <summary>
/// A test-only clock for demonstrations on an isolated database: the current time is read from a file holding a school
/// moment with its offset ("2026-12-06T08:10:00+02:00") and runs on in real time from when the file was written, so a demo
/// can be moved to any session without waiting for it. Used only when <c>Demo:ClockFile</c> is configured in the
/// Development environment (Program.cs); otherwise the system clock is used as always. An unreadable file means system time.
/// </summary>
public sealed class FileDemoClock(string path, TimeProvider? system = null) : TimeProvider
{
    public const string ConfigKey = "Demo:ClockFile";
    public const string LabelKey = "Demo:Label";

    private readonly TimeProvider _system = system ?? TimeProvider.System;
    private readonly object _gate = new();
    private DateTime _stamp = DateTime.MinValue;
    private (DateTimeOffset Anchor, DateTimeOffset WrittenAt)? _value;

    public string Path { get; } = path;

    public override DateTimeOffset GetUtcNow()
    {
        var now = _system.GetUtcNow();
        var read = Read();
        return read is { } r ? (r.Anchor + (now - r.WrittenAt)).ToUniversalTime() : now;
    }

    /// <summary>The simulated time and the real moment it was set (the file's last write), re-read when the file changes.</summary>
    private (DateTimeOffset Anchor, DateTimeOffset WrittenAt)? Read()
    {
        try
        {
            var stamp = File.GetLastWriteTimeUtc(Path);
            lock (_gate)
            {
                if (stamp == _stamp) return _value;
                var text = File.ReadAllText(Path).Trim();
                _value = DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var anchor)
                    ? (anchor, new DateTimeOffset(DateTime.SpecifyKind(stamp, DateTimeKind.Utc)))
                    : null;
                _stamp = stamp;
                return _value;
            }
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
