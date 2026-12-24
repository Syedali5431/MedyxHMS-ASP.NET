using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Salaries and the bill of a hospital stay. All records are synthetic.</summary>
public class MoneyRulesTests
{
    private static ApplicationDbContext Db() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task A_salary_is_basic_plus_allowances_minus_deductions_and_never_below_zero()
    {
        await using var db = Db();
        db.Staff.Add(new Staff { Id = "s1", FirstName = "Synthetic", LastName = "Staff", Salary = 1000 });
        await db.SaveChangesAsync();
        var payroll = new PayrollService(db);
        var month = DateTime.Today;
        Task Refused(DateTime m, decimal plus, decimal minus) => Assert.ThrowsAsync<InvalidOperationException>(() => payroll.GeneratePayrollAsync("s1", m, plus, minus));
        await Refused(month, 0, 1000.01m);
        await Refused(month, -1, 0);
        await Refused(month, 0, -1);
        await Refused(month.AddMonths(3), 0, 0);
        await Refused(default, 0, 0);
        Assert.Empty(db.PayrollRecords);
        var record = await payroll.GeneratePayrollAsync("s1", month, 250.50m, 100.25m);
        Assert.Equal(1150.25m, record.NetSalary);
        await Refused(month, 0, 0);
        Assert.True(await payroll.MarkPayrollAsPaidAsync(record.Id, new DateTime(2026, 1, 5)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => payroll.MarkPayrollAsPaidAsync(record.Id, DateTime.Now));
        Assert.Equal(new DateTime(2026, 1, 5), db.PayrollRecords.Single().PaymentDate);
    }

    [Fact]
    public async Task The_bill_of_a_stay_keeps_part_payments_and_other_charges_and_belongs_to_one_stay()
    {
        await using var db = Db();
        db.Patients.Add(new Patient { Id = 1, PatientId = "P-1", FirstName = "Synthetic", LastName = "One", Email = "one@test.local", Phone = "0", Gender = "Other" });
        const string note = "IPD daily charges bill for IPD Admission ID: ";
        Bill Bill(int id, int stay) => new() { Id = id, BillNumber = "B" + id, PatientId = 1, BillType = "IPD", Notes = note + stay, Status = "Partially Paid", TotalAmount = 300, PaidAmount = 50, PendingAmount = 250, CreatedBy = "test",
            BillItems = new List<BillItem> { new() { ItemName = "Dressing", ItemType = "Service", Description = "", Quantity = 1, UnitPrice = 300, TotalPrice = 300 } } };
        db.Bills.AddRange(Bill(1, 12), Bill(2, 1));
        db.IPDAdmissions.Add(new IPDAdmission { Id = 1, PatientId = 1, AdmissionDate = DateTime.Today.AddDays(-4), DailyCharges = 100, Status = "Admitted" });
        await db.SaveChangesAsync();
        Assert.True(await new IPDService(db).DischargePatientAsync(1, DateTime.Today));
        var mine = db.Bills.Single(b => b.Id == 2);
        Assert.Equal((700m, 650m, "Partially Paid"), (mine.TotalAmount, mine.PendingAmount, mine.Status));
        Assert.Equal(300m, db.Bills.Single(b => b.Id == 1).TotalAmount);
    }
}
