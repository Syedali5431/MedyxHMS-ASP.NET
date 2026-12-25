using MedyxHMS.Data;
using MedyxHMS.Models;

using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Results have only the states that lists and counters know, and an authorised report is locked.</summary>
public class ResultStateTests
{
    [Theory]
    [InlineData("Pending", "Ordered")]
    [InlineData("InProgress", "In Progress")]
    [InlineData("Completed", "Completed")]
    public void OldWordsAreTranslated(string given, string saved) => Assert.Equal(saved, ResultStates.Known(given));

    [Fact]
    public void AnUnknownStateIsRefused() => Assert.Throws<InvalidOperationException>(() => ResultStates.Known("Nonsense"));

    [Fact]
    public async Task AnAuthorisedReportCannotBeChangedOrDeleted()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        RadiologyResult New(int id) => new() { Id = id, PatientId = 1, RadiologyTestId = 1, OrderNumber = "R" + id, Findings = "Synthetic", Impression = "Synthetic", Status = "Completed", PerformedBy = "", VerifiedBy = "", ImagePath = "", Notes = "" };
        db.RadiologyResults.AddRange(New(1), New(2));
        db.ImagingStudies.Add(new ImagingStudy { RadiologyResultId = 1, AuthorisedAt = DateTime.Now, AuthorisedBy = "Synthetic" });
        await db.SaveChangesAsync();
        var service = new RadiologyService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateRadiologyResultStatusAsync(1, "Ordered"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteRadiologyResultAsync(1));
        var change = New(1);
        change.Findings = "Changed";
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateRadiologyResultAsync(change));
        Assert.Equal("Synthetic", (await db.RadiologyResults.AsNoTracking().SingleAsync(r => r.Id == 1)).Findings);
        Assert.True(await service.UpdateRadiologyResultStatusAsync(2, "Ordered"));
    }
}
