using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Bill of a consultation. The booking of the payment itself needs SQL Server: workflows.js, step 6a. All records are synthetic.</summary>
public class BillingVisitTests
{
    [Fact]
    public async Task A_new_bill_never_starts_with_paid_money()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Patients.Add(new Patient { Id = 1, FirstName = "Synthetic", LastName = "Person" });
        await db.SaveChangesAsync();

        var bill = await new BillingService(db, ClinicalSafetyTests.Silent.Of<ISystemNotificationService>()).CreateBillAsync(new Bill { PatientId = 1, TotalAmount = 700, PaidAmount = 700, Status = "Paid", Notes = BillingService.NoteForVisit(5) });

        Assert.Equal(("Unpaid", 0m, 700m), (bill.Status, bill.PaidAmount, bill.PendingAmount));
    }
}
