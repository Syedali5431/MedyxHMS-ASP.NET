using MedyxHMS.Controllers;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>What a patient pays for medicines is recorded on the pharmacy bill, never more than is owed.</summary>
public class PharmacyBillPaymentTests
{
    [Fact]
    public async Task A_pharmacy_bill_is_paid_in_parts_and_never_too_much()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.PharmacyBills.Add(new PharmacyBill { Id = 1, BillNumber = "RX-1", PatientId = 1, BillDate = DateTime.Today, TotalAmount = 100m, PaidAmount = 0m, Status = "Pending", PaymentMethod = "", Notes = "", CreatedBy = "test" });
        db.PharmacyBills.Add(new PharmacyBill { Id = 2, BillNumber = "RX-2", PatientId = 1, BillDate = DateTime.Today, TotalAmount = 100m, PaidAmount = 0m, Status = "Cancelled", PaymentMethod = "", Notes = "", CreatedBy = "test" });
        await db.SaveChangesAsync();

        async Task<PharmacyBill> Pay(int id, decimal amount, string method = "Cash")
        {
            var http = new DefaultHttpContext();
            var controller = new PrescriptionController(ClinicalSafetyTests.Silent.Of<IPrescriptionService>(), ClinicalSafetyTests.Silent.Of<IPatientService>(), ClinicalSafetyTests.Silent.Of<IBillingService>(), ClinicalSafetyTests.Silent.Of<IAuditService>(), db)
            { ControllerContext = new ControllerContext { HttpContext = http }, TempData = new TempDataDictionary(http, ClinicalSafetyTests.Silent.Of<ITempDataProvider>()) };
            Assert.IsType<RedirectToActionResult>(await controller.PayBill(id, 9, amount, method));
            db.ChangeTracker.Clear();
            return (await db.PharmacyBills.FindAsync(id))!;
        }

        Assert.Equal(0m, (await Pay(1, 100.01m)).PaidAmount);
        Assert.Equal(0m, (await Pay(1, 0m)).PaidAmount);
        Assert.Equal(0m, (await Pay(1, -5m)).PaidAmount);
        Assert.Equal(0m, (await Pay(1, 10m, "Something")).PaidAmount);
        Assert.Equal(0m, (await Pay(2, 10m)).PaidAmount);

        var part = await Pay(1, 40m);
        Assert.Equal((40m, "Pending"), (part.PaidAmount, part.Status));
        Assert.Equal(40m, (await Pay(1, 60.01m)).PaidAmount);
        var whole = await Pay(1, 60m, "Card");
        Assert.Equal((100m, "Paid", "Card"), (whole.PaidAmount, whole.Status, whole.PaymentMethod));
        Assert.Equal(100m, (await Pay(1, 1m)).PaidAmount);
    }
}
