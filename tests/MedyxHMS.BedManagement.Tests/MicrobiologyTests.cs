using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Cultures, resistance, alerts for infection control and the overview. All organisms and antibiotics are invented.</summary>
public class MicrobiologyTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);

    /// <summary>Organisms 1 and 2, antibiotics 1 (linked to the medicine 1) and 2, and one received sample with the number 1.</summary>
    private static async Task<World> LabAsync()
    {
        var w = new World("LabTechnician");
        w.Db.LabTests.AddRange(new LabTest { Id = 1, TestName = "Wound culture", Category = "Microbiology", IsActive = true }, new LabTest { Id = 2, TestName = "Sugar", Category = "Biochemistry", IsActive = true });
        w.Db.MicroOrganisms.AddRange(new MicroOrganism { Id = 1, Name = "Testococcus" }, new MicroOrganism { Id = 2, Name = "Otherbacter" });
        w.Db.Antibiotics.AddRange(new Antibiotic { Id = 1, Name = "Testamycin", GroupName = "A" }, new Antibiotic { Id = 2, Name = "Otheracillin", GroupName = "B" });
        w.Db.AntibioticMedicines.Add(new AntibioticMedicine { AntibioticId = 1, MedicineId = 1 });
        await w.Db.SaveChangesAsync();
        await SampleAsync(w, 1);
        return w;
    }

    private static async Task SampleAsync(World w, int id, int patient = 1, int test = 1, int daysAgo = 1, string material = "Pus")
    {
        w.Db.LabResults.Add(new LabResult { Id = id, PatientId = patient, LabTestId = test, OrderNumber = "O" + id, AccessionNumber = "L" + id, OrderDate = DateTime.Now.AddDays(-daysAgo), CollectedAt = DateTime.Now.AddDays(-daysAgo), SampleStatus = "Received", SampleType = material, Status = "In Progress" });
        await w.Db.SaveChangesAsync();
    }

    private static long Seen(World w, int sample = 1) => w.Db.CultureReports.AsNoTracking().Where(c => c.LabResultId == sample).Select(c => c.ChangedAt).SingleOrDefault().Ticks;
    private static LabResult Result(World w, int id = 1) => w.Db.LabResults.AsNoTracking().Single(r => r.Id == id);
    private static CultureIsolate Only(World w) => w.Db.CultureIsolates.AsNoTracking().Single();

    private static IsolateInput Found(string? first = "R", string? second = "S", int organism = 1, string meaning = CultureIsolate.Significant, bool hideFirst = false, bool hideSecond = false, int id = 0) => new()
    {
        Id = id, MicroOrganismId = organism, Meaning = meaning, Quantity = "many",
        Lines = { new() { AntibioticId = 1, Result = first, Mic = first == null ? null : ">=8", Withheld = hideFirst }, new() { AntibioticId = 2, Result = second, Withheld = hideSecond } }
    };

    private static async Task<World> ReportedAsync(bool final = true, IsolateInput? found = null, int sample = 1, World? w = null)
    {
        w ??= await LabAsync();
        w.Act("LabTechnician");
        await w.Micro.SaveIsolateAsync(sample, Seen(w, sample), found ?? Found());
        await w.Micro.ReleaseAsync(sample, Seen(w, sample), final);
        return w;
    }

    private static async Task RuleAsync(World w, int? antibiotic = 1, bool urgent = false, string name = "Test alert")
    {
        w.Act("LabTechnician", "A");
        await w.Micro.AddRuleAsync(name, 1, antibiotic, true, urgent, "Test source");
        w.Act("Doctor", "B");
        await w.Micro.ApproveRuleAsync(w.Db.CultureAlertRules.Single(r => r.Name == name).Id);
        w.Act("LabTechnician", "A");
    }

    // ── Entry ──
    [Theory]
    [InlineData("Doctor")]
    [InlineData("Nurse")]
    [InlineData("Admin")]
    public async Task OnlyTheLaboratoryEntersACulture(string role)
    {
        var w = await LabAsync();
        w.Act(role);
        await Refused(() => w.Micro.SaveAsync(1, 0, CultureReport.NoGrowth, "", "", ""));
        Assert.Empty(w.Db.CultureReports);
    }

    [Theory]
    [InlineData("Collected", "In Progress", 1)]
    [InlineData("Received", "Cancelled", 1)]
    [InlineData("Received", "Completed", 1)]
    [InlineData("Received", "In Progress", 2)]
    public async Task ASampleThatIsNotReadyIsRefused(string sampleStatus, string status, int test)
    {
        var w = await LabAsync();
        await SampleAsync(w, 5, test: test);
        var r = w.Db.LabResults.Single(x => x.Id == 5);
        (r.SampleStatus, r.Status) = (sampleStatus, status);
        await w.Db.SaveChangesAsync();
        await Refused(() => w.Micro.SaveAsync(5, 0, CultureReport.NoGrowth, "", "", ""));
    }

    [Fact]
    public async Task WorkInProgressIsNotSeenByTheWard()
    {
        var w = await LabAsync();
        await w.Micro.SaveIsolateAsync(1, 0, Found());
        Assert.Equal("", Result(w).ResultValue);
        w.Act("Doctor");
        Assert.Empty((await w.Micro.ReportAsync(1)).Releases);
    }

    [Fact]
    public async Task TwoPeopleAtTheSameCulture_TheSecondIsTold()
    {
        var w = await LabAsync();
        await w.Micro.SaveAsync(1, 0, "", "leg", "", "");
        await Refused(() => w.Micro.SaveAsync(1, 0, "", "arm", "", ""));
        Assert.Equal("leg", w.Db.CultureReports.AsNoTracking().Single().Site);
    }

    [Theory]
    [InlineData("0.5", true)]
    [InlineData("<=2", true)]
    [InlineData("> 16", true)]
    [InlineData("4/2", true)]
    [InlineData("0,25", true)]
    [InlineData("high", false)]
    [InlineData("8 mg", false)]
    [InlineData("-1", false)]
    public async Task AConcentrationIsANumber(string mic, bool ok)
    {
        var w = await LabAsync();
        var input = Found();
        input.Lines[0].Mic = mic;
        if (ok) await w.Micro.SaveIsolateAsync(1, 0, input); else await Refused(() => w.Micro.SaveIsolateAsync(1, 0, input));
    }

    [Fact]
    public async Task WrongLinesAreRefused()
    {
        var w = await LabAsync();
        await Refused(() => w.Micro.SaveIsolateAsync(1, 0, Found("X")));
        var noResult = Found(null);
        noResult.Lines[0].Mic = "4";
        await Refused(() => w.Micro.SaveIsolateAsync(1, 0, noResult));
        var twice = Found();
        twice.Lines[1].AntibioticId = 1;
        await Refused(() => w.Micro.SaveIsolateAsync(1, 0, twice));
        await Refused(() => w.Micro.SaveIsolateAsync(1, 0, Found(organism: 99)));
    }

    [Fact]
    public async Task ResistantCannotBeKeptFromTheReport_SensitiveCan()
    {
        var w = await LabAsync();
        await Refused(() => w.Micro.SaveIsolateAsync(1, 0, Found(hideFirst: true)));
        await ReportedAsync(found: Found(hideSecond: true), w: w);
        Assert.DoesNotContain("Otheracillin", Result(w).ResultValue);
        Assert.Contains("resistant: Testamycin", Result(w).ResultValue);
    }

    [Fact]
    public async Task ChangingAnOrganismReplacesItsTable()
    {
        var w = await LabAsync();
        await w.Micro.SaveIsolateAsync(1, 0, Found());
        await w.Micro.SaveIsolateAsync(1, Seen(w), Found(null, "I", id: Only(w).Id));
        var line = Assert.Single(w.Db.CultureSensitivities.AsNoTracking());
        Assert.Equal((2, "I"), (line.AntibioticId, line.Result));
    }

    // ── Reports ──
    [Fact]
    public async Task AFinalReportNeedsAResult()
    {
        var w = await LabAsync();
        await Refused(() => w.Micro.ReleaseAsync(1, 0, true));
        await w.Micro.SaveAsync(1, 0, "", "", "", "");
        await Refused(() => w.Micro.ReleaseAsync(1, Seen(w), true));
        await w.Micro.SaveAsync(1, Seen(w), CultureReport.Growth, "", "", "");
        await Refused(() => w.Micro.ReleaseAsync(1, Seen(w), true));
    }

    [Fact]
    public async Task PreliminaryThenFinal_BothStay()
    {
        var w = await LabAsync();
        await w.Micro.SaveAsync(1, 0, CultureReport.NoGrowth, "", "", "");
        await w.Micro.ReleaseAsync(1, Seen(w), false);
        Assert.Equal(("Preliminary: no growth so far", "In Progress"), (Result(w).ResultValue, Result(w).Status));
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Equal(("No growth", "Completed", "Normal"), (Result(w).ResultValue, Result(w).Status, Result(w).Interpretation));
        w.Act("Doctor");
        Assert.Equal(new[] { "Final", "Preliminary" }, (await w.Micro.ReportAsync(1)).Releases.Select(r => r.Kind));
    }

    [Fact]
    public async Task AFinalReportIsLocked_ACorrectionIsMarkedAndExplained()
    {
        var w = await ReportedAsync();
        await Refused(() => w.Micro.SaveAsync(1, Seen(w), CultureReport.Growth, "x", "", ""));
        await Refused(() => w.Micro.ReopenAsync(1, " "));
        await w.Micro.ReopenAsync(1, "Wrong line");
        Assert.StartsWith("Being corrected. Last report: Testococcus", Result(w).ResultValue);
        await w.Micro.SaveIsolateAsync(1, Seen(w), Found("S", "S", id: Only(w).Id));
        await Refused(() => w.Micro.ReleaseAsync(1, Seen(w), false));
        await Refused(() => w.Micro.ReleaseAsync(1, Seen(w), true)); // the comment says what was corrected
        await w.Micro.SaveAsync(1, Seen(w), CultureReport.Growth, "", "", "Testamycin was read wrongly.");
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.StartsWith("Corrected report 1: Testococcus", Result(w).ResultValue);
        var reports = w.Db.CultureReleases.AsNoTracking().OrderBy(r => r.Number).ToList();
        Assert.Equal("R", MicrobiologyService.Read(reports[0]).Isolates[0].Lines[0].Result);
        Assert.Equal("S", MicrobiologyService.Read(reports[1]).Isolates[0].Lines[0].Result);
    }

    [Fact]
    public async Task TheSignatureCoversTheTableOfAntibiotics()
    {
        var w = await LabAsync();
        await w.Micro.SaveIsolateAsync(1, 0, Found());
        Assert.NotNull(await MicrobiologyService.NotReadyToSignAsync(w.Db, 1));
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Null(await MicrobiologyService.NotReadyToSignAsync(w.Db, 1));
        var result = w.Db.LabResults.Single(r => r.Id == 1);
        (result.SignedOffAt, result.SignedOffByUserId) = (DateTime.Now, "p");
        result.SignatureHash = LabTraceabilityService.ComputeSignature(result, "p", result.SignedOffAt.Value);
        await MicrobiologyService.SealAsync(w.Db, result);
        await w.Db.SaveChangesAsync();
        var report = w.Db.CultureReleases.Single();
        Assert.True(MicrobiologyService.IsSealValid(result, report));
        report.Content = report.Content.Replace(">=8", "0.5").Replace("\\u003E=8", "0.5");
        Assert.False(MicrobiologyService.IsSealValid(result, report));
        await Refused(() => w.Micro.ReopenAsync(1, "Test")); // the signature must be taken back first
    }

    [Fact]
    public async Task TheTextOfTheLaboratoryResultIsWrittenByTheCultureOnly()
    {
        var w = await ReportedAsync();
        var lab = new LabService(w.Db, new LabTraceabilityService(w.Db, new HttpContextAccessor()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lab.UpdateLabResultAsync(new LabResult { Id = 1, ResultValue = "No growth" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lab.UpdateLabResultStatusAsync(1, "Cancelled"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => lab.DeleteLabResultAsync(1));
        Assert.StartsWith("Testococcus", Result(w).ResultValue);
    }

    // ── Medicines ──
    [Fact]
    public async Task ACurrentMedicineThatDoesNotWorkIsAlertedOnce()
    {
        var w = await LabAsync();
        w.Db.MedicationOrders.Add(new MedicationOrder { Id = 7, PatientId = 1, MedicineId = 1, MedicineName = "Testamycin 250", GenericName = "", Dose = "1", Route = "Oral", Frequency = "x", Status = MedicationOrder.Active, StartAt = DateTime.Today });
        await w.Db.SaveChangesAsync();
        await ReportedAsync(w: w);
        var alert = Assert.Single(w.Db.ClinicalAlerts.AsNoTracking());
        Assert.Equal(("Resistance", "Critical", 7), (alert.AlertType, alert.Severity, alert.SourceId));
        Assert.Contains("Testococcus is resistant to Testamycin", alert.Message);
    }

    [Fact]
    public async Task ANewOrderOfAResistantAntibioticNeedsAReason()
    {
        var w = await ReportedAsync();
        w.Act("Doctor");
        var finding = Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", "testamycin", null, 1), f => f.AlertType == "Resistance");
        Assert.True(finding.NeedsOverride);
        Assert.Empty(await w.Support.ResistanceFindingsAsync(1, 2));
    }

    [Theory]
    [InlineData("S", CultureIsolate.Significant, 1)]
    [InlineData("I", CultureIsolate.Significant, 1)]
    [InlineData("R", CultureIsolate.Contamination, 1)]
    [InlineData("R", CultureIsolate.Significant, 60)]
    public async Task NoWarningWithoutReason(string result, string meaning, int daysAgo)
    {
        var w = await LabAsync();
        await SampleAsync(w, 2, daysAgo: daysAgo);
        await ReportedAsync(found: Found(result, meaning: meaning), sample: 2, w: w);
        Assert.Empty(await w.Support.ResistanceFindingsAsync(1, 1));
    }

    [Fact]
    public async Task OnlyWhatWasGivenOutWarns_AndACorrectionEndsTheWarning()
    {
        var w = await LabAsync();
        await w.Micro.SaveIsolateAsync(1, 0, Found());
        Assert.Empty(await w.Support.ResistanceFindingsAsync(1, 1));
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Single(await w.Support.ResistanceFindingsAsync(1, 1));
        await w.Micro.ReopenAsync(1, "Wrong");
        await w.Micro.SaveIsolateAsync(1, Seen(w), Found("S", id: Only(w).Id));
        Assert.Single(await w.Support.ResistanceFindingsAsync(1, 1)); // the last report still counts
        await w.Micro.SaveAsync(1, Seen(w), CultureReport.Growth, "", "", "Corrected");
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Empty(await w.Support.ResistanceFindingsAsync(1, 1));
    }

    // ── Infection control ──
    [Fact]
    public async Task ARuleCountsOnlyAfterAnotherPersonApprovedIt()
    {
        var w = await LabAsync();
        w.Act("Doctor", "A");
        await w.Micro.AddRuleAsync("Test alert", 1, null, false, false, "Test");
        var id = w.Db.CultureAlertRules.Single().Id;
        await Refused(() => w.Micro.ApproveRuleAsync(id));
        w.Act("Nurse", "B");
        await Refused(() => w.Micro.ApproveRuleAsync(id));
        await ReportedAsync(w: w);
        Assert.Equal("", Only(w).AlertText);
        w.Act("Pathologist", "B");
        await w.Micro.ApproveRuleAsync(id);
        Assert.Equal(CultureAlertRule.Active, w.Db.CultureAlertRules.AsNoTracking().Single().Status);
    }

    [Theory]
    [InlineData("R", 1, true)]
    [InlineData("I", 1, false)]
    [InlineData("S", 1, false)]
    [InlineData("R", 2, false)]
    public async Task AResistanceRuleNeedsThatOrganismAndResistance(string result, int organism, bool expected)
    {
        var w = await LabAsync();
        await RuleAsync(w);
        await ReportedAsync(found: Found(result, organism: organism), w: w);
        Assert.Equal(expected, Only(w).AlertedAt != null);
        Assert.Equal(expected ? 1 : 0, (await w.Micro.WaitingForDecisionAsync()).Count);
    }

    [Fact]
    public async Task AnUrgentRuleAlertsTheDoctorOnce()
    {
        var w = await LabAsync();
        await RuleAsync(w, urgent: true);
        await ReportedAsync(final: false, w: w);
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Single(w.Db.ClinicalAlerts.AsNoTracking().Where(a => a.AlertType == "Culture"));
    }

    [Fact]
    public async Task ACaseIsOpenedFromTheCulture_AndDecidedOnce()
    {
        var w = await LabAsync();
        await RuleAsync(w);
        await ReportedAsync(w: w);
        var id = Only(w).Id;
        await Refused(() => w.Micro.DecideAsync(id, "none", null, null, null, false, "x")); // the laboratory does not decide
        w.Act("Nurse");
        await Refused(() => w.Micro.DecideAsync(id, "none", null, null, null, false, ""));
        await w.Micro.DecideAsync(id, "new", null, "Bloodstream", "Under investigation", true, null);
        var c = w.Db.InfectionCases.AsNoTracking().Single();
        Assert.Equal(("Testococcus", true, c.Id), (c.Organism, c.IsolationRequired, Only(w).InfectionCaseId!.Value));
        await Refused(() => w.Micro.DecideAsync(id, "none", null, null, null, false, "x"));
        Assert.Empty(await w.Micro.WaitingForDecisionAsync());
    }

    [Fact]
    public async Task TheCaseOfAnotherPatientIsRefused()
    {
        var w = await LabAsync();
        await RuleAsync(w);
        await ReportedAsync(w: w);
        w.Db.InfectionCases.AddRange(new InfectionCase { Id = 1, PatientId = 2, InfectionType = "Other" }, new InfectionCase { Id = 2, PatientId = 1, InfectionType = "Other" });
        await w.Db.SaveChangesAsync();
        w.Act("Doctor");
        await Refused(() => w.Micro.DecideAsync(Only(w).Id, "existing", 1, null, null, false, null));
        w.Db.ChangeTracker.Clear();
        await w.Micro.DecideAsync(Only(w).Id, "existing", 2, null, null, false, null);
        Assert.Equal("Testococcus", w.Db.InfectionCases.AsNoTracking().Single(c => c.Id == 2).Organism);
    }

    [Fact]
    public async Task ACorrectionTakesTheAlertBack()
    {
        var w = await LabAsync();
        await RuleAsync(w);
        await ReportedAsync(w: w);
        await w.Micro.ReopenAsync(1, "Wrong");
        await w.Micro.SaveIsolateAsync(1, Seen(w), Found("S", id: Only(w).Id));
        await w.Micro.SaveAsync(1, Seen(w), CultureReport.Growth, "", "", "Corrected");
        await w.Micro.ReleaseAsync(1, Seen(w), true);
        Assert.Empty(await w.Micro.WaitingForDecisionAsync());
    }

    // ── Overview ──
    [Fact]
    public async Task TheOverviewCountsEachPatientOnce_WithoutContaminationAndUnfinishedCultures()
    {
        var w = await LabAsync();
        for (var i = 2; i <= 6; i++) await SampleAsync(w, i, patient: i == 4 ? 2 : 1, daysAgo: 10 - i, material: i == 4 ? "Urine" : "Pus");
        w.Db.Patients.Add(new Patient { Id = 2, PatientId = "P-TEST-2", FirstName = "Synthetic", LastName = "Two", Email = "two@test.local", Phone = "0", Gender = "Other", IsActive = true });
        await w.Db.SaveChangesAsync();
        await ReportedAsync(sample: 2, w: w);                                                   // patient 1, first: R
        await ReportedAsync(sample: 3, found: Found("S"), w: w);                                // patient 1, repeat: S
        await ReportedAsync(sample: 4, found: Found("S"), w: w);                                // patient 2: S
        await ReportedAsync(sample: 5, found: Found("R", meaning: CultureIsolate.Contamination, organism: 2), w: w);
        await ReportedAsync(sample: 6, final: false, found: Found("R", organism: 2), w: w);
        DateTime from = DateTime.Today.AddDays(-20), to = DateTime.Today;
        var o = await w.Micro.OverviewAsync(from, to, null, true);
        Assert.Equal((4, 2, 1, 1), (o.Cultures, o.Isolates, o.Repeats, o.Contaminations));
        var line = o.Lines.Single(l => l.Antibiotic == "Testamycin");
        Assert.Equal((1, 0, 1, 50), (line.Sensitive, line.Intermediate, line.Resistant, line.PercentSensitive));
        Assert.Equal(67, (await w.Micro.OverviewAsync(from, to, null, false)).Lines.Single(l => l.Antibiotic == "Testamycin").PercentSensitive);
        Assert.Equal(1, (await w.Micro.OverviewAsync(from, to, "Urine", true)).Isolates);
        await Refused(() => w.Micro.OverviewAsync(to, from, null, true));
    }

    // ── Lists ──
    [Fact]
    public async Task ANameOnAReportStays()
    {
        var w = await ReportedAsync();
        await Refused(() => w.Micro.SaveOrganismAsync(1, "Another", "", true));
        await Refused(() => w.Micro.SaveAntibioticAsync(1, "Another", "", true));
        await Refused(() => w.Micro.SaveOrganismAsync(0, "Testococcus", "", true));
        await w.Micro.SaveOrganismAsync(1, "Testococcus", "Group", false);
        await SampleAsync(w, 2);
        await Refused(() => w.Micro.SaveIsolateAsync(2, 0, Found()));
    }

    [Fact]
    public async Task OnlyPharmacyAndPathologyLinkMedicines()
    {
        var w = await LabAsync();
        await Refused(() => w.Micro.LinkAsync(2, 1));
        w.Act("Pharmacist");
        await w.Micro.LinkAsync(2, 1);
        await Refused(() => w.Micro.LinkAsync(2, 1));
        await Refused(() => w.Micro.SaveOrganismAsync(0, "New", "", true));
    }

    [Fact]
    public async Task TheStandardIsOnTheReport()
    {
        var w = await LabAsync();
        await Refused(() => w.Micro.SaveStandardAsync("Test standard", MicrobiologyService.MeaningsOfI[1]));
        w.Act("Pathologist");
        await w.Micro.SaveStandardAsync("Test standard", MicrobiologyService.MeaningsOfI[1]);
        await ReportedAsync(found: Found("I"), w: w);
        var c = MicrobiologyService.Read(w.Db.CultureReleases.Single());
        Assert.Equal(("Test standard", "Susceptible, increased exposure"), (c.Standard, c.MeaningOfI));
        Assert.Contains("susceptible, increased exposure: Testamycin", Result(w).ResultValue);
    }

    [Fact]
    public async Task TheCopyOfTheRecordHoldsTheTable_ThePatientsOwnDownloadDoesNot()
    {
        var w = await ReportedAsync(found: Found(hideSecond: true));
        var data = new MedyxHMS.Services.Privacy.PatientDataService(w.Db);
        using var full = new ClosedXML.Excel.XLWorkbook(new MemoryStream(await data.CopyOfRecordAsync(1, everything: true)));
        var sheet = full.Worksheet("Cultures");
        var rows = sheet.RowsUsed().Skip(1).Select(r => (Result: r.Cell(15).GetString(), Mic: r.Cell(16).GetString(), Hidden: r.Cell(17).GetString())).OrderBy(r => r.Result).ToList();
        Assert.Equal(new[] { ("R", ">=8", "No"), ("S", "", "Yes") }, rows);
        using var own = new ClosedXML.Excel.XLWorkbook(new MemoryStream(await data.CopyOfRecordAsync(1, everything: false)));
        Assert.False(own.TryGetWorksheet("Cultures", out _));
    }
}
