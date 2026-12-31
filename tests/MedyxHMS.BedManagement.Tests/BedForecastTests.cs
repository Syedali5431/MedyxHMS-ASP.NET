using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: Free beds of the coming days: who counts, when, and that nobody is counted twice.
public class BedForecastTests
{
    private static async Task<ClinicalException> Refused(Func<Task> work) => await Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static DateTime Day(int n) => DateTime.Today.AddDays(n);

    /// <summary>A ward with five beds: patient 1 in bed 1, bed 5 in repair.</summary>
    private static World Ward()
    {
        var w = new World("Nurse");
        for (var i = 2; i <= 4; i++) w.Db.Patients.Add(new Patient { Id = i, PatientId = "P-" + i, FirstName = "Synthetic", LastName = "N" + i, Email = i + "@test.local", Phone = "0", Gender = "Other", IsActive = true });
        w.Db.Doctors.Add(new Doctor { Id = 1, FirstName = "Test", LastName = "Doctor", IsActive = true });
        w.Db.Wards.Add(new Ward { Id = 1, Name = "Ward A", IsActive = true });
        for (var i = 1; i <= 5; i++) w.Db.Beds.Add(new Bed { Id = i, BedNumber = "A" + i, WardId = 1, IsActive = true, Status = i == 1 ? "Occupied" : i == 5 ? "Maintenance" : "Available" });
        w.Db.IPDAdmissions.Add(new IPDAdmission { Id = 1, PatientId = 1, DoctorId = 1, BedId = 1, Status = "Admitted", AdmissionDate = Day(-2) });
        w.Db.SaveChanges();
        return w;
    }

    private static async Task<int[]> Free(World w, int days = 5) => (await w.Forecast.ForecastAsync(days)).Wards.Single().Days.Select(d => d.Free).ToArray();

    [Fact]
    public async Task WithoutADay_ThePatientStays()
    {
        var w = Ward();
        Assert.Equal(new[] { 3, 3, 3, 3, 3 }, await Free(w));
        var ward = (await w.Forecast.ForecastAsync(5)).Wards.Single();
        Assert.Equal((1, 1, 0), (ward.OutOfUse, ward.WithoutDate, ward.Late));
    }

    [Fact]
    public async Task TheBedIsFree_OnTheEveningOfTheExpectedDay()
    {
        var w = Ward();
        await w.Forecast.SetExpectedAsync(1, Day(2), "Transport");
        Assert.Equal(new[] { 3, 3, 4, 4, 4 }, await Free(w));
        await w.Forecast.SetExpectedAsync(1, Day(3), null);
        Assert.Equal(new[] { 3, 3, 3, 4, 4 }, await Free(w));
        Assert.Equal((2, 1), (w.Db.DischargeEstimates.Count(), w.Db.DischargeEstimates.Count(e => e.IsCurrent)));
    }

    [Fact]
    public async Task ADayThatHasPassed_FreesNothing()
    {
        var w = Ward();
        w.Db.DischargeEstimates.Add(new DischargeEstimate { IPDAdmissionId = 1, ExpectedOn = Day(-1) });
        await w.Db.SaveChangesAsync();
        Assert.Equal(new[] { 3, 3, 3, 3, 3 }, await Free(w));
        Assert.Equal(1, (await w.Forecast.ForecastAsync(5)).Wards.Single().Late);
    }

    [Fact]
    public async Task PlannedPatients_TakeABedForTheirNights()
    {
        var w = Ward();
        await w.Forecast.PlanAsync(new PlannedAdmissionInput { PatientId = 2, WardId = 1, PlannedFor = Day(1), ExpectedNights = 2, Reason = "Operation" });
        Assert.Equal(new[] { 3, 2, 2, 3, 3 }, await Free(w));
        await w.Forecast.ClosePlanAsync(1, false, "Postponed");
        Assert.Equal(new[] { 3, 3, 3, 3, 3 }, await Free(w));
    }

    [Fact]
    public async Task SomebodyInABed_IsNotCountedAgainAsPlanned()
    {
        var w = Ward();
        await w.Forecast.PlanAsync(new PlannedAdmissionInput { PatientId = 1, WardId = 1, PlannedFor = Day(1), ExpectedNights = 2, Reason = "Operation" });
        Assert.Equal(new[] { 3, 3, 3, 3, 3 }, await Free(w));
    }

    [Fact]
    public async Task AReservation_CountsToday_AndOnceWithThePlanOfTheSamePatient()
    {
        var w = Ward();
        w.Db.BedReservations.Add(new BedReservation { BedId = 2, PatientId = 2, Status = "Active", ReservedUntil = DateTime.Now.AddHours(4), Reason = "Test" });
        await w.Db.SaveChangesAsync();
        Assert.Equal(new[] { 2, 3, 3, 3, 3 }, await Free(w));
        await w.Forecast.PlanAsync(new PlannedAdmissionInput { PatientId = 2, WardId = 1, PlannedFor = Day(0), ExpectedNights = 1, Reason = "Operation" });
        Assert.Equal(new[] { 2, 3, 3, 3, 3 }, await Free(w));
    }

    [Fact]
    public async Task ABedInUseWithoutAnAdmission_StaysInUse()
    {
        var w = Ward();
        w.Db.Beds.Find(3)!.Status = "Occupied";
        await w.Db.SaveChangesAsync();
        Assert.Equal(new[] { 2, 2, 2, 2, 2 }, await Free(w));
    }

    [Fact]
    public async Task MoreArrivalsThanBeds_AreShownAsTooFew()
    {
        var w = Ward();
        w.Db.Beds.Where(b => b.Id >= 3).ToList().ForEach(b => b.Status = "Blocked");
        await w.Db.SaveChangesAsync();
        for (var i = 2; i <= 3; i++) await w.Forecast.PlanAsync(new PlannedAdmissionInput { PatientId = i, WardId = 1, PlannedFor = Day(1), ExpectedNights = 9, Reason = "Operation" });
        Assert.Equal(new[] { 1, -1, -1, -1, -1 }, await Free(w));
    }

    [Fact]
    public async Task WrongEntries_AreRefused()
    {
        var w = Ward();
        PlannedAdmissionInput Plan(int patient = 2, int ward = 1, int day = 1, int nights = 1, string reason = "x") => new() { PatientId = patient, WardId = ward, PlannedFor = Day(day), ExpectedNights = nights, Reason = reason };
        await Refused(() => w.Forecast.SetExpectedAsync(1, Day(-1), null));
        await Refused(() => w.Forecast.SetExpectedAsync(1, null, null));
        await Refused(() => w.Forecast.SetExpectedAsync(99, Day(1), null));
        await Refused(() => w.Forecast.PlanAsync(Plan(patient: 99)));
        await Refused(() => w.Forecast.PlanAsync(Plan(ward: 99)));
        await Refused(() => w.Forecast.PlanAsync(Plan(day: -1)));
        await Refused(() => w.Forecast.PlanAsync(Plan(nights: 0)));
        await Refused(() => w.Forecast.PlanAsync(Plan(reason: " ")));
        await w.Forecast.PlanAsync(Plan());
        await Refused(() => w.Forecast.PlanAsync(Plan()));
        Assert.Contains("Admit the patient first", (await Refused(() => w.Forecast.ClosePlanAsync(1, true, null))).Message);
        await Refused(() => w.Forecast.ClosePlanAsync(1, false, ""));
        await Refused(() => w.Act("Receptionist").Forecast.PlanAsync(Plan(patient: 3)));
        w.Act("Nurse").Db.IPDAdmissions.Find(1)!.Status = "Discharged";
        await w.Db.SaveChangesAsync();
        await Refused(() => w.Forecast.SetExpectedAsync(1, Day(1), null));
    }
}
