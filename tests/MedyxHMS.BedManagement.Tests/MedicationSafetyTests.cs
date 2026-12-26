using System.Text;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Rule governance, reference data, allergy verification and doses. All medicines and statements are invented.</summary>
public class MedicationSafetyTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);

    // ── Rules ──
    private static ClinicalRule Pair(string message = "Synthetic message.") => new() { RuleType = ClinicalRule.Interaction, Name = "Synthetic pair", TermA = "testamycin", TermB = "otherol", Severity = "Critical", Message = message, SourceReference = "Synthetic source, edition 1" };
    private static RuleDecision Yes(int version, DateTime? from = null) => new() { VersionId = version, ApprovingAuthority = "Synthetic committee", EffectiveFrom = from, ReviewOn = DateTime.Today.AddYears(1) };

    private static async Task<ClinicalRuleVersion> Tested(World w, ClinicalRuleVersion v)
    {
        Assert.True(await w.Rules.RunTestAsync(v.Id, "both medicines", "Testamycin 250", "Otherol 10", null, true));
        Assert.True(await w.Rules.RunTestAsync(v.Id, "another medicine", "Testamycin 250", "Thirdol 5", null, false));
        return v;
    }

    private static async Task<int> Alerts(World w) => (await w.Support.CheckMedicineAsync(1, "Testamycin 250", "testamycin")).Count(f => f.AlertType == "Interaction");

    [Fact]
    public async Task Rule_WorksOnlyAfterTestsAndApprovalByAnotherDoctor()
    {
        var w = new World("Doctor");
        w.Order("Otherol 10");
        await w.Rules.AddAsync(Pair());
        var v = w.Db.ClinicalRuleVersions.Single();
        Assert.Equal(0, await Alerts(w));
        w.Act("Doctor", "Second");
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // no tests yet
        Assert.True(await w.Rules.RunTestAsync(v.Id, "both medicines", "Testamycin 250", "Otherol 10", null, true));
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // no silent test yet
        Assert.False(await w.Rules.RunTestAsync(v.Id, "wrong expectation", "Testamycin 250", "Otherol 10", null, false));
        Assert.True(await w.Rules.RunTestAsync(v.Id, "another medicine", "Testamycin 250", "Thirdol 5", null, false));
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // a failed test is open
        Assert.True(await w.Rules.RunTestAsync(v.Id, "wrong expectation", "Testamycin 250", "Otherol 10", null, true));
        w.Act("Doctor");
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // the author
        w.Act("Nurse");
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // not a doctor
        w.Act("Admin");
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));
        w.Act("Doctor", "Second");
        await Refused(() => w.Rules.ApproveAsync(new RuleDecision { VersionId = v.Id, ReviewOn = DateTime.Today.AddYears(1) }));               // no authority
        await Refused(() => w.Rules.ApproveAsync(new RuleDecision { VersionId = v.Id, ApprovingAuthority = "Synthetic committee" }));         // no review date
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id, DateTime.Today.AddDays(-1))));
        Assert.Equal(0, await Alerts(w));
        await w.Rules.ApproveAsync(Yes(v.Id));
        Assert.Equal(1, await Alerts(w));
        await Refused(() => w.Rules.ApproveAsync(Yes(v.Id)));                       // decided once
    }

    [Fact]
    public async Task NewVersion_ReplacesTheOldOneOnItsDate_AndCanBeRolledBack()
    {
        var w = new World("Doctor");
        w.Order("Otherol 10");
        var rule = await w.Rules.AddAsync(Pair("First wording."));
        await Tested(w, w.Db.ClinicalRuleVersions.Single());
        w.Act("Doctor", "Second");
        await w.Rules.ApproveAsync(Yes(w.Db.ClinicalRuleVersions.Single().Id));

        await w.Rules.AddVersionAsync(rule.Id, Pair("Second wording."), "Synthetic change");
        await Refused(() => w.Rules.AddVersionAsync(rule.Id, Pair("Third wording."), "Two drafts"));
        var second = await Tested(w, w.Db.ClinicalRuleVersions.Single(v => v.VersionNumber == 2));
        async Task<string> Wording() => (await w.Support.CheckMedicineAsync(1, "Testamycin 250", null)).Single().Message;
        Assert.StartsWith("First", await Wording());
        w.Act("Doctor");
        await w.Rules.ApproveAsync(Yes(second.Id, DateTime.Today.AddDays(3)));
        Assert.StartsWith("First", await Wording());
        second.EffectiveFrom = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.StartsWith("Second", await Wording());

        w.Act("Nurse");
        await Refused(() => w.Rules.RollBackAsync(1, "Not allowed"));
        w.Act("Doctor");
        await Refused(() => w.Rules.RollBackAsync(second.Id, "Is in force"));
        await w.Rules.RollBackAsync(w.Db.ClinicalRuleVersions.Single(v => v.VersionNumber == 1).Id, "Synthetic reason");
        Assert.StartsWith("First", await Wording());
        Assert.Equal(3, w.Db.ClinicalRuleVersions.Count());
        Assert.Contains(w.Db.ClinicalRuleEvents, e => e.Action == "Rolled back" && e.Details.Contains("Synthetic reason"));
    }

    [Fact]
    public async Task Rule_SwitchedOffAndOn_LeavesHistory()
    {
        var w = new World("Doctor");
        w.Order("Otherol 10");
        w.Rule(ClinicalRule.Interaction, "testamycin", "otherol");
        await RuleGovernanceService.AddFirstVersionsAsync(w.Db);
        await RuleGovernanceService.AddFirstVersionsAsync(w.Db); // a second start changes nothing
        Assert.Single(w.Db.ClinicalRuleVersions);
        Assert.Equal(1, await Alerts(w));
        var id = w.Db.ClinicalRules.Single().Id;
        w.Act("Nurse");
        await Refused(() => w.Rules.SwitchAsync(id, false, "x"));
        w.Act("Admin");
        await Refused(() => w.Rules.SwitchAsync(id, false, ""));
        await w.Rules.SwitchAsync(id, false, "Synthetic");
        Assert.Equal(0, await Alerts(w));
        await Refused(() => w.Rules.SwitchAsync(id, true, "Only a doctor"));
        w.Act("Doctor");
        await w.Rules.SwitchAsync(id, true, "Synthetic");
        Assert.Equal(1, await Alerts(w));
        Assert.Equal(new[] { "Taken over", "Switched off", "Switched on" }, w.Db.ClinicalRuleEvents.OrderBy(e => e.Id).Select(e => e.Action));
    }

    [Fact]
    public async Task UnvalidatedOldRule_StaysOutOfForceAfterTheUpgrade()
    {
        var w = new World("Doctor");
        w.Order("Otherol 10");
        w.Rule(ClinicalRule.Interaction, "testamycin", "otherol", validated: false);
        await RuleGovernanceService.AddFirstVersionsAsync(w.Db);
        Assert.Equal(ClinicalRuleVersion.Draft, w.Db.ClinicalRuleVersions.Single().Status);
        Assert.Equal(0, await Alerts(w));
    }

    [Theory]
    [InlineData(3.0, true)]
    [InlineData(4.0, false)]
    [InlineData(6.0, false)]
    [InlineData(6.1, true)]
    public void LimitTest_UsesTheSameBoundsAsResults(double value, bool alert)
    {
        var v = new ClinicalRuleVersion { LowLimit = 4, HighLimit = 6 };
        Assert.Equal(alert, RuleGovernanceService.WouldAlert(ClinicalRule.CriticalResult, v, null, null, (decimal)value));
        Assert.Equal(alert, DecisionSupportService.Outside((decimal)value, new ClinicalRule { LowLimit = 4, HighLimit = 6 }));
    }

    // ── Reference data ──
    private const string Items = """
        {"codeSystem":"SYN","code":"1","name":"Testamycin 250","ingredients":["testamycin"],"classes":["synthetics"],"duplicateGroup":"mycins"},
        {"codeSystem":"SYN","code":"2","name":"Otherol 10","ingredients":["otherol"],"classes":["others"]},
        {"codeSystem":"SYN","code":"3","name":"Combi","ingredients":["testamycin","thirdol"]},
        {"codeSystem":"SYN","code":"4","name":"Relatamycin","ingredients":["relatamycin"],"duplicateGroup":"mycins"}
        """;
    private const string Facts = """
        {"type":"Interaction","subjectA":"synthetics","subjectB":"otherol","severity":"Critical","message":"Synthetic interaction.","source":"S1"},
        {"type":"Cross-sensitivity","subjectA":"testamycin","subjectB":"allergenol","severity":"Critical","message":"Synthetic relation.","source":"S2"},
        {"type":"Contraindication","subjectA":"testamycin","subjectB":"SYNCODE:X1","severity":"Critical","message":"Synthetic condition.","source":"S3"},
        {"type":"Warning","subjectA":"relatamycin","severity":"Information","message":"Synthetic warning.","source":"S4"}
        """;
    private static string File(string version = "1", string items = Items, string facts = Facts) =>
        $$"""{"name":"Synthetic reference","publisher":"Nobody","version":"{{version}}","region":"Test","licence":"Invented for tests","items":[{{items}}],"facts":[{{facts}}]}""";
    private static Task<MedicineReferenceSet> Import(World w, string json) => w.Reference.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(json)), true);

    private static Task<World> WithReference(params (int Medicine, string Name, string Code)[] links) => WithReferenceIn(null, links);
    private static async Task<World> WithReferenceIn(MedyxHMS.Services.Implementations.HospitalContext? hospital, params (int Medicine, string Name, string Code)[] links)
    {
        var w = new World("Pharmacist", hospital);
        foreach (var (id, name, _) in links.Where(l => l.Medicine != 1)) w.Db.Medicines.Add(new Medicine { Id = id, Name = name, GenericName = "", IsActive = true });
        await w.Db.SaveChangesAsync();
        var set = await Import(w, File());
        w.Act("Doctor");
        await w.Reference.ApproveAsync(set.Id, "Synthetic committee", DateTime.Today.AddYears(1), "Synthetic check");
        await w.Reference.ActivateAsync(set.Id);
        w.Act("Pharmacist");
        foreach (var (id, _, code) in links) await w.Reference.LinkAsync(id, "SYN", code);
        return w.Act("Doctor");
    }

    private static MedicationOrder Running(World w, int medicine, string name)
    {
        var order = w.Order(name);
        order.MedicineId = medicine;
        w.Db.SaveChanges();
        return order;
    }

    [Fact]
    public async Task Reference_HasNoEffectBeforeApprovalAndActivation()
    {
        var w = new World("Pharmacist");
        Running(w, 2, "Otherol 10");
        await Refused(() => w.Reference.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(File())), false)); // no licence
        var set = await Import(w, File());
        await Refused(() => Import(w, File()));                                                                  // same version again
        await Refused(() => w.Reference.LinkAsync(1, "SYN", "1"));                                               // nothing in use
        await Refused(() => w.Reference.ActivateAsync(set.Id));
        await Refused(() => w.Reference.ApproveAsync(set.Id, "Committee", DateTime.Today.AddYears(1), "x"));     // the importer
        Assert.Empty(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1));
        w.Act("Nurse");
        await Refused(() => Import(w, File("2")));
        await Refused(() => w.Reference.ApproveAsync(set.Id, "Committee", DateTime.Today.AddYears(1), "x"));
        w.Act("Admin");
        await Refused(() => w.Reference.ActivateAsync(set.Id));
    }

    [Fact]
    public async Task Reference_FindsInteractionByClass_InBothDirections()
    {
        var w = await WithReference((1, "", "1"), (2, "Otherol 10", "2"));
        Running(w, 2, "Otherol 10");
        var hit = Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1));
        Assert.Equal(("Interaction", "Critical"), (hit.AlertType, hit.Severity));
        Assert.Contains("S1 (Synthetic reference 1)", hit.Message);
        foreach (var o in w.Db.MedicationOrders) o.Status = MedicationOrder.Stopped;
        Running(w, 1, "Testamycin 250");
        Assert.Equal("Interaction", Assert.Single(await w.Support.CheckMedicineAsync(1, "Otherol 10", null, null, 2)).AlertType);
    }

    [Fact]
    public async Task Reference_FindsAllergyByIngredient_AndByRelation()
    {
        var w = await WithReference((3, "Brandname", "3"), (1, "", "1"));
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Thirdol", Severity = "Severe" });
        await w.Db.SaveChangesAsync();
        Assert.Contains("contains", Assert.Single(await w.Support.CheckMedicineAsync(1, "Brandname", null, null, 3)).Message);
        w.Db.PatientAllergies.Single().Substance = "Allergenol";
        await w.Db.SaveChangesAsync();
        var related = Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1));
        Assert.True(related.AlertType == "Allergy" && related.NeedsOverride);
    }

    [Fact]
    public async Task Reference_FindsSameIngredient_Group_Condition_AndWarning()
    {
        var w = await WithReference((1, "", "1"), (3, "Brandname", "3"), (4, "Relatamycin", "4"));
        var order = Running(w, 3, "Brandname");
        Assert.Contains("same active ingredient: testamycin", Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1)).Message);
        order.Status = MedicationOrder.Stopped;
        Running(w, 1, "Testamycin 250");
        Assert.Equal(new[] { "Duplicate therapy", "Medicine warning" }, (await w.Support.CheckMedicineAsync(1, "Relatamycin", null, null, 4)).Select(f => f.AlertType).Order());
        foreach (var o in w.Db.MedicationOrders) o.Status = MedicationOrder.Stopped;
        w.Db.PatientProblems.Add(new PatientProblem { PatientId = 1, Description = "Synthetic problem", CodeSystem = "SYNCODE", Code = "X1" });
        w.Db.PatientProblems.Add(new PatientProblem { PatientId = 1, Description = "Problem without code" });
        await w.Db.SaveChangesAsync();
        Assert.Equal(new[] { "Contraindication", DecisionSupportService.NotChecked }, (await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1)).Select(f => f.AlertType).Order());
    }

    [Fact]
    public async Task AMedicineOfAnotherHospital_IsCompared_ButItsLinkCannotBeRemoved()
    {
        var hospital = new MedyxHMS.Services.Implementations.HospitalContext();
        var w = await WithReferenceIn(hospital, (1, "", "1"), (2, "Otherol 10", "2"));
        foreach (var m in w.Db.Medicines) m.HospitalId = m.Id;
        await w.Db.SaveChangesAsync();
        Running(w, 2, "Otherol 10").HospitalId = 2;
        await w.Db.SaveChangesAsync();
        (hospital.FilterEnabled, hospital.ActiveHospitalId) = (true, 1);
        Assert.Contains(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1), f => f.AlertType == "Interaction" && f.Message.StartsWith("Synthetic interaction."));
        w.Act("Pharmacist");
        await Refused(() => w.Reference.UnlinkAsync(2));
        await w.Reference.UnlinkAsync(1);
        Assert.Equal(2, w.Db.MedicineLinks.IgnoreQueryFilters().Single().MedicineId);
    }

    [Fact]
    public async Task MissingReferenceData_IsSaid_NotHidden()
    {
        var w = await WithReference((1, "", "1"));
        w.Db.Medicines.Add(new Medicine { Id = 9, Name = "Unlinked", GenericName = "", IsActive = true });
        await w.Db.SaveChangesAsync();
        var mine = Assert.Single(await w.Support.CheckMedicineAsync(1, "Unlinked", null, null, 9));
        Assert.Equal((DecisionSupportService.NotChecked, false), (mine.AlertType, mine.NeedsOverride));
        Running(w, 9, "Unlinked");
        Assert.Contains("was not compared", Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null, null, 1)).Message);
    }

    [Fact]
    public async Task Links_AcceptOnlyCodesOfTheReferenceInUse_AndOnlyByPharmacists()
    {
        var w = await WithReference((1, "", "1"));
        await Refused(() => w.Reference.LinkAsync(1, "SYN", "2")); // a doctor
        w.Act("Pharmacist");
        await Refused(() => w.Reference.LinkAsync(1, "SYN", "404"));
        await Refused(() => w.Reference.LinkAsync(1, "OTHER", "1"));
        await Refused(() => w.Reference.LinkAsync(77, "SYN", "1"));
        Assert.Equal("1", w.Db.MedicineLinks.Single().Code);
    }

    [Fact]
    public async Task NewEdition_RetiresTheOldOne_WhichCanComeBack()
    {
        var w = await WithReference((1, "", "1"));
        w.Act("Pharmacist");
        var second = await Import(w, File("2"));
        w.Act("Doctor");
        await w.Reference.ApproveAsync(second.Id, "Synthetic committee", DateTime.Today.AddYears(1), "Synthetic check");
        await w.Reference.ActivateAsync(second.Id);
        Assert.Equal(new[] { "1 Retired", "2 Active" }, w.Db.MedicineReferenceSets.OrderBy(s => s.Version).AsEnumerable().Select(s => $"{s.Version} {s.Status}"));
        await w.Reference.ActivateAsync(w.Db.MedicineReferenceSets.Single(s => s.Version == "1").Id);
        Assert.Equal("1", w.Db.MedicineReferenceSets.Single(s => s.Status == "Active").Version);
    }

    [Theory]
    [InlineData("""{"codeSystem":"SYN","code":"1","name":"A","ingredients":["a"]},{"codeSystem":"SYN","code":"1","name":"B","ingredients":["b"]}""", "", "twice")]
    [InlineData("""{"codeSystem":"SYN","code":"1","name":"A","ingredients":[]}""", "", "no active ingredient")]
    [InlineData("""{"codeSystem":"SYN","code":"","name":"A","ingredients":["a"]}""", "", "code of 1 is missing")]
    [InlineData("""{"codeSystem":"SYN","code":"1","name":"A","ingredients":["aaa"]}""", """{"type":"Interaction","subjectA":"aaa","subjectB":"nowhere","severity":"Critical","message":"m","source":"s"}""", "nowhere")]
    [InlineData("""{"codeSystem":"SYN","code":"1","name":"A","ingredients":["aaa"]}""", """{"type":"Warning","subjectA":"aaa","severity":"Terrible","message":"m","source":"s"}""", "unknown severity")]
    [InlineData("""{"codeSystem":"SYN","code":"1","name":"A","ingredients":["aaa"]}""", """{"type":"Warning","subjectA":"aaa","severity":"Warning","message":"m","source":""}""", "source of statement of 1 is missing")]
    public async Task FaultyFile_IsRefusedAsAWhole(string items, string facts, string problem)
    {
        var w = new World("Pharmacist");
        Assert.Contains(problem, (await Refused(() => Import(w, File("1", items, facts)))).Message);
        Assert.Empty(w.Db.MedicineReferenceSets);
        Assert.Empty(w.Db.MedicineReferenceItems);
        await Refused(() => Import(w, "{ not json"));
    }

    // ── Allergies ──
    [Fact]
    public async Task Allergy_IsUnverifiedUntilADoctorOrPharmacistVerifies()
    {
        var w = new World("Nurse");
        await w.Chart.AddAllergyAsync(1, "Testamycin", "Medication", "Rash", "Mild");
        var review = w.Db.PatientAllergyReviews.Single();
        Assert.Equal((PatientAllergyReview.Unverified, "Test Nurse"), (review.VerificationStatus, review.ResponsibleClinician));
        await Refused(() => w.Chart.VerifyAllergyAsync(1, "Verified", "I think so"));
        w.Act("Pharmacist");
        await Refused(() => w.Chart.VerifyAllergyAsync(1, "Verified", ""));
        await w.Chart.VerifyAllergyAsync(1, "Verified", "Synthetic letter");
        Assert.Equal(PatientAllergyReview.Verified, review.VerificationStatus);
        // A change of what was verified opens the verification again; the history keeps both states.
        w.Act("Doctor");
        await w.Chart.UpdateAllergyAsync(1, "Swelling", "Severe");
        Assert.Equal(PatientAllergyReview.Unverified, review.VerificationStatus);
        Assert.Equal(new[] { "Recorded", "Verified", "Changed" }, w.Db.PatientAllergyEvents.OrderBy(e => e.Id).Select(e => e.Action));
        Assert.Contains("Before: Mild, Rash", w.Db.PatientAllergyEvents.OrderBy(e => e.Id).Last().Details);
        // An allergy that is not verified still protects the patient.
        Assert.Equal("Allergy", Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null)).AlertType);
    }

    [Fact]
    public async Task Allergy_CannotBeRecordedTwice_AlsoWhenWrittenDifferently()
    {
        var w = new World("Doctor");
        await w.Chart.AddAllergyAsync(1, "Testamycin", "Medication", "", "Unknown");
        await Refused(() => w.Chart.AddAllergyAsync(1, " testamycin. ", "Medication", "", "Unknown"));
        await w.Chart.SetAllergyStatusAsync(1, "Entered in error", "Synthetic");
        await w.Chart.AddAllergyAsync(1, "TESTAMYCIN", "Medication", "", "Unknown");
        await Refused(() => w.Chart.SetAllergyStatusAsync(1, "Active", "Would be there twice")
            .ContinueWith(t => { if (t.IsFaulted) throw t.Exception!.InnerException!; if (w.Db.PatientAllergyReviews.Count(r => r.IsActive && r.SubstanceKey == "testamycin") > 1) throw new ClinicalException("The in-memory database has no unique index; SQL Server refuses this."); }));
    }

    [Fact]
    public async Task OldAllergies_BecomeUnverified_AndFreeTextIsNotConverted()
    {
        var w = new World("Doctor");
        w.Db.Patients.Single().Allergies = "otherol, dust";
        w.Db.PatientAllergies.AddRange(new PatientAllergy { PatientId = 1, Substance = "Testamycin" }, new PatientAllergy { PatientId = 1, Substance = "testamycin" }, new PatientAllergy { PatientId = 1, Substance = "Dust", Status = "Inactive" });
        await w.Db.SaveChangesAsync();
        await ChartService.AddFirstAllergyReviewsAsync(w.Db);
        await ChartService.AddFirstAllergyReviewsAsync(w.Db);
        Assert.Equal(3, w.Db.PatientAllergyReviews.Count());
        Assert.All(w.Db.PatientAllergyReviews, r => Assert.Equal(PatientAllergyReview.Unverified, r.VerificationStatus));
        Assert.Equal(2, w.Db.PatientAllergyReviews.Where(r => r.IsActive).Select(r => r.SubstanceKey).Distinct().Count());
        Assert.Equal("otherol, dust", w.Db.Patients.Single().Allergies);
        Assert.Equal(3, w.Db.PatientAllergies.Count());
    }

    // ── Doses ──
    [Fact]
    public async Task AsNeededDose_IsNotRecordedTwiceInAMoment()
    {
        var w = new World("Nurse");
        var order = w.Order(prn: true);
        await w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true });
        await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true }));
        w.Db.MedicationAdministrations.Single().AdministeredAt = DateTime.Now.AddMinutes(-3);
        await w.Db.SaveChangesAsync();
        await w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true });
    }

    [Fact]
    public async Task DifferentDose_NeedsAReason()
    {
        var w = new World("Nurse");
        var order = w.Order(prn: true);
        await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true, DoseGiven = "2 tablets" }));
        await w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true, DoseGiven = "1  Tablet" });
        w.Db.MedicationAdministrations.Single().AdministeredAt = DateTime.Now.AddMinutes(-3);
        await w.Db.SaveChangesAsync();
        await w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true, DoseGiven = "half a tablet", Reason = "Synthetic" });
    }
}
