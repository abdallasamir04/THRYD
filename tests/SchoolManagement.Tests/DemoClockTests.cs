using SchoolManagement.Web.Common;

namespace SchoolManagement.Tests;

/// <summary>The test-only demonstration clock: a simulated school time from a file, running on in real time.</summary>
public class DemoClockTests
{
    [Fact]
    public void The_demo_clock_starts_at_the_time_in_its_file_and_falls_back_to_system_time()
    {
        var path = Path.Combine(Path.GetTempPath(), $"demo-clock-{Guid.NewGuid():N}.txt");
        try
        {
            var clock = new FileDemoClock(path);
            Assert.True(Math.Abs((clock.GetUtcNow() - DateTimeOffset.UtcNow).TotalSeconds) < 5);      // no file: system time

            File.WriteAllText(path, "2031-03-12T08:10:00+02:00");
            var school = new SchoolTimeService(clock);
            Assert.Equal(new DateOnly(2031, 3, 12), school.Today);
            Assert.InRange(school.TimeOfDay, new TimeOnly(8, 10), new TimeOnly(8, 10, 5));

            File.WriteAllText(path, "2031-03-12T09:05:00+02:00");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            Assert.InRange(school.TimeOfDay, new TimeOnly(9, 5), new TimeOnly(9, 5, 5));            // moved on

            File.WriteAllText(path, "not a time");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(1));
            Assert.True(Math.Abs((clock.GetUtcNow() - DateTimeOffset.UtcNow).TotalSeconds) < 5);      // invalid: system time
        }
        finally { File.Delete(path); }
    }
}
