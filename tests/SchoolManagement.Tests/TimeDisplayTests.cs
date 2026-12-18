using SchoolManagement.Web.Common;
using SchoolManagement.Web.Services.HealthClinic;

namespace SchoolManagement.Tests;

/// <summary>
/// Every time THRYD shows is 12-hour with AM/PM and no leading zero (owner decision, 16 Dec 2026), whatever the server's culture:
/// midnight is 12:xx AM, noon 12:xx PM. Display only: stored and posted values stay 24-hour "HH:mm".
/// </summary>
public class TimeDisplayTests
{
    [Theory]
    [InlineData(0, 0, "12:00 AM")]     // midnight
    [InlineData(0, 15, "12:15 AM")]
    [InlineData(7, 30, "7:30 AM")]     // morning
    [InlineData(11, 59, "11:59 AM")]
    [InlineData(12, 0, "12:00 PM")]    // noon
    [InlineData(12, 45, "12:45 PM")]
    [InlineData(14, 30, "2:30 PM")]    // afternoon
    [InlineData(19, 5, "7:05 PM")]     // evening
    [InlineData(23, 59, "11:59 PM")]
    public void A_time_of_day_is_shown_12_hour_with_AM_PM(int h, int m, string expected)
    {
        Assert.Equal(expected, TimeText.Of(new TimeOnly(h, m)));
        Assert.Equal(expected, TimeText.Of(new DateTime(2026, 12, 16, h, m, 0)));
    }

    [Fact]
    public void Ranges_dates_and_seconds_use_the_same_convention()
    {
        Assert.Equal("7:30 AM – 2:30 PM", TimeText.Range(new TimeOnly(7, 30), new TimeOnly(14, 30)));
        Assert.Equal("11:30 PM – 12:00 AM", TimeText.Range(new TimeOnly(23, 30), new TimeOnly(0, 0)));
        Assert.Equal("Not set", TimeText.Range(null, new TimeOnly(9, 0), "Not set"));
        Assert.Equal("16 Dec 2026, 12:00 PM", TimeText.DateAndTime(new DateTime(2026, 12, 16, 12, 0, 0)));
        Assert.Equal("12:05:09 AM", TimeText.WithSeconds(new DateTime(2026, 12, 16, 0, 5, 9)));
        Assert.Equal("10:00 AM – 10:45 AM", ScheduleRules.Times(new TimeOnly(10, 0), new TimeOnly(10, 45)));
        Assert.Equal("11:30 AM – 12:15 PM", ScheduleRules.Times12(new TimeOnly(11, 30), new TimeOnly(12, 15)));
        Assert.Equal("time not set", ScheduleRules.Times(null, null));
    }

    [Fact]
    public void The_display_does_not_depend_on_the_server_culture()
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-EG");
            Assert.Equal("2:30 PM", TimeText.Of(new TimeOnly(14, 30)));
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-GB");
            Assert.Equal("2:30 PM", TimeText.Of(new TimeOnly(14, 30)));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData("8:00 AM, 1:30 PM", "08:00;13:30")]
    [InlineData("12:00 PM; 12:15 am", "00:15;12:00")]      // noon and a quarter past midnight
    [InlineData("8:00 p.m.", "20:00")]
    [InlineData("10:00; 13:00", "10:00;13:00")]           // 24-hour with a two-digit hour still works
    [InlineData("08:00 13:30", "08:00;13:30")]
    [InlineData("1:30 PM, 1:30 PM", "13:30")]             // repeated once
    [InlineData("", "")]
    public void The_medication_schedule_reads_12_hour_and_24_hour_times(string typed, string stored)
    {
        var (times, error) = ClinicMedicationService.ReadScheduleInput(typed);
        Assert.Null(error);
        Assert.Equal(stored, string.Join(";", times.Select(t => t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture))));
    }

    [Theory]
    [InlineData("8:00", "Add AM or PM to 8:00.")]                // morning or evening? never guessed
    [InlineData("8:00 PM, 1:30", "Add AM or PM to 1:30.")]
    [InlineData("13:00 PM", "With AM or PM the hour is 1 to 12.")]
    [InlineData("25:00", "is not a time")]
    [InlineData("8:75 AM", "is not a time")]
    [InlineData("not a time", "Write each time like 8:00 AM or 1:30 PM")]
    [InlineData("8:00 AM and later", "Write each time like 8:00 AM or 1:30 PM")]
    public void A_schedule_that_cannot_be_read_exactly_is_refused_not_guessed(string typed, string message)
    {
        var (_, error) = ClinicMedicationService.ReadScheduleInput(typed);
        Assert.NotNull(error);
        Assert.Contains(message, error);
    }

    [Theory]
    [InlineData(0b0011111, "Sun–Thu")]
    [InlineData(0b0010101, "Sun, Tue, Thu")]
    [InlineData(0b1111111, "Every day")]
    [InlineData(0, "Days not set")]
    public void Clinic_days_are_summarised(int flags, string expected) => Assert.Equal(expected, ClinicStatusCard.CompactDays(flags));
}
