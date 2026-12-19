using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>When a scheduled report runs next, and which days it covers.</summary>
public class ScheduledReportTests
{
    [Theory]
    [InlineData("Daily", "2026-12-20 07:00", "2026-12-20 08:00")]
    [InlineData("Daily", "2026-12-20 08:00", "2026-12-21 08:00")]
    [InlineData("Weekly", "2026-12-20 12:00", "2026-12-21 08:00")]
    [InlineData("Monthly", "2026-12-20 12:00", "2027-01-01 08:00")]
    [InlineData("Quarterly", "2026-12-20 12:00", "2027-01-01 08:00")] // failed in every fourth quarter
    [InlineData("Quarterly", "2026-05-02 12:00", "2026-07-01 08:00")]
    [InlineData("Yearly", "2026-12-20 12:00", "2027-01-01 08:00")]
    public void NextRun(string recurrence, string now, string expected) =>
        Assert.Equal(DateTime.Parse(expected), ReportService.NextRunDate(new ReportSchedule { RecurrencePattern = recurrence, TimeOfDay = "08:00" }, DateTime.Parse(now)));

    [Fact]
    public void AnUnreadableTimeMeansEightInTheMorning() =>
        Assert.Equal(new DateTime(2026, 12, 20, 8, 0, 0), ReportService.NextRunDate(new ReportSchedule { RecurrencePattern = "Daily", TimeOfDay = "soon" }, new DateTime(2026, 12, 20)));

    [Theory]
    [InlineData("Daily", "2027-01-01", "2026-12-31", "2026-12-31")]
    [InlineData("Weekly", "2026-12-21", "2026-12-14", "2026-12-20")]
    [InlineData("Monthly", "2027-01-01", "2026-12-01", "2026-12-31")]
    [InlineData("Quarterly", "2027-01-01", "2026-10-01", "2026-12-31")]
    [InlineData("Quarterly", "2026-05-15", "2026-01-01", "2026-03-31")]
    [InlineData("Yearly", "2027-01-01", "2026-01-01", "2026-12-31")]
    public void CoversTheLastCompletedPeriod(string recurrence, string run, string from, string to) =>
        Assert.Equal((DateTime.Parse(from), DateTime.Parse(to)), ScheduledReportRunner.Period(recurrence, DateTime.Parse(run).AddHours(8)));
}
