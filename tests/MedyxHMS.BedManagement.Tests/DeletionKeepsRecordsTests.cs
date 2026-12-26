using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

// Purpose: Removing a test from the catalogue never removes the results of patients (V77). All records are synthetic.
namespace MedyxHMS.BedManagement.Tests;

public class DeletionKeepsRecordsTests
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task A_lab_test_with_results_is_switched_off_and_an_unused_one_is_deleted()
    {
        _db.AddRange(new LabTest { Id = 1, TestName = "Used" }, new LabTest { Id = 2, TestName = "Unused" }, new LabResult { Id = 5, LabTestId = 1, PatientId = 1, HospitalId = 3 });
        await _db.SaveChangesAsync();
        var service = new LabService(_db, null!);
        Assert.False(await service.DeleteLabTestAsync(1));
        Assert.True(await service.DeleteLabTestAsync(2));
        Assert.False((await _db.LabTests.SingleAsync()).IsActive);
        Assert.Equal(1, await _db.LabResults.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task An_imaging_test_with_reports_is_switched_off_and_an_unused_one_is_deleted()
    {
        _db.AddRange(new RadiologyTest { Id = 1, TestName = "Used" }, new RadiologyTest { Id = 2, TestName = "Unused" }, new RadiologyResult { Id = 5, RadiologyTestId = 1, PatientId = 1, HospitalId = 3 });
        await _db.SaveChangesAsync();
        var service = new RadiologyService(_db);
        Assert.False(await service.DeleteRadiologyTestAsync(1));
        Assert.True(await service.DeleteRadiologyTestAsync(2));
        Assert.False((await _db.RadiologyTests.SingleAsync()).IsActive);
        Assert.Equal(1, await _db.RadiologyResults.IgnoreQueryFilters().CountAsync());
    }
}
