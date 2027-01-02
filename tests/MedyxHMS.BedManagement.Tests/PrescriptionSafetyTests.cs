using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: Prescriptions of outpatients get the checks of an order on the chart. Medicines and limits are invented; they are no medical advice.
public class PrescriptionSafetyTests
{
    private static World New(string role = "Doctor", string strength = "250 mg")
    {
        var w = new World(role);
        var m = w.Db.Medicines.Single(); (m.StockQuantity, m.Strength) = (100, strength);
        w.Db.Medicines.Add(new Medicine { Id = 2, Name = "Helpacid 10", GenericName = "helpacid", Strength = "10 mg", StockQuantity = 100, IsActive = true });
        w.Db.SaveChanges();
        return w;
    }

    private static PrescriptionRequest Ask(string dosage = "1 tablet", string frequency = "Twice daily", int medicine = 1, int days = 7) =>
        new() { PatientId = 1, MedicineId = medicine, Dosage = dosage, Frequency = frequency, Duration = days, Quantity = 10, UnitPrice = 2 };

    private static async Task<OverrideNeededException> Stopped(World w, PrescriptionRequest r)
    {
        var stock = w.Db.Medicines.AsNoTracking().Single(m => m.Id == r.MedicineId).StockQuantity;
        var (lines, bills, alerts) = (w.Db.Prescriptions.Count(), w.Db.PharmacyBills.Count(), w.Db.ClinicalAlerts.Count());
        var ex = await Assert.ThrowsAsync<OverrideNeededException>(() => w.Prescribing.PrescribeAsync(r));
        // Nothing of it remains: no line, no empty bill, no alert, no stock taken.
        Assert.Equal((lines, bills, alerts), (w.Db.Prescriptions.Count(), w.Db.PharmacyBills.Count(), w.Db.ClinicalAlerts.Count()));
        Assert.Equal(stock, w.Db.Medicines.AsNoTracking().Single(m => m.Id == r.MedicineId).StockQuantity);
        return ex;
    }

    private static PrescriptionRequest WithReason(PrescriptionRequest r, OverrideNeededException ex, string reason = "Tolerated before")
    {
        (r.OverrideReason, r.AlertsSeen) = (reason, PrescriptionSafetyService.Fingerprint(ex.Findings));
        return r;
    }

    private static void Allergy(World w, string substance = "testamycin")
    {
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = substance, AllergyType = "Medication", Severity = "Severe", Status = "Active" });
        w.Db.SaveChanges();
    }

    private static void Limit(World w, decimal? single = null, decimal? daily = null, string route = "")
    {
        w.Db.DoseLimits.Add(new DoseLimit { Substance = "testamycin", Unit = "mg", MaxSingle = single, MaxDaily = daily, Route = route, Severity = "Critical", Source = "Synthetic", Status = DoseLimit.Approved });
        w.Db.SaveChanges();
    }

    [Fact]
    public async Task WithoutAlerts_ItIsSaved_AndSaysThatThereIsNoDoseLimit()
    {
        var w = New();
        var saved = await w.Prescribing.PrescribeAsync(Ask());
        Assert.Empty(saved.Findings);
        Assert.False(saved.HasDoseLimit);
        Assert.Equal(90, w.Db.Medicines.Single(m => m.Id == 1).StockQuantity);
        Assert.Equal(20m, w.Db.PharmacyBills.Single().TotalAmount);
        Assert.Empty(w.Db.ClinicalAlerts);
    }

    [Fact]
    public async Task AnAllergy_StopsIt_UntilADoctorGivesAReason_AndTheAlertIsKept()
    {
        var w = New(); Allergy(w);
        var ex = await Stopped(w, Ask());
        Assert.Contains(ex.Findings, f => f.AlertType == "Allergy" && f.Severity == "Critical");
        await Stopped(w, WithReason(Ask(), ex, "   "));
        await Stopped(w, WithReason(Ask(), ex, new string('x', 1001)));
        var saved = await w.Prescribing.PrescribeAsync(WithReason(Ask(), ex));
        var alert = w.Db.ClinicalAlerts.Single();
        Assert.Equal((PrescriptionSafetyService.AlertSource, (int?)saved.Prescription.Id, 1, ClinicalAlert.Overridden, "Tolerated before", "Test Doctor"), (alert.SourceType, alert.SourceId, alert.PatientId, alert.Status, alert.AnswerNote, alert.AnsweredBy));
        Assert.StartsWith("Testamycin 250", alert.Message);
    }

    [Theory]
    [InlineData("Staff")]
    [InlineData("Admin")]
    [InlineData("SuperAdmin")]
    public async Task OnlyADoctor_ContinuesInSpiteOfAnAlert(string role)
    {
        var w = New(role); Allergy(w);
        var ex = await Stopped(w, Ask());
        Assert.Contains("ask a doctor", ex.Message);
        await Stopped(w, WithReason(Ask(), ex));
        Assert.NotNull(await w.Prescribing.PrescribeAsync(Ask("1 tablet", medicine: 2)));
    }

    [Fact]
    public async Task AReason_OnlyCountsForTheAlertsItWasWrittenFor()
    {
        var w = New(); Allergy(w); Allergy(w, "helpacid");
        var first = await Stopped(w, Ask());
        // The doctor changes the medicine and sends the old reason along.
        Assert.Contains("not the ones", (await Stopped(w, WithReason(Ask(medicine: 2), first))).Message);
        var blind = Ask(); blind.OverrideReason = "Sent without having seen the alert";
        await Stopped(w, blind);
    }

    [Fact]
    public async Task AnOpenOrder_IsADouble_AndInteractionsAreCompared()
    {
        var w = New();
        w.Order();
        Assert.Contains((await Stopped(w, Ask())).Findings, f => f.AlertType == "Duplicate medicine");
        w.Rule(ClinicalRule.Interaction, "testamycin", "helpacid");
        Assert.Contains((await Stopped(w, Ask(medicine: 2))).Findings, f => f.AlertType == "Interaction");
    }

    [Fact]
    public async Task AnEarlierPrescription_CountsUntilItsDaysAreOver()
    {
        var w = New();
        await w.Prescribing.PrescribeAsync(Ask(days: 5));
        Assert.Contains("prescription of", (await Stopped(w, Ask())).Findings.Single(f => f.AlertType == "Duplicate medicine").Message);
        w.Rule(ClinicalRule.Interaction, "testamycin", "helpacid");
        Assert.Contains("prescription of", (await Stopped(w, Ask(medicine: 2))).Findings.Single(f => f.AlertType == "Interaction").Message);

        // The last day of five counts, the day after it does not. A creation date cannot be changed afterwards, so the lines are written with it.
        async Task<int> Current(int daysAgo, string status = "Pending")
        {
            w.Db.Prescriptions.RemoveRange(w.Db.Prescriptions);
            var bill = w.Db.PharmacyBills.Single(); bill.Status = status;
            w.Db.Prescriptions.Add(new Prescription { PharmacyBillId = bill.Id, MedicineId = 1, Dosage = "1 tablet", Frequency = "Twice daily", Duration = 5, Quantity = 10, Instructions = "", CreatedDate = DateTime.Today.AddDays(-daysAgo).AddHours(23) });
            w.Db.SaveChanges();
            return (await w.Support.CurrentPrescriptionsAsync(1)).Count;
        }
        Assert.Equal(1, await Current(4));
        Assert.Equal(0, await Current(5));
        Assert.Equal(0, await Current(0, "Cancelled"));
    }

    // ── Orders on the chart look at the prescriptions too ──
    private static OrderRequest Order(string dose = "250 mg", int medicine = 1, string? reason = null) => new() { PatientId = 1, OrderType = ClinicalOrder.Medication, MedicineId = medicine, Dose = dose, Route = "Oral", Frequency = "Twice a day", ScheduleTimes = "08:00,20:00", ClinicalReason = "Synthetic", OverrideReason = reason };

    [Fact]
    public async Task AnOrder_IsComparedWithTheCurrentPrescriptions_AndADoctorDecides()
    {
        var w = New();
        await w.Prescribing.PrescribeAsync(Ask());
        w.Act("Nurse");
        await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Order()));
        await Assert.ThrowsAsync<ClinicalException>(() => w.Orders.PlaceAsync(Order(reason: "A nurse cannot decide this")));
        w.Act("Doctor");
        Assert.Contains("prescription of", (await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Order()))).Findings.Single(f => f.AlertType == "Duplicate medicine").Message);
        w.Rule(ClinicalRule.Interaction, "testamycin", "helpacid");
        Assert.Contains("prescription of", (await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Order("10 mg", 2)))).Findings.Single(f => f.AlertType == "Interaction").Message);
        Assert.Empty(w.Db.MedicationOrders);
        await w.Orders.PlaceAsync(Order(reason: "The patient stops the tablets from home"));
        Assert.Contains(w.Db.ClinicalAlerts, a => a.SourceType == "MedicationOrder" && a.Status == ClinicalAlert.Overridden && a.Message.Contains("prescription of"));
    }

    [Fact]
    public async Task AnOrder_AddsTheAmountOfAPrescription_OrSaysThatItCouldNot()
    {
        var w = New(); Limit(w, daily: 900);
        await w.Prescribing.PrescribeAsync(Ask("250 mg", "Twice daily"));
        Assert.Contains((await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Order()))).Findings, f => f.AlertType == Dosing.Exceeded && f.Message.Contains("1000 mg in 24 hours"));
        w.Db.Prescriptions.Single().Frequency = "As needed"; w.Db.SaveChanges();
        var findings = (await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Order()))).Findings;
        Assert.DoesNotContain(findings, f => f.AlertType == Dosing.Exceeded);
        Assert.Contains(findings, f => f.AlertType == Dosing.NotChecked && f.Message.Contains("could not be added"));
    }

    [Fact]
    public async Task APrescriptionWhoseDaysAreOver_DoesNotStopAnOrder()
    {
        var w = New();
        w.Db.PharmacyBills.Add(new PharmacyBill { Id = 7, BillNumber = "RX-7", PatientId = 1, BillDate = DateTime.Now, Status = "Paid", PaymentMethod = "", Notes = "", CreatedBy = "test" });
        w.Db.Prescriptions.Add(new Prescription { PharmacyBillId = 7, MedicineId = 1, Dosage = "1 tablet", Frequency = "Twice daily", Duration = 5, Quantity = 10, Instructions = "", CreatedDate = DateTime.Today.AddDays(-5) });
        w.Db.SaveChanges();
        Assert.Equal(ClinicalOrder.Authorised, (await w.Orders.PlaceAsync(Order())).Status);
    }

    [Fact]
    public async Task ADoseAboveTheLimit_StopsIt_AndTabletsAreCountedWithTheirStrength()
    {
        var w = New(); Limit(w, 400, 900);
        Assert.Empty((await w.Prescribing.PrescribeAsync(Ask("1 tablet", "Three times daily", days: 1))).Findings);
        w.Db.Prescriptions.RemoveRange(w.Db.Prescriptions); w.Db.SaveChanges();
        Assert.Contains("one dose of 500 mg", (await Stopped(w, Ask("2 tablets", "Once daily"))).Findings.Single().Message);
        Assert.Contains("1000 mg in 24 hours", (await Stopped(w, Ask("250mg", "Every 6 hours"))).Findings.Single().Message);
    }

    [Fact]
    public async Task TheAmountOfAnEarlierPrescription_IsAdded()
    {
        var w = New(); Limit(w, daily: 900);
        await w.Prescribing.PrescribeAsync(Ask("250 mg", "Twice daily"));
        Assert.Contains((await Stopped(w, Ask("250 mg", "Twice daily"))).Findings, f => f.AlertType == Dosing.Exceeded && f.Message.Contains("1000 mg in 24 hours"));
    }

    [Theory]
    [InlineData("as directed", "Twice daily", "could not be read")]
    [InlineData("500", "Twice daily", "could not be read")]
    [InlineData("1-0-1", "Twice daily", "could not be read")]
    [InlineData("250 mg", "As needed", "number of doses")]
    [InlineData("250 mg", "TID", "number of doses")]
    [InlineData("250 mg", "every other day", "number of doses")]
    public async Task WhatCannotBeRead_IsNotChecked_AndNeverGuessed(string dosage, string frequency, string why)
    {
        var w = New(); Limit(w, daily: 1);
        var saved = await w.Prescribing.PrescribeAsync(Ask(dosage, frequency));
        var finding = Assert.Single(saved.Findings);
        Assert.Equal(Dosing.NotChecked, finding.AlertType);
        Assert.Contains(why, finding.Message);
        Assert.Equal((Dosing.NotChecked, ClinicalAlert.Acknowledged), (w.Db.ClinicalAlerts.Single().AlertType, w.Db.ClinicalAlerts.Single().Status));
    }

    [Fact]
    public async Task ALimitForOneRoute_IsNotChecked_BecauseAPrescriptionHasNoRoute()
    {
        var w = New(); Limit(w, single: 1, route: "Oral");
        var finding = Assert.Single((await w.Prescribing.PrescribeAsync(Ask("250 mg"))).Findings);
        Assert.Equal(Dosing.NotChecked, finding.AlertType);
        Assert.Contains("oral", finding.Message);
        // An order that names another route is still not concerned.
        Assert.Empty(Dosing.Check(w.Db.DoseLimits.ToList(), new DoseCase("Testamycin 250", "testamycin", "", "250 mg", "Intravenous", 1), new DosePatient(70, 90, 480)));
        var other = new DoseCase("Othername", "testamycin", "", "250 mg", "", 1);
        var l = new DoseLimit { Substance = "testamycin", Unit = "mg", MaxDaily = 300, Route = "Oral", Source = "Synthetic" };
        Assert.Contains("could not be added", Assert.Single(Dosing.Check(new[] { l }, new DoseCase("Testamycin 250", "testamycin", "", "250 mg", "Oral", 1), new DosePatient(70, 90, 480), new[] { other })).Message);
    }

    [Fact]
    public async Task AConfidentialChart_AnUnknownPatientAndAControlledMedicine_AreRefused()
    {
        var w = New();
        w.Db.PatientRestrictions.Add(new PatientRestriction { PatientId = 1, IsActive = true, Reason = "Synthetic", SetBy = "Somebody" }); w.Db.SaveChanges();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => w.Prescribing.PrescribeAsync(Ask()));
        Assert.False(await w.Prescribing.MayReadAsync(1));
        w.Db.PatientRestrictions.RemoveRange(w.Db.PatientRestrictions); w.Db.SaveChanges();
        Assert.True(await w.Prescribing.MayReadAsync(1));
        Assert.False(await w.Act("Staff").Prescribing.MayReadAsync(1));
        w.Act("Doctor");
        var nobody = Ask(); nobody.PatientId = 99;
        await Assert.ThrowsAsync<ClinicalException>(() => w.Prescribing.PrescribeAsync(nobody));
        w.Db.ControlledMedicines.Add(new ControlledMedicine { MedicineId = 1 }); w.Db.SaveChanges();
        Assert.Contains("controlled medicine", (await Assert.ThrowsAsync<ClinicalException>(() => w.Prescribing.PrescribeAsync(Ask()))).Message);
        Assert.Empty(w.Db.Prescriptions);
    }

    [Fact]
    public async Task AnExistingBill_DecidesWhoThePatientIs()
    {
        var w = New(); Allergy(w);
        w.Db.Patients.Add(new Patient { Id = 2, PatientId = "P-TEST-2", FirstName = "Synthetic", LastName = "Two", Email = "two@test.local", Phone = "0", Gender = "Other", IsActive = true });
        w.Db.PharmacyBills.Add(new PharmacyBill { Id = 7, BillNumber = "RX-7", PatientId = 1, BillDate = DateTime.Now, Status = "Pending", PaymentMethod = "", Notes = "", CreatedBy = "test" }); w.Db.SaveChanges();
        var r = Ask(); (r.PharmacyBillId, r.PatientId) = (7, 2);
        await Stopped(w, r);
    }
}
