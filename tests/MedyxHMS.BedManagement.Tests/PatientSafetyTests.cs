using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: Resuscitation decisions, dose limits and diets. All limits are made up for the test; they are no medical advice.
public class PatientSafetyTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static decimal? Dec(string? t) => t == null ? null : decimal.Parse(t, System.Globalization.CultureInfo.InvariantCulture);

    // ── Reading a dose ──
    [Theory]
    [InlineData("500 mg", "", "mg", "500")]
    [InlineData("0.5 g", "", "mg", "500")]
    [InlineData("0,5 g", "", "mg", "500")]
    [InlineData("1,000 mg", "", "mg", "1000")]
    [InlineData("0,125 mg", "", "mg", "0.125")]
    [InlineData("250 micrograms", "", "mg", "0.25")]
    [InlineData("10 IU", "", "units", "10")]
    [InlineData("1 tablet", "500 mg", "mg", "500")]
    [InlineData("1-2 tablets", "500 mg", "mg", "1000")]
    [InlineData("2 to 1 tablets", "500 mg", "mg", "1000")]
    [InlineData("2 capsules", "250mg/capsule", "mg", "500")]
    [InlineData("5 mL", "250 mg/5 mL", "mg", "250")]
    [InlineData("10 ml", "50 mg/mL", "mg", "500")]
    [InlineData("10 mg/kg", "", "mg", "200")]
    [InlineData("10 mg per kg", "", "mg", "200")]
    // Not understood in full: never a number.
    [InlineData("1 tablet", "", "mg", null)]
    [InlineData("1 tablet", "250 mg/5 mL", "mg", null)]
    [InlineData("5 mL", "500 mg", "mg", null)]
    [InlineData("500", "", "mg", null)]
    [InlineData("500 mg twice", "", "mg", null)]
    [InlineData("500 mg or 1 g", "", "mg", null)]
    [InlineData("500 mg/m2", "", "mg", null)]
    [InlineData("10 units", "", "mg", null)]
    [InlineData("1.000.000 units", "", "units", null)]
    [InlineData("half a tablet", "500 mg", "mg", null)]
    [InlineData("-5 mg", "", "mg", null)]
    [InlineData("", "", "mg", null)]
    public void Doses_AreReadInFullOrNotAtAll(string dose, string strength, string unit, string? expected)
    {
        var (amount, problem) = Dosing.Read(dose, strength, "testamycin", unit, 20);
        Assert.Equal(Dec(expected), amount);
        Assert.Equal(expected == null, problem != "");
    }

    [Fact]
    public void TwoSubstances_AndAMissingWeight_AreNotCounted()
    {
        Assert.Null(Dosing.Read("1 tablet", "500 mg", "testamycin/helpacid", "mg", null).Amount);
        Assert.Null(Dosing.Read("10 mg/kg", "", "testamycin", "mg", null).Amount);
    }

    [Theory]
    [InlineData("every 6 hours", 4)]
    [InlineData("Every 4-6 hours if needed", 6)]
    [InlineData("every 5 hours", 5)]
    [InlineData("up to 4 times a day", 4)]
    [InlineData("three times daily", 3)]
    [InlineData("Twice a day", 2)]
    [InlineData("8-hourly", 3)]
    [InlineData("q6h", 4)]
    [InlineData("daily", 1)]
    [InlineData("if needed", null)]
    [InlineData("every 0 hours", null)]
    [InlineData("every 2 days", null)]
    [InlineData("99 times a day", null)]
    [InlineData("", null)]
    public void Frequencies_AreTheMostDosesOfADay(string words, int? times) => Assert.Equal(times, Dosing.TimesADay(words));

    // ── Comparing with a limit ──
    private static DoseLimit Limit(decimal? single = null, decimal? daily = null) => new() { Substance = "testamycin", Unit = "mg", MaxSingle = single, MaxDaily = daily, Source = "Synthetic", Status = DoseLimit.Approved };
    private static DoseCase Case(string dose = "500 mg", int? perDay = 2, string route = "Oral", string name = "Testamycin 250", string strength = "") => new(name, "testamycin", strength, dose, route, perDay);
    private static readonly DosePatient Adult = new(70, 90, 480);
    private static string Kinds(IEnumerable<CheckFinding> f) => string.Join(",", f.Select(x => x.AlertType + ":" + x.Severity));

    [Fact]
    public void AtTheLimit_IsAllowed_AboveItIsNot()
    {
        Assert.Empty(Dosing.Check(new[] { Limit(500, 1000) }, Case(), Adult));
        Assert.Equal("Dose:Critical", Kinds(Dosing.Check(new[] { Limit(499, 1000) }, Case(), Adult)));
        Assert.Equal("Dose:Critical", Kinds(Dosing.Check(new[] { Limit(500, 999) }, Case(), Adult)));
        Assert.Empty(Dosing.Check(Array.Empty<DoseLimit>(), Case(), Adult));
    }

    [Fact]
    public void ByWeight_TheLowerLimitCounts_AndAMissingWeightIsSaid()
    {
        var l = Limit(1000); l.MaxSinglePerKg = 10;
        Assert.Empty(Dosing.Check(new[] { l }, Case("700 mg"), Adult));
        Assert.Contains("200 mg", Assert.Single(Dosing.Check(new[] { l }, Case("300 mg"), Adult with { WeightKg = 20 })).Message);
        Assert.Equal("Dose not checked:Warning", Kinds(Dosing.Check(new[] { l }, Case("300 mg"), Adult with { WeightKg = null })));
        Assert.Equal("Dose not checked:Warning,Dose:Critical", Kinds(Dosing.Check(new[] { l }, Case("1100 mg"), Adult with { WeightKg = null })));
    }

    [Fact]
    public void WeakKidneys_AnAgeAndARoute_ChooseTheLimit()
    {
        var k = Limit(); k.KidneyBelow = 30; k.Avoid = true;
        Assert.Empty(Dosing.Check(new[] { k }, Case(), Adult with { Kidney = 30 }));
        Assert.Contains("should not be used", Assert.Single(Dosing.Check(new[] { k }, Case(), Adult with { Kidney = 29.9m })).Message);
        Assert.Equal("Dose not checked:Warning", Kinds(Dosing.Check(new[] { k }, Case(), Adult with { Kidney = null })));
        var child = Limit(100); child.UntilMonths = 216;
        Assert.Empty(Dosing.Check(new[] { child }, Case(), Adult with { AgeMonths = 216 }));
        Assert.Single(Dosing.Check(new[] { child }, Case(), Adult with { AgeMonths = 215.9 }));
        Assert.Equal("Dose not checked:Warning", Kinds(Dosing.Check(new[] { child }, Case(), Adult with { AgeMonths = null })));
        var oral = Limit(100); oral.Route = "Oral";
        Assert.Empty(Dosing.Check(new[] { oral }, Case(route: "Intravenous"), Adult));
    }

    [Fact]
    public void TheSameSubstance_InAnotherMedicine_IsAdded()
    {
        var other = Case("400 mg", 1, name: "Othername");
        Assert.Empty(Dosing.Check(new[] { Limit(daily: 1400) }, Case(), Adult, new[] { other }));
        Assert.Contains("together with Othername", Assert.Single(Dosing.Check(new[] { Limit(daily: 1399) }, Case(), Adult, new[] { other })).Message);
        Assert.Contains("could not be added", Assert.Single(Dosing.Check(new[] { Limit(daily: 1399) }, Case(), Adult, new[] { Case("a little", 1) })).Message);
        Assert.Contains("number of doses", Assert.Single(Dosing.Check(new[] { Limit(daily: 1399) }, Case(perDay: null), Adult)).Message);
    }

    // ── Governance ──
    private static DoseLimit Draft(decimal single = 500, int? replaces = null) => new() { Substance = "testamycin", Unit = "mg", MaxSingle = single, MaxDaily = 2 * single, Severity = "Critical", Source = "Synthetic list, page 1", ReplacesId = replaces };

    private static async Task<int> Approve(World w, DoseLimit draft)
    {
        var id = await w.Act("Pharmacist", "pharmacist1").Limits.ProposeAsync(draft);
        await w.Act("Doctor", "doctor9").Limits.DecideAsync(id, true, DateTime.Today.AddYears(1), null);
        return id;
    }

    [Fact]
    public async Task ALimit_NeedsASecondExpert_AndIsReplacedNotChanged()
    {
        var w = new World("Nurse");
        await Refused(() => w.Limits.ProposeAsync(Draft()));
        var id = await w.Act("Pharmacist", "pharmacist1").Limits.ProposeAsync(Draft());
        Assert.Empty(await w.Support.DoseLimitsInForceAsync());
        await Refused(() => w.Limits.DecideAsync(id, true, DateTime.Today.AddYears(1), null));
        w.Act("Admin");
        await Refused(() => w.Limits.DecideAsync(id, true, DateTime.Today.AddYears(1), null));
        w.Act("Doctor");
        await Refused(() => w.Limits.DecideAsync(id, true, null, null));
        await Refused(() => w.Limits.DecideAsync(id, true, DateTime.Today.AddYears(4), null));
        await w.Limits.DecideAsync(id, true, DateTime.Today.AddYears(1), null);
        Assert.Single(await w.Support.DoseLimitsInForceAsync());

        var twin = await w.Act("Pharmacist", "pharmacist1").Limits.ProposeAsync(Draft(600));
        await Refused(() => w.Act("Doctor").Limits.DecideAsync(twin, true, DateTime.Today.AddYears(1), null));
        Assert.Equal(500, Assert.Single(await w.Support.DoseLimitsInForceAsync()).MaxSingle);
        await Approve(w, Draft(700, id));
        Assert.Equal(700, Assert.Single(await w.Support.DoseLimitsInForceAsync()).MaxSingle);
        Assert.Equal(DoseLimit.Ended, (await w.Db.DoseLimits.FindAsync(id))!.Status);
    }

    [Fact]
    public async Task ALimitThatMakesNoSense_IsRefused()
    {
        var w = new World("Pharmacist");
        foreach (var change in new Action<DoseLimit>[] { l => l.MaxSingle = l.MaxDaily = null, l => l.MaxSingle = -1, l => l.MaxDaily = 1, l => l.Source = "", l => l.Substance = "ab", l => l.Unit = "stone", l => { l.FromMonths = 12; l.UntilMonths = 12; }, l => l.KidneyBelow = 0, l => l.MaxSingle = 0.00001m, l => l.ReplacesId = 99 })
        {
            var d = Draft(); change(d);
            await Refused(() => w.Limits.ProposeAsync(d));
        }
        Assert.Empty(w.Db.DoseLimits);
    }

    // ── Orders ──
    private static OrderRequest Medicine(string dose, string? reason = null, bool prn = false) => new() { PatientId = 1, OrderType = ClinicalOrder.Medication, MedicineId = 1, Dose = dose, Route = "Oral", Frequency = prn ? "every 6 hours" : "Twice a day", ScheduleTimes = prn ? null : "08:00,20:00", IsPrn = prn, ClinicalReason = "Synthetic", OverrideReason = reason };

    [Fact]
    public async Task AnOrderAboveTheLimit_NeedsAReason_AndTheReasonIsKept()
    {
        var w = new World("Doctor");
        await w.Orders.PlaceAsync(Medicine("600 mg"));
        w.Db.MedicationOrders.RemoveRange(w.Db.MedicationOrders); w.Db.ClinicalOrders.RemoveRange(w.Db.ClinicalOrders); w.Db.SaveChanges();
        await Approve(w, Draft());
        w.Act("Doctor");
        Assert.Contains((await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Medicine("600 mg")))).Findings, f => f.AlertType == Dosing.Exceeded);
        await w.Orders.PlaceAsync(Medicine("600 mg", "Agreed with the pharmacist"));
        Assert.Contains(w.Db.ClinicalAlerts, a => a.AlertType == Dosing.Exceeded && a.Status == ClinicalAlert.Overridden && a.AnswerNote == "Agreed with the pharmacist");
        // The same amount is not asked about again after a new weight.
        Assert.Equal(0, await w.Support.RecheckDosesAsync(1));
    }

    [Fact]
    public async Task ADoseThatCannotBeRead_IsShown_AndDoesNotStopTheOrder()
    {
        var w = new World("Doctor");
        await Approve(w, Draft());
        await w.Act("Doctor").Orders.PlaceAsync(Medicine("1 tablet"));
        Assert.Contains(w.Db.ClinicalAlerts, a => a.AlertType == Dosing.NotChecked && a.Status == ClinicalAlert.Acknowledged);
    }

    [Fact]
    public async Task ANewKidneyValue_RaisesAnAlertOnce()
    {
        var w = new World("Doctor");
        w.Order();
        var d = Draft(); (d.KidneyBelow, d.Avoid) = (30, true);
        await Approve(w, d);
        w.Db.MedicationOrders.Single().GenericName = "testamycin"; w.Db.SaveChanges();
        w.Act("Nurse");
        Assert.Equal(0, await w.Limits.AddKidneyAsync(1, 60, DateTime.Today.AddDays(-1), KidneyValue.Methods[0]));
        Assert.Equal(1, await w.Limits.AddKidneyAsync(1, 20, DateTime.Today, KidneyValue.Methods[0]));
        Assert.Equal(0, await w.Limits.AddKidneyAsync(1, 20, DateTime.Today, KidneyValue.Methods[0]));
        await Refused(() => w.Limits.AddKidneyAsync(1, 20, DateTime.Today.AddDays(1), KidneyValue.Methods[0]));
        await Refused(() => w.Act("Receptionist").Limits.AddKidneyAsync(1, 20, DateTime.Today, KidneyValue.Methods[0]));
    }

    [Fact]
    public async Task AnOldWeightOrKidneyValue_IsNotUsed()
    {
        var w = new World("Doctor");
        w.Db.Patients.Single().DateOfBirth = DateTime.Today.AddYears(-40);
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, WeightKg = 70, RecordedAt = DateTime.Now.AddDays(-181) });
        w.Db.KidneyValues.Add(new KidneyValue { PatientId = 1, Value = 20, MeasuredOn = DateTime.Today.AddDays(-91), Method = KidneyValue.Methods[0] });
        w.Db.SaveChanges();
        var d = Draft(); (d.KidneyBelow, d.Avoid) = (30, true);
        await Approve(w, d);
        await w.Act("Doctor").Orders.PlaceAsync(Medicine("100 mg"));
        Assert.Contains("no recent kidney value", w.Db.ClinicalAlerts.Single(a => a.AlertType == Dosing.NotChecked).Message);
    }

    [Fact]
    public async Task AsNeededDoses_AreAddedUpOverTheDay()
    {
        var w = new World("Doctor");
        await Approve(w, Draft(500));
        var order = w.Order(prn: true); (order.GenericName, order.Dose, order.Frequency) = ("testamycin", "500 mg", "every 6 hours"); w.Db.SaveChanges();
        w.Act("Nurse");
        ChartDoseRequest Give(string? reason = null, bool agreed = false) => new() { OrderId = order.Id, Outcome = "Given", DoseGiven = "500 mg", ManualCheck = true, Reason = reason, AboveLimitAgreed = agreed };
        foreach (var hours in new[] { 20, 10 }) w.Db.MedicationAdministrations.Add(new MedicationAdministration { MedicationOrderId = order.Id, Outcome = "Given", DoseGiven = "500 mg", AdministeredAt = DateTime.Now.AddHours(-hours) });
        w.Db.SaveChanges();
        Assert.Contains("1500 mg in 24 hours", (await Refused(() => w.Doses.ChartAsync(Give()))).Message);
        // An ordinary reason is not an agreement.
        await Refused(() => w.Doses.ChartAsync(Give("Headache")));
        await Refused(() => w.Doses.ChartAsync(Give(agreed: true)));
        await w.Doses.ChartAsync(Give("Agreed with the doctor on call", true));
        Assert.Equal(3, w.Db.MedicationAdministrations.Count());
    }

    // ── Resuscitation ──
    private static ResuscitationInput Dnr() => new() { PatientId = 1, Decision = ResuscitationDecision.DoNotAttempt, Goal = "Comfort care", Reason = "Synthetic", DiscussedWith = "Patient", ReviewOn = DateTime.Today.AddDays(7) };

    [Fact]
    public async Task ADecision_IsADoctors_AndTheNewestCounts()
    {
        var w = new World("Nurse");
        await Refused(() => w.Care.DecideAsync(Dnr()));
        w.Act("Doctor");
        foreach (var change in new Action<ResuscitationInput>[] { i => i.Reason = " ", i => i.ReviewOn = null, i => i.ReviewOn = DateTime.Today.AddDays(-1), i => i.ReviewOn = DateTime.Today.AddYears(2), i => i.Decision = "Maybe", i => i.DiscussedWith = ResuscitationDecision.NotDiscussed, i => i.Goal = "Selected treatment only" })
        {
            var i = Dnr(); change(i);
            await Refused(() => w.Care.DecideAsync(i));
        }
        await w.Care.DecideAsync(Dnr());
        await w.Care.DecideAsync(new() { PatientId = 1, Decision = ResuscitationDecision.Attempt, Goal = "Full treatment", Reason = "Recovered", DiscussedWith = "Patient" });
        var all = w.Db.ResuscitationDecisions.ToList();
        var s = CareDecisionService.Status(all, null, DateTime.Today);
        Assert.False(s.Refused || s.NeedsDoctor);
        Assert.Single(all, d => d.EndedAt != null);
        await w.Care.WithdrawAsync(s.Current!.Id, "Mistake");
        Assert.Null(CareDecisionService.Status(w.Db.ResuscitationDecisions, null, DateTime.Today).Current);
    }

    [Fact]
    public void ALateReview_AnEarlierStay_AndAConflict_AreMarked_AndStillCount()
    {
        ResuscitationDecision D(int id, string what) => new() { Id = id, Decision = what, Goal = "Comfort care", DecidedAt = DateTime.Today.AddDays(-10 + id), ReviewOn = DateTime.Today };
        Assert.False(CareDecisionService.Status(new[] { D(1, ResuscitationDecision.DoNotAttempt) }, null, DateTime.Today).NeedsDoctor);
        var late = CareDecisionService.Status(new[] { D(1, ResuscitationDecision.DoNotAttempt) }, DateTime.Today.AddDays(-2), DateTime.Today.AddDays(1));
        Assert.True(late.Refused && late.ReviewLate && late.EarlierStay);
        Assert.True(CareDecisionService.Status(new[] { D(1, ResuscitationDecision.DoNotAttempt), D(2, ResuscitationDecision.Attempt) }, null, DateTime.Today).Conflict);
    }

    [Fact]
    public async Task TheCarePlan_NamesAPersonWithAPhone()
    {
        var w = new World("Nurse");
        await Refused(() => w.Care.AddDocumentAsync(new() { PatientId = 1, Kind = AdvanceCareDocument.DecisionMaker, PersonName = "Synthetic Two" }));
        await w.Care.AddDocumentAsync(new() { PatientId = 1, Kind = AdvanceCareDocument.DecisionMaker, PersonName = "Synthetic Two", Phone = "1" });
        await Refused(() => w.Care.EndDocumentAsync(1, ""));
        await w.Care.EndDocumentAsync(1, "New person");
        Assert.NotNull(w.Db.AdvanceCareDocuments.Single().EndedAt);
    }

    // ── Diets ──
    private static World Ward(string role = "Nurse")
    {
        var w = new World(role);
        w.Db.Wards.Add(new Ward { Id = 1, Name = "Ward A", IsActive = true });
        w.Db.Beds.Add(new Bed { Id = 1, WardId = 1, BedNumber = "A1", IsActive = true });
        w.Db.Doctors.Add(new Doctor { Id = 1, FirstName = "Doc", LastName = "One", IsActive = true });
        w.Db.IPDAdmissions.Add(new IPDAdmission { Id = 1, PatientId = 1, BedId = 1, DoctorId = 1, Status = "Admitted", AdmissionDate = DateTime.Now.AddDays(-1) });
        w.Db.SaveChanges();
        return w;
    }
    private static DietInput Food(string kind = DietOrder.Normal) => new() { AdmissionId = 1, Kind = kind, Needs = new[] { "Halal", "Low salt" } };

    [Fact]
    public async Task ADiet_IsOnTheKitchenList_AndAPlannedOneWaits()
    {
        var w = Ward();
        Assert.Null(Assert.Single(await w.Diet.ListAsync()).Now);
        await w.Diet.OrderAsync(Food());
        var nil = Food(DietOrder.NilByMouth); nil.StartAt = DateTime.Now.AddHours(10);
        await Refused(() => w.Diet.OrderAsync(nil));
        nil.Notes = "Operation at 9:00";
        await w.Diet.OrderAsync(nil);
        var row = Assert.Single(await w.Diet.ListAsync(1));
        Assert.Equal("Halal, Low salt", row.Now!.SpecialNeeds);
        Assert.Equal("", Assert.Single(row.Planned).SpecialNeeds);
        Assert.Equal(DietOrder.NilByMouth, DietService.Current(w.Db.DietOrders, DateTime.Now.AddHours(11))!.Kind);
        await w.Diet.CancelAsync(row.Planned[0].Id, "Moved");
        await Refused(() => w.Diet.CancelAsync(row.Now.Id, "Too late"));
        Assert.Empty(Assert.Single(await w.Diet.ListAsync()).Planned);
        await Refused(() => w.Act("Staff").Diet.OrderAsync(Food()));
    }

    [Fact]
    public async Task FoodAllergies_MustBeConfirmed_AndNewOnesAreMarked()
    {
        var w = Ward();
        w.Db.Patients.Single().Allergies = "nuts";
        w.Db.SaveChanges();
        Assert.Contains("nuts", (await Refused(() => w.Diet.OrderAsync(Food()))).Message);
        var seen = Food(); seen.AllergiesSeen = true;
        await w.Diet.OrderAsync(seen);
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Milk", AllergyType = "Food", Status = "Active", RecordedAt = DateTime.Now.AddMinutes(1) });
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Testamycin", AllergyType = "Medication", Status = "Active" });
        w.Db.SaveChanges();
        var row = Assert.Single(await w.Diet.ListAsync());
        Assert.True(row.NewAllergy);
        Assert.Contains("Milk", row.Allergies.Text);
        Assert.DoesNotContain("Testamycin", row.Allergies.Text);
    }

    [Fact]
    public async Task WithoutAStay_ThereIsNoDiet()
    {
        var w = Ward();
        w.Db.IPDAdmissions.Single().Status = "Discharged"; w.Db.SaveChanges();
        await Refused(() => w.Diet.OrderAsync(Food()));
        Assert.Empty(await w.Diet.ListAsync());
        var bad = Food(); bad.FluidLimitMl = 5;
        w.Db.IPDAdmissions.Single().Status = "Admitted"; w.Db.SaveChanges();
        await Refused(() => w.Diet.OrderAsync(bad));
    }
}
