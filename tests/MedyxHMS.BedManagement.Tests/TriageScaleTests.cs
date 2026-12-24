using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Versions, approval and return of the triage scale. The scales are invented.</summary>
public class TriageScaleTests
{
    private static List<TriageLevel> Scale(int first = 5) => new() { new(1, "Red", "#c0392b", first, "Test"), new(2, "Green", "#1e8449", 60, "Test") };
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);

    private static async Task<ClinicalSafetyTests.World> WorldAsync()
    {
        var w = new ClinicalSafetyTests.World("Doctor");
        w.Db.TriageCategories.Add(new TriageCategory { Level = 1, Name = "Start", TargetMinutes = 0 });
        await TriageScaleService.AddFirstVersionAsync(w.Db);
        return w;
    }

    private static int Last(ClinicalSafetyTests.World w) => w.Db.TriageScaleVersions.Max(v => v.Id);

    [Fact]
    public async Task The_scale_found_at_the_start_works_with_a_warning()
    {
        var w = await WorldAsync();
        await TriageScaleService.AddFirstVersionAsync(w.Db);
        Assert.Equal(TriageScaleVersion.NotApproved, Assert.Single(w.Db.TriageScaleVersions).Status);
        Assert.Contains("has not been approved", await w.Triage.WarningAsync());
    }

    [Fact]
    public async Task A_draft_changes_nothing_until_another_doctor_approves_it()
    {
        var w = await WorldAsync();
        await w.Act("Doctor", "first").Triage.ProposeAsync(Scale(), "Synthetic scale", "Test");
        var id = Last(w);
        Assert.Equal("Start", Assert.Single(w.Db.TriageCategories.Where(c => c.IsActive)).Name);
        await Refused(() => w.Triage.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Act("Admin", "admin").Triage.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Act("Doctor", "second").Triage.ApproveAsync(id, " ", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Triage.ApproveAsync(id, "Test", DateTime.Today, null));
        await Refused(() => w.Triage.ApproveAsync(id, "Test", null, null));
        await Refused(() => w.Triage.ProposeAsync(Scale(), "Synthetic scale", "A second draft"));
        await w.Triage.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null);
        Assert.Equal(new[] { "Red", "Green" }, w.Db.TriageCategories.Where(c => c.IsActive).OrderBy(c => c.Level).Select(c => c.Name));
        Assert.Null(await w.Triage.WarningAsync());
        await Refused(() => w.Triage.RejectAsync(id, "Too late"));
    }

    [Fact]
    public async Task Earlier_patients_keep_their_category_and_an_approved_version_can_return()
    {
        var w = await WorldAsync();
        foreach (var first in new[] { 5, 8 })
        {
            await w.Act("Doctor", "first").Triage.ProposeAsync(Scale(first), "Synthetic scale", "Test");
            await w.Act("Doctor", "second").Triage.ApproveAsync(Last(w), "Test", DateTime.Today.AddYears(1), null);
        }
        Assert.Equal(new[] { 5, 8 }, w.Db.TriageCategories.Where(c => c.Name == "Red").Select(c => c.TargetMinutes).OrderBy(m => m));
        var versions = w.Db.TriageScaleVersions.OrderBy(v => v.VersionNumber).ToList();
        await Refused(() => w.Triage.RollBackAsync(versions[0].Id, "Never approved"));
        await Refused(() => w.Triage.RollBackAsync(versions[2].Id, "In use"));
        await w.Triage.RollBackAsync(versions[1].Id, "Test");
        Assert.Equal(5, w.Db.TriageCategories.Single(c => c.IsActive && c.Name == "Red").TargetMinutes);
        Assert.Equal(4, w.Db.TriageScaleVersions.Max(v => v.VersionNumber));
        Assert.Equal(4, w.Db.TriageCategories.Count()); // Start, Red 5, Green, Red 8: no copies
    }

    [Fact]
    public async Task A_rejected_draft_makes_room_for_the_next()
    {
        var w = await WorldAsync();
        await w.Act("Admin", "admin").Triage.ProposeAsync(Scale(), "Synthetic scale", "Test");
        await Refused(() => w.Act("Doctor", "second").Triage.RejectAsync(Last(w), ""));
        await w.Triage.RejectAsync(Last(w), "Test");
        await w.Triage.ProposeAsync(Scale(), "Synthetic scale", "Test");
        Assert.Equal(3, w.Db.TriageScaleVersions.Count());
        await Refused(() => w.Act("Nurse", "nurse").Triage.ProposeAsync(Scale(), "Synthetic scale", "Test"));
    }

    [Fact]
    public void A_passed_review_date_is_shown() =>
        Assert.Contains("review", TriageScaleService.Warning(new TriageScaleVersion { Status = TriageScaleVersion.Approved, ReviewOn = new DateTime(2026, 1, 1) }, new DateTime(2026, 1, 2)));

    [Theory]
    [InlineData(1, "A", 5, 2, "A", 9)]
    [InlineData(1, "A", 5, 3, "B", 9)]
    [InlineData(1, "A", 5, 1, "B", 9)]
    [InlineData(1, "A", 9, 2, "B", 5)]
    [InlineData(1, "A", -1, 2, "B", 5)]
    [InlineData(1, "A", 5, 2, "B", 1441)]
    [InlineData(1, "A", 5, 2, "", 9)]
    public void Impossible_scales_are_refused(int l1, string n1, int t1, int l2, string n2, int t2) =>
        Assert.Throws<ClinicalException>(() => TriageScaleService.Checked(new TriageLevel[] { new(l1, n1, "#c0392b", t1, ""), new(l2, n2, "#c0392b", t2, "") }));
}
