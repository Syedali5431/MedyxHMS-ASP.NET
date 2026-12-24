using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>When a backup is due and which old ones may go. The run itself is tested in tests/browser/backups.js.</summary>
public class BackupScheduleTests
{
    private static BackupPlan Plan(string repeat, string at = "02:00", string day = "Sunday") =>
        BackupScheduleService.Read(new Dictionary<string, string> { ["Backup:Repeat"] = repeat, ["Backup:At"] = at, ["Backup:Day"] = day });

    [Fact]
    public void Off_is_never_due() { Assert.Null(Plan("Off").LastDue(DateTime.Now)); Assert.Null(Plan("nonsense").NextDue(DateTime.Now)); }

    [Theory] // 24 December 2026 is a Thursday
    [InlineData("Daily", "2026-12-24T01:59", "2026-12-23T02:00", "2026-12-24T02:00")]
    [InlineData("Daily", "2026-12-24T02:00", "2026-12-24T02:00", "2026-12-25T02:00")]
    [InlineData("Weekly", "2026-12-24T12:00", "2026-12-20T02:00", "2026-12-27T02:00")]
    [InlineData("Weekly", "2026-12-27T01:00", "2026-12-20T02:00", "2026-12-27T02:00")]
    [InlineData("Weekly", "2026-12-27T03:00", "2026-12-27T02:00", "2027-01-03T02:00")]
    public void The_last_and_the_next_planned_time(string repeat, string now, string last, string next)
    {
        Assert.Equal(DateTime.Parse(last), Plan(repeat).LastDue(DateTime.Parse(now)));
        Assert.Equal(DateTime.Parse(next), Plan(repeat).NextDue(DateTime.Parse(now)));
    }

    [Fact]
    public void Only_old_scheduled_backups_go_and_three_good_ones_always_stay()
    {
        var now = new DateTime(2026, 12, 24);
        DatabaseBackup B(int id, int age, string by = BackupScheduleService.Author, string status = "Succeeded", string file = "a.bak") => new() { Id = id, StartedAt = now.AddDays(-age), CreatedBy = by, Status = status, FileName = file };
        var all = new[] { B(1, 1), B(2, 40), B(3, 41), B(4, 42), B(5, 43), B(6, 90, "admin"), B(7, 91, status: "Failed"), B(8, 95, file: "a.zip"), B(9, 20) };
        Assert.Equal(new[] { 3, 4, 5 }, BackupScheduleService.TooOld(all, 30, now).Select(b => b.Id).Order());
        Assert.Empty(BackupScheduleService.TooOld(all.Where(b => b.Id is 3 or 4 or 5), 1, now));
    }
}
