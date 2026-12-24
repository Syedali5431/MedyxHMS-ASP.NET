using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>The portal opens the record of the account and of nobody else. Account numbers and patient numbers are both counters and can be equal.</summary>
public class PortalOwnRecordTests
{
    [Fact]
    public async Task An_account_number_never_opens_the_patient_with_the_same_number()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new ApplicationUser { Id = "18", UserName = "new.patient", FirstName = "New", LastName = "Patient" });
        db.Patients.Add(new Patient { Id = 18, PatientId = "PTN18", FirstName = "Synthetic", LastName = "Somebody-else" });
        db.Patients.Add(new Patient { Id = 209, PatientId = "PTN209", FirstName = "Synthetic", LastName = "New", UserId = "18" });
        db.Patients.Add(new Patient { Id = 300, PatientId = "19", FirstName = "Synthetic", LastName = "Number" });
        await db.SaveChangesAsync();
        var portal = new PatientPortalService(db, null!, null!, null!);

        Assert.Equal(209, (await portal.GetPatientByUserIdAsync("18"))!.Id);
        // Accounts without a record see nothing, also when a patient or hospital number is the same.
        Assert.Null(await portal.GetPatientByUserIdAsync("19"));
        Assert.Null(await portal.GetPatientByUserIdAsync("300"));
        Assert.Null(await portal.GetPatientByUserIdAsync(""));
        Assert.Equal(18, (await portal.GetPatientByIdAsync("18"))!.Id);
    }

    [Fact]
    public void Portal_pages_look_up_patients_by_account_only()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "MedyxHMS.csproj"))) root = root.Parent;
        foreach (var file in Directory.GetFiles(Path.Combine(root!.FullName, "Controllers", "PatientPortal"), "*.cs"))
            Assert.DoesNotContain("GetPatientByIdAsync(", File.ReadAllText(file));
    }
}
