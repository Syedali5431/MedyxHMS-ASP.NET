using System.Reflection;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Figures of the reports. All records are synthetic.</summary>
public class ReportFiguresTests
{
    /// <summary>One hospital, no filter: every member answers with its default.</summary>
    public class NoHospital : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.ReturnType == typeof(IReadOnlyList<HospitalOption>) ? Array.Empty<HospitalOption>()
            : method.ReturnType == typeof(string) ? "Synthetic hospital"
            : method.ReturnType.IsValueType && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
    }

    private static ApplicationDbContext NewDb() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<Func<string, decimal>> FiguresAsync(ApplicationDbContext db, string key, ReportParameters parameters)
    {
        var report = await new ReportEngine(db, DispatchProxy.Create<IExportService, NoHospital>(), DispatchProxy.Create<IHospitalContext, NoHospital>()).BuildAsync(key, parameters);
        return label => Convert.ToDecimal(report!.Metrics.Single(m => m.Label == label).Value);
    }

    [Fact]
    public async Task An_unpaid_pharmacy_bill_is_outstanding_in_the_financial_report()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-3);
        db.Bills.Add(new Bill { PatientId = 1, BillNumber = "B1", BillDate = day, TotalAmount = 100, PaidAmount = 40 });
        db.PharmacyBills.Add(new PharmacyBill { PatientId = 1, BillNumber = "P1", BillDate = day, TotalAmount = 30, PaidAmount = 10 });
        await db.SaveChangesAsync();

        var Figure = await FiguresAsync(db, "R42", new ReportParameters { StartDate = day, EndDate = day });
        Assert.Equal(130, Figure("Billed"));
        Assert.Equal(80, Figure("Outstanding"));
    }

    [Fact]
    public async Task A_bed_that_changes_its_patient_on_a_day_counts_once()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-40);
        db.Wards.Add(new Ward { Id = 1, Name = "Synthetic ward" });
        db.Beds.AddRange(new Bed { Id = 1, WardId = 1, BedNumber = "1", IsActive = true }, new Bed { Id = 2, WardId = 1, BedNumber = "2", IsActive = false });
        // Every day at noon one patient leaves the only bed and the next one takes it. The closed bed has an old stay.
        for (var i = 0; i < 45; i++)
            db.IPDAdmissions.Add(new IPDAdmission { PatientId = i + 1, DoctorId = 1, BedId = 1, AdmissionDate = day.AddDays(-i).AddHours(12), DischargeDate = day.AddDays(1 - i).AddHours(12), Status = "Discharged" });
        db.IPDAdmissions.Add(new IPDAdmission { PatientId = 99, DoctorId = 1, BedId = 2, AdmissionDate = day.AddDays(-60), DischargeDate = day.AddDays(2), Status = "Discharged" });
        await db.SaveChangesAsync();

        var Figure = await FiguresAsync(db, "R43", new ReportParameters { Date = day });
        Assert.Equal(1, Figure("Beds"));
        Assert.Equal(1, Figure("Occupied"));
        Assert.Equal(100, Figure("30-day average"));
    }
}
