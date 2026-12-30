using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Home medicines are compared with the hospital orders, nothing is left out, and the discharge does what was decided.</summary>
public class MedicineReconciliationTests
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly Patient _patient;
    private readonly IPDAdmission _stay;
    private readonly Ward _icu;

    public MedicineReconciliationTests()
    {
        var ward = new Ward { Name = "Ward A", IsActive = true }; _icu = new Ward { Name = "Intensive care", IsActive = true };
        _patient = new Patient { PatientId = "P1", FirstName = "Test", LastName = "Person", Gender = "Female", DateOfBirth = new(1950, 1, 1), IsActive = true };
        var doctor = new Doctor { FirstName = "D", LastName = "R", Email = "Doctor@test.local", IsActive = true };
        _db.AddRange(ward, _icu, _patient, doctor); _db.SaveChanges();
        var bed = new Bed { WardId = ward.Id, BedNumber = "1", Status = "Occupied", PatientId = _patient.Id, IsActive = true }; _db.Add(bed); _db.SaveChanges();
        _stay = new IPDAdmission { PatientId = _patient.Id, DoctorId = doctor.Id, BedId = bed.Id, Status = "Admitted", AdmissionDate = DateTime.Now.AddDays(-2) }; _db.Add(_stay); _db.SaveChanges();
    }

    private MedicineReconciliationService As(string role = "Doctor")
    {
        _db.ChangeTracker.Clear();
        var store = new ClinicalStore(_db, new ClinicalSafetyTests.Person(role), ClinicalSafetyTests.Silent.Of<IAuditService>(), ClinicalSafetyTests.Silent.Of<ISystemNotificationService>());
        var support = new DecisionSupportService(store);
        return new MedicineReconciliationService(store, new ChartService(store, support), support);
    }

    private Task Home(string name, string dose = "500 mg", string frequency = "twice a day", string route = "Oral") => As("Nurse").AddHomeAsync(_patient.Id, name, dose, route, frequency, "", "", "Patient");

    private MedicationOrder Order(string name, string dose = "500 mg", string frequency = "twice a day", string status = MedicationOrder.Active, string generic = "")
    {
        var o = new MedicationOrder { PatientId = _patient.Id, MedicineName = name, GenericName = generic, Dose = dose, Route = "Oral", Frequency = frequency, ScheduleTimes = "08:00,20:00", Status = status };
        _db.Add(o); _db.SaveChanges();
        _db.Add(new ClinicalOrder { PatientId = _patient.Id, OrderNumber = "O" + o.Id, OrderType = ClinicalOrder.Medication, MedicationOrderId = o.Id, Status = status == MedicationOrder.Pending ? ClinicalOrder.AwaitingAuthorisation : ClinicalOrder.Authorised }); _db.SaveChanges();
        return o;
    }

    /// <summary>Decides by name: "Metformin=Stop:reason". For a change: "Metformin=Change:reason:dose:how often".</summary>
    private async Task<ComparisonInput> Input(string stage, params string[] decisions)
    {
        var c = await As().CompareAsync(_stay.Id, stage);
        var input = new ComparisonInput { AdmissionId = _stay.Id, Stage = stage, Basis = c.Basis, CheckedWith = "Patient" };
        foreach (var d in decisions)
        {
            var (name, rest) = (d.Split('=')[0], d.Split('=')[1].Split(':'));
            input.Decisions.Add(new() { Key = c.Rows.Single(r => r.Name.StartsWith(name)).Key, Decision = rest[0], Reason = rest.ElementAtOrDefault(1), Dose = rest.ElementAtOrDefault(2), Route = "Oral", Frequency = rest.ElementAtOrDefault(3) });
        }
        return input;
    }
    private async Task<MedicineReconciliation> Done(string stage, params string[] decisions) => await As().CompleteAsync(await Input(stage, decisions));
    private static async Task Refused(string part, Func<Task> work) => Assert.Contains(part, (await Assert.ThrowsAsync<ClinicalException>(work)).Message);
    private Task<bool> Leave() { _db.ChangeTracker.Clear(); return new IPDService(_db).DischargePatientAsync(_stay.Id, DateTime.Now); }
    private List<HomeMedicine> List() => _db.HomeMedicines.AsNoTracking().Where(h => h.Status == HomeMedicine.Taken || h.Status == HomeMedicine.Paused).OrderBy(h => h.MedicineName).ToList();
    private async Task<StayMedicines> State() => (await As().OpenStaysAsync(_patient.Id)).Single();

    // ── The same medicine? ──
    [Theory]
    [InlineData("Metformin 500 mg tablets", "", "METFORMIN 1000mg", "", true)]
    [InlineData("Glucophage", "Metformin", "Metformin 500mg", "", true)]
    [InlineData("Panadol 500mg", "Paracetamol", "Calpol", "Paracetamol", true)]
    [InlineData("Amoxicillin 500mg", "", "Amoxicillin/Clavulanic acid 625mg", "", false)] // a combination is another medicine
    [InlineData("Vitamin B12", "", "Vitamin D3", "", false)]
    [InlineData("Metoprolol tartrate 50 mg", "", "Metoprolol succinate 50 mg", "", false)]
    [InlineData("Glycomet 500", "Metformin HCl", "metformin 850 mg", "", true)]              // the salt is named on one side only
    [InlineData("Metoprolol", "", "Metoprolol succinate 50 mg", "", true)]
    [InlineData("Calcium", "", "Calcium sodium", "", false)]                               // minerals: the salt is the medicine
    [InlineData("Potassium chloride", "", "Sodium chloride", "", false)]
    [InlineData("500 mg", "", "500 mg", "", false)]                                        // nothing left of the name
    public void SameMedicine_KnowsNamesAndSubstances(string a, string genericA, string b, string genericB, bool same) =>
        Assert.Equal(same, MedicineReconciliationService.SameMedicine(null, a, genericA, null, b, genericB));

    // ── Home list ──
    [Fact]
    public async Task HomeList_TakesTheSubstanceFromThePharmacy_AndRefusesTheSameTwice()
    {
        _db.Medicines.Add(new Medicine { Name = "Glucophage", Strength = "500mg", GenericName = "Metformin", IsActive = true, Category = "", Manufacturer = "", BatchNumber = "" }); _db.SaveChanges();
        await Home("glucophage 500 mg");
        Assert.Equal("Metformin", List().Single().GenericName);
        await Refused("on the list already", () => Home("Metformin 850 mg"));
        await Refused("Only a doctor, a nurse or a pharmacist", () => As("Receptionist").AddHomeAsync(_patient.Id, "Aspirin", "", "", "", "", "", "Patient"));
        await Refused("is needed", () => Home("  "));
    }

    [Fact]
    public async Task HomeList_WarnsAboutAnAllergy()
    {
        _db.PatientAllergies.Add(new PatientAllergy { PatientId = _patient.Id, Substance = "Penicillin", Severity = "Severe", Status = "Active" }); _db.SaveChanges();
        Assert.Contains(await As("Pharmacist").AddHomeAsync(_patient.Id, "Penicillin V", "", "", "", "", "", "Patient"), f => f.AlertType == "Allergy");
    }

    [Fact]
    public async Task HomeList_ChangesNeedAReason_AndClosedEntriesStayClosed()
    {
        await Home("Metformin"); var id = List().Single().Id;
        await Refused("reason", () => As().UpdateHomeAsync(id, "1 g", "Oral", "once", "", ""));
        await As().UpdateHomeAsync(id, "1 g", "Oral", "once", "", "Pack seen");
        Assert.Equal("1 g", List().Single().Dose);
        await As().EndHomeAsync(id, true, "Other patient");
        Assert.Empty(List());
        await Refused("closed already", () => As().UpdateHomeAsync(id, "2 g", "Oral", "once", "", "x"));
    }

    // ── Admission ──
    [Fact]
    public async Task Admission_NeedsADecisionForEveryMedicine()
    {
        await Home("Metformin"); await Home("Ramipril"); Order("Metformin 1000mg", "1000 mg");
        var rows = (await As().CompareAsync(_stay.Id, "Admission")).Rows;
        Assert.Equal(2, rows.Count); Assert.NotNull(rows.Single(r => r.Name == "Metformin").Order); Assert.Null(rows.Single(r => r.Name == "Ramipril").Order);
        await Refused("Decide about Ramipril", () => Done("Admission", "Metformin=Continue"));
        await Refused("Enter a reason", () => Done("Admission", "Metformin=Continue", "Ramipril=Pause"));
        await Refused("new dose", () => Done("Admission", "Metformin=Change:kidney", "Ramipril=Continue"));
        Assert.Empty(_db.MedicineReconciliations);
        var done = await Done("Admission", "Metformin=Change:sugar high:1000 mg:twice a day", "Ramipril=Continue");
        var state = await As().OrderStateAsync(_db.MedicineReconciliations.AsNoTracking().Include(r => r.Decisions).ThenInclude(d => d.HomeMedicine).Single());
        Assert.Equal("Ordered", state[done.Decisions.Single(d => d.MedicineName == "Metformin").Id]);
        Assert.Equal("Not ordered", state[done.Decisions.Single(d => d.MedicineName == "Ramipril").Id]);
        Assert.Equal(2, List().Count); // the home list changes at discharge only
    }

    [Fact]
    public async Task Admission_AnEmptyListMustBeConfirmed()
    {
        var input = await Input("Admission");
        await Refused("home list is empty", () => As().CompleteAsync(input));
        input.NoHomeMedicines = true; input.CheckedWith = null;
        await Refused("Checked with", () => As().CompleteAsync(input));
        input.CheckedWith = "Family or carer";
        Assert.True((await As().CompleteAsync(input)).NoHomeMedicines);
        Assert.Null((await State()).NextStage);
    }

    [Fact]
    public async Task OnlyADoctorDecides()
    {
        await Home("Metformin"); var input = await Input("Admission", "Metformin=Continue");
        foreach (var role in new[] { "Nurse", "Pharmacist", "Admin" }) await Refused("Only a doctor", () => As(role).CompleteAsync(input));
    }

    [Fact]
    public async Task AllergyNeedsAReason_AlsoWhenTheMedicineGoesOn()
    {
        _db.PatientAllergies.Add(new PatientAllergy { PatientId = _patient.Id, Substance = "Penicillin", Severity = "Severe", Status = "Active" }); _db.SaveChanges();
        await Home("Penicillin V");
        await Refused("allergy to Penicillin", () => Done("Admission", "Penicillin=Continue"));
        await Done("Admission", "Penicillin=Continue:tolerated for years");
    }

    [Fact]
    public async Task ChangesInBetween_AreNoticed()
    {
        await Home("Metformin"); var input = await Input("Admission", "Metformin=Continue");
        Order("Warfarin");
        await Refused("changed by somebody else", () => As().CompleteAsync(input));
        input = await Input("Admission", "Metformin=Continue", "Warfarin=Continue");
        await As().UpdateHomeAsync(List().Single().Id, "850 mg", "Oral", "once", "", "Pack seen");
        await Refused("changed by somebody else", () => As().CompleteAsync(input));
        input = await Input("Admission", "Metformin=Continue", "Warfarin=Continue");
        await As().CompleteAsync(input);
        await Refused("changed by somebody else", () => As().CompleteAsync(input)); // sent twice
        Assert.Equal(1, _db.MedicineReconciliations.Count());
    }

    [Theory]
    [InlineData(MedicationOrder.Active, ClinicalOrder.Completed)]
    [InlineData(MedicationOrder.Pending, ClinicalOrder.Cancelled)]
    public async Task StopAndPause_EndTheHospitalOrder(string before, string parent)
    {
        await Home("Metformin"); var o = Order("Metformin", status: before);
        await Done("Admission", "Metformin=Pause:contrast medium");
        var now = _db.MedicationOrders.AsNoTracking().Single(x => x.Id == o.Id);
        Assert.Equal(MedicationOrder.Stopped, now.Status); Assert.Contains("contrast medium", now.StopReason);
        Assert.Equal(parent, _db.ClinicalOrders.AsNoTracking().Single().Status);
    }

    // ── Transfer and reminder ──
    [Fact]
    public async Task AnotherWard_AsksAgain()
    {
        await Home("Metformin"); Assert.Equal("Admission", (await State()).NextStage);
        await Done("Admission", "Metformin=Continue"); Assert.Null((await State()).NextStage);
        _db.ChangeTracker.Clear(); var bed = new Bed { WardId = _icu.Id, BedNumber = "I1", Status = "Occupied", IsActive = true }; _db.Add(bed); _db.SaveChanges();
        _db.IPDAdmissions.Single().BedId = bed.Id; _db.SaveChanges();
        Assert.True((await State()).TransferDue);
        await Done("Transfer", "Metformin=Continue"); Assert.Null((await State()).NextStage);
        await Home("Aspirin"); Assert.True((await State()).NewEntries);
    }

    [Fact]
    public async Task Reminder_ComesOnce_AndTheComparisonAnswersIt()
    {
        Assert.Equal(1, await As().RemindAsync()); Assert.Equal(0, await As().RemindAsync());
        await Home("Metformin"); await Done("Admission", "Metformin=Continue");
        Assert.Equal(ClinicalAlert.Acknowledged, _db.ClinicalAlerts.AsNoTracking().Single().Status);
    }

    [Theory]
    [InlineData(5, "24")]    // not yet
    [InlineData(48, "0")]    // switched off
    [InlineData(2000, "24")] // long before the update
    public async Task Reminder_StaysSilent(int hoursAgo, string setting)
    {
        _db.Settings.Add(new Setting { Key = "Clinical:ReconciliationHours", Value = setting, Type = "int", Category = "Clinical", Description = "", ModifiedBy = "" });
        _db.IPDAdmissions.Single().AdmissionDate = DateTime.Now.AddHours(-hoursAgo); _db.SaveChanges();
        Assert.Equal(0, await As().RemindAsync());
    }

    // ── Discharge ──
    [Fact]
    public async Task Discharge_MakesTheHomeListWhatWasDecided_AndEndsTheOrders()
    {
        await Home("Metformin"); await Home("Ramipril", "5 mg", "once a day"); await Home("Aspirin", "100 mg", "once a day"); await Home("Simvastatin", "20 mg", "at night");
        Order("Metformin", "1000 mg"); Order("Amoxicillin", "500 mg", "three times a day"); Order("Ceftriaxone", "1 g", "once a day");
        var done = await Done("Discharge", "Metformin=Change:sugar high:1000 mg:twice a day", "Ramipril=Continue", "Aspirin=Pause:until the check", "Simvastatin=Stop:muscle pain", "Amoxicillin=Continue", "Ceftriaxone=Stop");
        Assert.Equal(4, List().Count); Assert.Equal(3, _db.MedicationOrders.Count(o => o.Status == MedicationOrder.Active)); // nothing happens before the patient leaves
        Assert.True((await State()).DischargeReady);
        Assert.True(await Leave());

        var list = List();
        Assert.Equal(new[] { "Amoxicillin", "Aspirin", "Metformin", "Ramipril" }, list.Select(h => h.MedicineName));
        Assert.Equal("1000 mg", list.Single(h => h.MedicineName == "Metformin").Dose);
        Assert.Equal(HomeMedicine.Paused, list.Single(h => h.MedicineName == "Aspirin").Status);
        Assert.Equal("Discharge", list.Single(h => h.MedicineName == "Amoxicillin").Source);
        Assert.Contains("muscle pain", _db.HomeMedicines.Single(h => h.MedicineName == "Simvastatin").StatusReason);
        Assert.All(_db.MedicationOrders.AsNoTracking(), o => Assert.Equal(MedicationOrder.Stopped, o.Status));

        var report = MedicineReconciliationService.ForReport(done);
        Assert.Equal(new[] { "NEW", "CHANGED", "Unchanged", "PAUSED", "STOPPED" }, report.Select(r => r.Status));
        Assert.DoesNotContain(report, r => r.Name == "Ceftriaxone"); // only used in the hospital
        Assert.Contains("Before: 500 mg", report.Single(r => r.Name == "Metformin").Note);
        await Refused("not in the hospital any more", () => As().CompareAsync(_stay.Id, "Discharge"));
    }

    [Fact]
    public async Task Discharge_ASecondDecisionReplacesTheFirst()
    {
        await Home("Metformin"); await Done("Discharge", "Metformin=Stop:mistake");
        Assert.Equal(2, (await Done("Discharge", "Metformin=Continue")).Version);
        await Leave(); Assert.Equal(HomeMedicine.Taken, List().Single().Status);
    }

    [Fact]
    public async Task Discharge_IsNotReadyAfterANewOrder()
    {
        await Home("Metformin"); await Done("Discharge", "Metformin=Continue"); Order("Warfarin");
        Assert.False((await State()).DischargeReady);
    }

    [Fact]
    public async Task Discharge_WithoutADecision_LeavesTheHomeListAlone_ButEndsTheOrders()
    {
        await Home("Metformin"); Order("Warfarin");
        await Leave();
        Assert.Equal(HomeMedicine.Taken, List().Single().Status);
        Assert.Equal("Discharged from the hospital", _db.MedicationOrders.Single().StopReason);
    }

    [Fact]
    public async Task MedicineRound_LeavesOutOrdersOfAnEndedStay_AlsoOldOnes()
    {
        var o = Order("Warfarin"); o.EncounterType = EncounterTypes.Ipd; o.EncounterId = _stay.Id; o.StartAt = DateTime.Now.AddDays(-1); _db.SaveChanges();
        async Task<int> Round()
        {
            _db.ChangeTracker.Clear();
            var store = new ClinicalStore(_db, new ClinicalSafetyTests.Person("Nurse"), ClinicalSafetyTests.Silent.Of<IAuditService>(), ClinicalSafetyTests.Silent.Of<ISystemNotificationService>()); var support = new DecisionSupportService(store);
            return (await new MedicationAdministrationService(store, new ChartService(store, support), support, null!).DueListAsync(null, 24)).Count;
        }
        Assert.NotEqual(0, await Round());
        _db.IPDAdmissions.Single().Status = "Discharged"; _db.SaveChanges(); // as it was left by the version before
        Assert.Equal(0, await Round());
    }

    [Fact]
    public async Task ConfidentialChart_StaysClosed()
    {
        _db.PatientRestrictions.Add(new PatientRestriction { PatientId = _patient.Id, IsActive = true, SetBy = "Somebody" }); _db.SaveChanges();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => As("Pharmacist").HomeAsync(_patient.Id));
        await Assert.ThrowsAsync<ChartRestrictedException>(() => As("Nurse").CompareAsync(_stay.Id, "Admission"));
    }
}
