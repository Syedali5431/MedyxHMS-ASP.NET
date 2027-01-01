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

    private static async Task<ReportDocument> ReportAsync(ApplicationDbContext db, string key, ReportParameters parameters) =>
        (await new ReportEngine(db, DispatchProxy.Create<IExportService, NoHospital>(), DispatchProxy.Create<IHospitalContext, NoHospital>()).BuildAsync(key, parameters))!;

    private static decimal Figure(ReportDocument report, string label) => Convert.ToDecimal(report.Metrics.Single(m => m.Label == label).Value);

    private static async Task<Func<string, decimal>> FiguresAsync(ApplicationDbContext db, string key, ReportParameters parameters)
    {
        var report = await ReportAsync(db, key, parameters);
        return label => Figure(report, label);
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
    public async Task Without_a_date_a_report_shows_every_record_and_one_date_leaves_the_other_side_open()
    {
        await using var db = NewDb();
        foreach (var (number, day) in new[] { ("B1", new DateTime(2019, 3, 4)), ("B2", new DateTime(2021, 5, 6)), ("B3", DateTime.Today.AddDays(40)) })
            db.Bills.Add(new Bill { PatientId = 1, BillNumber = number, BillDate = day, TotalAmount = 100 });
        await db.SaveChangesAsync();
        async Task<(decimal, string)> BilledAsync(ReportParameters p) { var r = await ReportAsync(db, "R42", p); return (Figure(r, "Billed"), r.PeriodText); }

        Assert.Equal((300, "All dates"), await BilledAsync(new ReportParameters()));
        Assert.Equal((200, "From 06-May-2021"), await BilledAsync(new ReportParameters { StartDate = new DateTime(2021, 5, 6) }));
        Assert.Equal((200, "Up to 06-May-2021"), await BilledAsync(new ReportParameters { EndDate = new DateTime(2021, 5, 6) }));
        // The months begin with the first record, not with the first possible day.
        var months = (await ReportAsync(db, "R42", new ReportParameters())).Sections.Single(s => s.Title == "By month");
        Assert.Equal("Mar 2019", months.Rows[0][0]);
        Assert.Equal(300m, months.TotalFor(1));
    }

    [Fact]
    public async Task Without_a_month_the_salaries_of_all_months_say_which_month_they_are()
    {
        await using var db = NewDb();
        db.Staff.Add(new Staff { Id = "s1", EmployeeId = "E1", FirstName = "Synthetic", LastName = "Person" });
        foreach (var month in new[] { 1, 2 }) db.PayrollRecords.Add(new PayrollRecord { StaffId = "s1", PayrollMonth = new DateTime(2026, month, 1), BasicSalary = 10, NetSalary = 10, Status = "Paid" });
        await db.SaveChangesAsync();

        var all = await ReportAsync(db, "R28", new ReportParameters());
        Assert.Equal(1, Figure(all, "Employees"));
        Assert.Equal(20, Figure(all, "Net pay"));
        Assert.Equal(new[] { "Jan 2026", "Feb 2026" }, all.Sections[0].Rows.Select(r => (string)r[0]!));
        Assert.Equal(all.Sections[0].Columns.Count, all.Sections[0].Rows[0].Length);
        Assert.Equal(20m, all.Sections[0].TotalFor(8));
        var one = await ReportAsync(db, "R28", new ReportParameters { Month = new DateTime(2026, 2, 1) });
        Assert.Equal("Employee ID", one.Sections[0].Columns[0].Header);
        Assert.Single(one.Sections[0].Rows);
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

    [Fact]
    public async Task A_long_sign_in_log_counts_every_record_and_says_that_it_lists_the_latest_only()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-3);
        for (var i = 0; i < 5010; i++) db.AuditLogs.Add(new AuditLog { Action = "LOGIN_SUCCESS", Timestamp = day.AddSeconds(i) });
        foreach (var action in new[] { "MFA_LOGIN_FAILED", "LOGIN_REFUSED_INACTIVE", "LOGOUT_MOBILE" }) db.AuditLogs.Add(new AuditLog { Action = action, Timestamp = day.AddHours(20) });
        await db.SaveChangesAsync();

        var report = await ReportAsync(db, "R31", new ReportParameters { StartDate = day, EndDate = day });
        Assert.Equal(5010, Figure(report, "Sign-ins"));
        Assert.Equal(2, Figure(report, "Failed sign-ins"));
        Assert.Equal(5000, report.Sections[0].Rows.Count);
        Assert.Contains(report.Notes, n => n.Contains("latest 5,000 of 5,013"));
        Assert.DoesNotContain(report.Sections[0].Rows, r => ((string)r[3]!).Contains('_'));
    }

    [Fact]
    public async Task A_long_message_log_counts_every_message()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-3);
        for (var i = 0; i < 5001; i++) db.NotificationDeliveryLogs.Add(new NotificationDeliveryLog { Channel = "Email", Status = i == 0 ? "Failed" : "Sent", CreatedAt = day.AddSeconds(i) });
        await db.SaveChangesAsync();

        var report = await ReportAsync(db, "R33", new ReportParameters { StartDate = day, EndDate = day });
        Assert.Equal(5001, Figure(report, "Messages"));
        Assert.Equal(1, Figure(report, "Failed"));
        Assert.Contains(report.Notes, n => n.Contains("latest 5,000 of 5,001"));
    }

    [Fact]
    public async Task Both_spellings_of_half_a_day_count_in_the_attendance_rate()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-3);
        db.Staff.Add(new Staff { Id = "s1", EmployeeId = "E1", FirstName = "Synthetic", LastName = "Person" });
        db.StaffAttendances.AddRange(new StaffAttendance { StaffId = "s1", AttendanceDate = day, Status = "HalfDay" }, new StaffAttendance { StaffId = "s1", AttendanceDate = day.AddDays(1), Status = "Half Day" });
        await db.SaveChangesAsync();

        var report = await ReportAsync(db, "R30", new ReportParameters { StartDate = day, EndDate = day.AddDays(1) });
        Assert.Equal(50, Figure(report, "Attendance rate"));
        Assert.Equal(50m, report.Sections[0].Rows.Single()[8]);
    }

    [Fact]
    public async Task The_work_of_a_closed_department_stays_in_the_department_report()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-3);
        db.Departments.AddRange(new Department { Id = 1, Name = "Open", IsActive = true }, new Department { Id = 2, Name = "Shut", IsActive = false }, new Department { Id = 3, Name = "Forgotten", IsActive = false });
        db.Doctors.Add(new Doctor { Id = 1, DepartmentId = 2, IsActive = true });
        db.OPDVisits.Add(new OPDVisit { PatientId = 1, DoctorId = 1, VisitDate = day, ConsultationFee = 70 });
        await db.SaveChangesAsync();

        var report = await ReportAsync(db, "R41", new ReportParameters { StartDate = day, EndDate = day });
        Assert.Equal(new[] { "Open", "Shut (closed)" }, report.Sections[0].Rows.Select(r => (string)r[0]!));
        Assert.Equal(Figure(report, "Consultation fees"), report.Sections[0].TotalFor(6));
        Assert.Equal(1, Figure(report, "Departments"));
    }

    [Fact]
    public async Task A_past_day_shows_the_ward_a_patient_lay_in_before_the_transfer()
    {
        await using var db = NewDb();
        var day = DateTime.Today.AddDays(-10);
        db.Wards.AddRange(new Ward { Id = 1, Name = "A" }, new Ward { Id = 2, Name = "B" });
        db.Beds.AddRange(new Bed { Id = 1, WardId = 1, BedNumber = "1", IsActive = true }, new Bed { Id = 2, WardId = 2, BedNumber = "2", IsActive = true });
        db.IPDAdmissions.Add(new IPDAdmission { PatientId = 1, DoctorId = 1, BedId = 2, AdmissionDate = day.AddHours(9), DischargeDate = day.AddDays(2).AddHours(9), Status = "Discharged" });
        db.BedEvents.AddRange(new BedEvent { BedId = 1, PatientId = 1, EventType = "Occupied", OccurredAt = day.AddHours(9) }, new BedEvent { BedId = 2, PatientId = 1, EventType = "Occupied", OccurredAt = day.AddDays(1).AddHours(9) });
        await db.SaveChangesAsync();

        async Task<string> OccupiedWardAsync(DateTime on) => string.Join(",", (await ReportAsync(db, "R43", new ReportParameters { Date = on })).Sections[0].Rows.Where(r => (int)r[2]! > 0).Select(r => (string)r[0]!));
        Assert.Equal("A", await OccupiedWardAsync(day));
        Assert.Equal("B", await OccupiedWardAsync(day.AddDays(1)));
        Assert.Equal("", await OccupiedWardAsync(day.AddDays(3)));
    }
}
