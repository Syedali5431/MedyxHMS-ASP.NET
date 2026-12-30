using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Order sets: two doctors, versions, and the checks of every line when a set is placed. All medicines are invented.</summary>
public class OrderSetTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static OrderSetLine Lab(int test = 1, bool ticked = true) => new() { OrderType = ClinicalOrder.Laboratory, LabTestId = test, Priority = "Routine", IsPreselected = ticked };
    private static OrderSetLine Care(string what = "Test care") => new() { OrderType = ClinicalOrder.Procedure, Description = what, Priority = "Urgent" };
    private static OrderSetLine Drug(int id = 1, string dose = "1 tablet", int? days = null) => new() { OrderType = ClinicalOrder.Medication, MedicineId = id, Dose = dose, Route = "Oral", Frequency = "Twice a day", ScheduleTimes = "8:00 20:00", Priority = "Routine", DurationDays = days };

    /// <summary>Doctor "A" has a draft with these lines.</summary>
    private static async Task<(World W, int Version)> DraftAsync(params OrderSetLine[] lines)
    {
        var w = new World("Doctor");
        w.Act("Doctor", "A");
        w.Db.LabTests.AddRange(new LabTest { Id = 1, TestName = "Test one", IsActive = true }, new LabTest { Id = 2, TestName = "Test two", IsActive = true });
        w.Db.RadiologyTests.Add(new RadiologyTest { Id = 1, TestName = "Picture", IsActive = true });
        w.Db.Medicines.AddRange(new Medicine { Id = 2, Name = "Otherol", GenericName = "otherol", IsActive = true }, new Medicine { Id = 3, Name = "Relatamycin", GenericName = "relatamycin", IsActive = true });
        await w.Db.SaveChangesAsync();
        var version = await w.Sets.CreateAsync("Set", "Test patients", "Test source");
        foreach (var l in lines) await w.Sets.SaveLineAsync(version.Id, l);
        return (w, version.Id);
    }

    private static async Task ApproveAsync(World w, int version)
    {
        w.Act("Doctor", "A");
        await w.Sets.SubmitAsync(version);
        w.Act("Doctor", "B");
        await w.Sets.ApproveAsync(version, Stamp(w, version), DateTime.Today.AddYears(1), "Read");
    }

    private static async Task<(World W, int Version)> ApprovedAsync(params OrderSetLine[] lines)
    {
        var (w, version) = await DraftAsync(lines);
        await ApproveAsync(w, version);
        return (w, version);
    }

    private static OrderSetVersion Row(World w, int id) => w.Db.OrderSetVersions.AsNoTracking().Single(v => v.Id == id);
    private static long Stamp(World w, int id) => Row(w, id).SubmittedAt!.Value.Ticks;

    /// <summary>The page as it opens, with a reason typed in. The findings on it count as read.</summary>
    private static async Task<SetPlacement> OpenAsync(World w, int version)
    {
        var (_, form, states) = await w.Sets.OpenAsync(version, 1, EncounterTypes.Chart, null);
        form.ClinicalReason = "Test";
        foreach (var l in form.Lines) l.Seen = states[l.LineId].Seen;
        return form;
    }

    // ── Writing and approval ──
    [Theory]
    [InlineData("Nurse")]
    [InlineData("Admin")]
    [InlineData("Pharmacist")]
    public async Task OnlyADoctorWritesASet(string role) => await Refused(() => new World(role).Sets.CreateAsync("Set", "x", "y"));

    [Theory]
    [InlineData("", "x", "y")]
    [InlineData("Set", " ", "y")]
    [InlineData("Set", "x", null)]
    public async Task NamePurposeAndSourceAreNeeded(string name, string purpose, string? source) => await Refused(() => new World("Doctor").Sets.CreateAsync(name, purpose, source));

    [Fact]
    public async Task TheAuthorCannotApprove_AnotherDoctorCan()
    {
        var (w, id) = await DraftAsync(Lab());
        await w.Sets.SubmitAsync(id);
        Assert.Contains("did not write", (await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x"))).Message);
        w.Act("Nurse"); await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x"));
        w.Act("Doctor", "B");
        await w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "Read");
        Assert.Equal((OrderSetVersion.Approved, "Test B"), (Row(w, id).Status, Row(w, id).DecidedBy));
    }

    [Fact]
    public async Task EverybodyWhoWroteOnIt_CannotApprove()
    {
        var (w, id) = await DraftAsync(Lab());
        w.Act("Doctor", "B");
        await w.Sets.SaveLineAsync(id, Care());
        await w.Sets.SubmitAsync(id);
        await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x"));
        w.Act("Doctor", "A"); await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x"));
        w.Act("Doctor", "C"); await w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x");
    }

    [Fact]
    public async Task ChangedWhileReading_IsNotApproved()
    {
        var (w, id) = await DraftAsync(Lab());
        await w.Sets.SubmitAsync(id);
        var read = Stamp(w, id);
        await w.Sets.SendBackAsync(id, "One more line");
        await w.Sets.SaveLineAsync(id, Care());
        await Task.Delay(5);
        await w.Sets.SubmitAsync(id);
        w.Act("Doctor", "B");
        Assert.Contains("changed while", (await Refused(() => w.Sets.ApproveAsync(id, read, DateTime.Today.AddDays(9), "x"))).Message);
    }

    [Fact]
    public async Task ApprovalNeedsAReviewDateANoteAndLines()
    {
        var (w, id) = await DraftAsync();
        await Refused(() => w.Sets.SubmitAsync(id));
        await w.Sets.SaveLineAsync(id, Lab());
        await w.Sets.SubmitAsync(id);
        w.Act("Doctor", "B");
        await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), null, "x"));
        await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today, "x"));
        await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddYears(4), "x"));
        await Refused(() => w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), " "));
        Assert.Equal(OrderSetVersion.Waiting, Row(w, id).Status);
    }

    [Fact]
    public async Task OnlyADraftCanBeChanged()
    {
        var (w, id) = await DraftAsync(Lab());
        var line = w.Db.OrderSetLines.Single().Id;
        await w.Sets.SubmitAsync(id);
        async Task Locked()
        {
            await Refused(() => w.Sets.SaveLineAsync(id, Care()));
            await Refused(() => w.Sets.RemoveLineAsync(id, line));
            await Refused(() => w.Sets.MoveUpAsync(id, line));
            await Refused(() => w.Sets.SaveHeadAsync(id, "New", "x", "y"));
        }
        await Locked();
        w.Act("Doctor", "B"); await w.Sets.ApproveAsync(id, Stamp(w, id), DateTime.Today.AddDays(9), "x");
        await Locked();
        await Refused(() => w.Sets.WithdrawAsync(id, "x"));
    }

    [Fact]
    public async Task ANewVersion_ReplacesTheOldOneOnlyWhenApproved()
    {
        var (w, first) = await ApprovedAsync(Lab(), Drug(days: 3));
        w.Act("Doctor", "A");
        var second = (await w.Sets.NewVersionAsync(1, "New edition")).Id;
        await Refused(() => w.Sets.NewVersionAsync(1, "Another"));
        Assert.Equal(2, w.Db.OrderSetLines.Count(l => l.OrderSetVersionId == second));
        Assert.Equal(3, w.Db.OrderSetLines.Single(l => l.OrderSetVersionId == second && l.MedicineId == 1).DurationDays);
        Assert.Equal(first, (await w.Sets.InUseAsync()).Single().Id);
        var form = await OpenAsync(w, first);
        await ApproveAsync(w, second);
        Assert.Equal((OrderSetVersion.Replaced, second), (Row(w, first).Status, (await w.Sets.InUseAsync()).Single().Id));
        Assert.Contains("newer version", (await Refused(() => w.Sets.PlaceAsync(form))).Message);
        Assert.Empty(w.Db.ClinicalOrders);
    }

    [Fact]
    public async Task NamesAreUnique_AWithdrawnNameIsFree()
    {
        var (w, id) = await DraftAsync();
        await Refused(() => w.Sets.CreateAsync("Set", "x", "y"));
        await Refused(() => w.Sets.WithdrawAsync(id, ""));
        await w.Sets.WithdrawAsync(id, "Not needed");
        await w.Sets.CreateAsync("Set", "x", "y");
    }

    [Fact]
    public async Task LinesAreChecked()
    {
        var (w, id) = await DraftAsync(Lab());
        w.Db.Medicines.Single(m => m.Id == 3).IsActive = false; await w.Db.SaveChangesAsync();
        foreach (var wrong in new[] { Lab(), Lab(99), Care(" "), Drug(99), Drug(3), Drug(days: 0), Drug(days: 366), new OrderSetLine { OrderType = "Other" }, new OrderSetLine { OrderType = ClinicalOrder.Imaging, Priority = "Routine" } })
            await Refused(() => w.Sets.SaveLineAsync(id, wrong));
        var times = Drug(); times.ScheduleTimes = "25:00"; await Refused(() => w.Sets.SaveLineAsync(id, times));
        times.ScheduleTimes = ""; await Refused(() => w.Sets.SaveLineAsync(id, times));
        times.IsPrn = true; await w.Sets.SaveLineAsync(id, times);
        var cut = Care(); cut.Advice = new string('x', 501); Assert.Contains("too long", (await Refused(() => w.Sets.SaveLineAsync(id, cut))).Message);
    }

    [Fact]
    public async Task ALineCanChangeItsType_AndMoves()
    {
        var (w, id) = await DraftAsync(Drug(), Lab());
        var lines = w.Db.OrderSetLines.OrderBy(l => l.Position).Select(l => l.Id).ToList();
        var care = Care(); care.Id = lines[0]; await w.Sets.SaveLineAsync(id, care);
        var saved = w.Db.OrderSetLines.Single(l => l.Id == lines[0]);
        Assert.Equal((null, "", "", "Test care"), (saved.MedicineId, saved.Dose, saved.ScheduleTimes, saved.Description));
        await w.Sets.MoveUpAsync(id, lines[1]);
        Assert.Equal(lines[1], w.Db.OrderSetLines.OrderBy(l => l.Position).First().Id);
        await w.Sets.RemoveLineAsync(id, lines[1]);
        Assert.Single(w.Db.OrderSetLines);
    }

    // ── Placing ──
    [Fact]
    public async Task ADraftOrASwitchedOffSet_CannotBeUsed()
    {
        var (w, id) = await DraftAsync(Care());
        Assert.Contains("not approved", (await Refused(() => OpenAsync(w, id))).Message);
        await ApproveAsync(w, id);
        var form = await OpenAsync(w, id);
        w.Act("Admin"); await Refused(() => OpenAsync(w, id)); await Refused(() => w.Sets.SwitchAsync(1, false, "")); await w.Sets.SwitchAsync(1, false, "Recall"); await Refused(() => w.Sets.SwitchAsync(1, true, "x"));
        w.Act("Doctor", "A"); Assert.Contains("switched off", (await Refused(() => w.Sets.PlaceAsync(form))).Message);
        Assert.Empty(await w.Sets.InUseAsync());
        await w.Sets.SwitchAsync(1, true, "Solved"); await w.Sets.PlaceAsync(form);
    }

    [Fact]
    public async Task EachTickedLineBecomesAnOrder_TheOthersAreKeptAsLeftOut()
    {
        var (w, id) = await ApprovedAsync(Care("One"), Care("Two"), Drug(days: 2));
        var form = await OpenAsync(w, id);
        form.Lines[1].Take = false;
        form.Lines[2].Dose = "2 tablets";
        form.StartAt = DateTime.Today.AddHours(9);
        var use = await w.Sets.PlaceAsync(form);
        Assert.Equal(2, w.Db.ClinicalOrders.Count(o => o.Status == ClinicalOrder.Authorised && o.ClinicalReason == "Test"));
        var medicine = w.Db.MedicationOrders.Single();
        Assert.Equal(("2 tablets", "08:00,20:00", MedicationOrder.Active, DateTime.Today.AddHours(57)), (medicine.Dose, medicine.ScheduleTimes, medicine.Status, medicine.EndAt));
        var lines = w.Db.OrderSetUseLines.Where(l => l.OrderSetUseId == use.Id).OrderBy(l => l.Id).ToList();
        Assert.Equal(new[] { true, false, true }, lines.Select(l => l.ClinicalOrderId != null));
        Assert.Equal("Dose: 2 tablets instead of 1 tablet", lines[2].Changes);
    }

    [Fact]
    public async Task TheSamePage_PlacesOnceOnly()
    {
        var (w, id) = await ApprovedAsync(Care());
        var form = await OpenAsync(w, id);
        var first = await w.Sets.PlaceAsync(form);
        Assert.Equal(first.Id, (await w.Sets.PlaceAsync(form)).Id);
        Assert.Single(w.Db.ClinicalOrders);
        form.PatientId = 2; await Refused(() => w.Sets.PlaceAsync(form));
        form.FormKey = Guid.Empty; await Refused(() => w.Sets.PlaceAsync(form));
    }

    [Fact]
    public async Task NothingTicked_OrNoReason_IsRefused()
    {
        var (w, id) = await ApprovedAsync(Care());
        var form = await OpenAsync(w, id);
        form.ClinicalReason = " "; await Refused(() => w.Sets.PlaceAsync(form));
        form.ClinicalReason = "Test"; form.StartAt = DateTime.MaxValue; await Refused(() => w.Sets.PlaceAsync(form));
        form.StartAt = null; form.Lines[0].Take = false; Assert.Contains("at least one", (await Refused(() => w.Sets.PlaceAsync(form))).Message);
        form.Lines = null!; await Refused(() => w.Sets.PlaceAsync(form));
        Assert.Empty(w.Db.OrderSetUses);
    }

    [Fact]
    public async Task AnAllergy_TakesTheTickAway_AndNeedsAReasonOfADoctor()
    {
        var (w, id) = await ApprovedAsync(Care(), Drug());
        w.Db.Patients.Single().Allergies = "testamycin"; await w.Db.SaveChangesAsync();
        var form = await OpenAsync(w, id);
        Assert.Equal(new[] { true, false }, form.Lines.Select(l => l.Take));
        form.Lines[1].Take = true;
        var no = await Assert.ThrowsAsync<SetNotPlacedException>(() => w.Sets.PlaceAsync(form));
        Assert.True(no.Lines[form.Lines[1].LineId].NeedsReason);
        Assert.Empty(w.Db.ClinicalOrders); // the harmless line is not ordered either
        form.Lines[1].OverrideReason = "Tolerated before";
        w.Act("Nurse"); await Refused(() => w.Sets.PlaceAsync(form));
        w.Act("Doctor", "A"); await w.Sets.PlaceAsync(form);
        var alert = w.Db.ClinicalAlerts.Single();
        Assert.Equal((ClinicalAlert.Overridden, "Tolerated before"), (alert.Status, alert.AnswerNote));
    }

    [Fact]
    public async Task MedicinesOfTheSameSet_AreComparedWithEachOther()
    {
        var (w, id) = await DraftAsync(Drug(1), Drug(2));
        w.Rule(ClinicalRule.Interaction, "testamycin", "otherol");
        await ApproveAsync(w, id);
        var (_, form, states) = await w.Sets.OpenAsync(id, 1, EncounterTypes.Chart, null);
        Assert.Empty(states[form.Lines[0].LineId].Findings);
        var finding = Assert.Single(states[form.Lines[1].LineId].Findings);
        Assert.Equal("Interaction", finding.AlertType);
        Assert.Contains("same order set", finding.Message);
    }

    [Fact]
    public async Task TheSameMedicineTwice_NeedsADecision()
    {
        var (w, id) = await ApprovedAsync(Drug(), Drug(dose: "3 tablets"));
        var form = await OpenAsync(w, id);
        Assert.Equal(new[] { true, false }, form.Lines.Select(l => l.Take));
        form.Lines[1].Take = true; await Refused(() => w.Sets.PlaceAsync(form));
        form.Lines[1].OverrideReason = "First dose is higher"; await w.Sets.PlaceAsync(form);
        Assert.Equal(2, w.Db.MedicationOrders.Count());
    }

    [Fact]
    public async Task ANoteThatWasNotOnThePage_IsShownFirst()
    {
        var (w, id) = await DraftAsync(Drug());
        w.Rule(ClinicalRule.Interaction, "testamycin", "otherol", severity: "Warning");
        await ApproveAsync(w, id);
        var form = await OpenAsync(w, id);
        w.Order("Otherol 10"); // ordered by somebody else while the page was open
        var no = await Assert.ThrowsAsync<SetNotPlacedException>(() => w.Sets.PlaceAsync(form));
        Assert.Contains("have not seen", no.Message);
        Assert.Empty(w.Db.ClinicalOrders);
        form.Lines[0].Seen = no.Lines[form.Lines[0].LineId].Seen;
        await w.Sets.PlaceAsync(form);
        Assert.Equal(ClinicalAlert.Acknowledged, w.Db.ClinicalAlerts.Single().Status);
    }

    [Fact]
    public async Task ADoseLeftOpen_MustBeEntered()
    {
        var (w, id) = await ApprovedAsync(Care(), Drug(dose: ""));
        var form = await OpenAsync(w, id);
        var no = await Assert.ThrowsAsync<SetNotPlacedException>(() => w.Sets.PlaceAsync(form));
        Assert.Contains("Dose", no.Lines[form.Lines[1].LineId].Problem);
        Assert.Empty(w.Db.ClinicalOrders);
        form.Lines[1].Dose = "5 ml"; await w.Sets.PlaceAsync(form);
        Assert.Equal("Dose: 5 ml", w.Db.OrderSetUseLines.OrderBy(l => l.Id).Last().Changes);
    }

    [Fact]
    public async Task AlreadyOrdered_AndNoLongerOffered_AreNotTicked()
    {
        var (w, id) = await ApprovedAsync(Lab(1), Lab(2), Care());
        w.Db.ClinicalOrders.Add(new ClinicalOrder { PatientId = 1, OrderType = ClinicalOrder.Laboratory, LabTestId = 1, Description = "Test one", OrderNumber = "ORD-X", Status = ClinicalOrder.Authorised });
        w.Db.LabTests.Single(t => t.Id == 2).IsActive = false; await w.Db.SaveChangesAsync();
        var (_, form, states) = await w.Sets.OpenAsync(id, 1, EncounterTypes.Chart, null);
        Assert.Equal(new[] { false, false, true }, form.Lines.Select(l => l.Take));
        Assert.Contains("ORD-X", states[form.Lines[0].LineId].Blocked);
        Assert.Contains("any more", states[form.Lines[1].LineId].Blocked);
        form.ClinicalReason = "Test"; form.Lines[0].Take = form.Lines[1].Take = true;
        var no = await Assert.ThrowsAsync<SetNotPlacedException>(() => w.Sets.PlaceAsync(form));
        Assert.Equal(2, no.Lines.Values.Count(l => l.Problem != ""));
    }

    [Fact]
    public async Task ALineThatIsNotTickedAtFirst_IsOrderedOnlyWhenChosen()
    {
        var (w, id) = await ApprovedAsync(Care(), Lab(ticked: false));
        w.Act("Nurse"); await w.Sets.PlaceAsync(await OpenAsync(w, id));
        Assert.Equal("Test care", w.Db.ClinicalOrders.Single().Description);
    }

    [Fact]
    public async Task ANursesOrders_WaitForADoctor_WhoAuthorisesThemTogether()
    {
        var (w, id) = await ApprovedAsync(Care("One"), Drug(), Drug(2));
        w.Act("Nurse");
        var use = await w.Sets.PlaceAsync(await OpenAsync(w, id));
        Assert.Equal(3, w.Db.ClinicalOrders.Count(o => o.Status == ClinicalOrder.AwaitingAuthorisation));
        await Refused(() => w.Sets.AuthoriseAsync(use.Id));
        // An allergy was found while the orders were waiting: that one stays, the others are authorised.
        w.Db.Patients.Single().Allergies = "otherol"; await w.Db.SaveChangesAsync();
        w.Act("Doctor", "B");
        var (done, problems) = await w.Sets.AuthoriseAsync(use.Id);
        Assert.Equal((2, 1), (done, problems.Count));
        Assert.Contains("Otherol", problems[0]);
        Assert.Equal("Otherol", w.Db.MedicationOrders.AsNoTracking().Single(m => m.Status == MedicationOrder.Pending).MedicineName);
    }

    [Fact]
    public async Task AConfidentialChart_StaysClosed()
    {
        var (w, id) = await ApprovedAsync(Care());
        var form = await OpenAsync(w, id);
        w.Db.PatientRestrictions.Add(new PatientRestriction { PatientId = 1, IsActive = true }); await w.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => OpenAsync(w, id));
        await Assert.ThrowsAsync<ChartRestrictedException>(() => w.Sets.PlaceAsync(form));
    }

    [Fact]
    public async Task TheReviewIsRemindedOnce()
    {
        var (w, id) = await ApprovedAsync(Care());
        Assert.Equal(0, await w.Sets.RemindAsync());
        w.Db.OrderSetVersions.Single().ReviewOn = DateTime.Today.AddDays(-1); await w.Db.SaveChangesAsync();
        Assert.Equal((1, 0), (await w.Sets.RemindAsync(), await w.Sets.RemindAsync()));
        await OpenAsync(w, id); // a late review does not take the set away from the ward
    }

    [Fact]
    public async Task AnotherHospital_SeesNeitherSetNorUse()
    {
        var hospital = new HospitalContext { FilterEnabled = true, ActiveHospitalId = 1, HospitalIdForNewRecords = 1, DefaultHospitalId = 1, IsStaffContext = true };
        var w = new World("Doctor", hospital);
        var id = (await w.Sets.CreateAsync("Set", "x", "y")).Id;
        hospital.ActiveHospitalId = hospital.HospitalIdForNewRecords = 2; w.Db.ChangeTracker.Clear();
        await Refused(() => w.Sets.VersionAsync(id));
        Assert.Empty(w.Db.OrderSets.ToList());
        await w.Sets.CreateAsync("Set", "x", "y"); // the name is free in the other hospital
    }
}
