using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Early warning score: reading, approval, calculation, alert, reminders and end. The scales are invented.</summary>
public class EarlyWarningTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static VitalSign Normal(DateTime? at = null) => new() { PatientId = 1, EncounterType = EncounterTypes.Ipd, EncounterId = 1, RecordedAt = at ?? DateTime.Now.AddMinutes(-1), RespiratoryRate = 25, Pulse = 125, Consciousness = "Alert" };
    private static VitalSign High(DateTime? at = null) { var v = Normal(at); v.RespiratoryRate = 45; v.Pulse = 170; return v; }

    /// <summary>Invented on purpose: 21-30 breaths and a pulse of 111-140 are "normal" in this scale.</summary>
    private static WarningScaleInput Scale(string name = "Test scale", decimal from = 0, decimal? below = null) => new()
    {
        Name = name, FromYears = from, BelowYears = below, Source = "Synthetic", Reason = "Test", OxygenPoints = 1,
        Points = new() { ["RespiratoryRate"] = "to 20: 2, 21-30: 0, from 31: 3", ["Pulse"] = "to 110: 1, 111-140: 0, from 141: 2" },
        Consciousness = EarlyWarningService.Levels.ToDictionary(l => l, l => (int?)(l == "Alert" ? 0 : 3)),
        Steps = new()
        {
            new() { FromTotal = 0, Name = "Usual", Severity = "Info", Instruction = "Go on.", RepeatMinutes = 480 },
            new() { FromTotal = 2, FromSingle = 3, Name = "Watch", Severity = "Warning", Instruction = "Tell the nurse in charge.", RepeatMinutes = 60, AnswerMinutes = 30 },
            new() { FromTotal = 5, Name = "Urgent", Severity = "Critical", Instruction = "Call the doctor.", RepeatMinutes = 15, AnswerMinutes = 10, DoctorAnswers = true }
        }
    };

    private static async Task<ClinicalSafetyTests.World> WorldAsync(bool scale = true)
    {
        var w = new ClinicalSafetyTests.World("Doctor");
        w.Db.IPDAdmissions.Add(new IPDAdmission { Id = 1, PatientId = 1, BedId = 1, DoctorId = 1, Status = "Admitted", AdmissionDate = DateTime.Now.AddDays(-2) });
        await w.Db.SaveChangesAsync();
        if (scale) await ApproveAsync(w, Scale());
        return w;
    }

    private static async Task<int> ApproveAsync(ClinicalSafetyTests.World w, WarningScaleInput input)
    {
        var id = await w.Act("Doctor", "first").Warning.ProposeAsync(input);
        await w.Act("Doctor", "second").Warning.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null);
        return id;
    }

    private static EarlyWarningScore Last(ClinicalSafetyTests.World w) => w.Db.EarlyWarningScores.OrderByDescending(s => s.Id).First();

    // ── Points as text ──
    [Theory]
    [InlineData("to 10: 2, 11-20: 0, from 21: 1", "to 10: 2, 11-20: 0, from 21: 1")]
    [InlineData("from 21=1; 11 to 20=0; <=10=2", "to 10: 2, 11-20: 0, from 21: 1")]
    [InlineData("to 10: 1, 11: 0, >= 12: 3", "to 10: 1, 11: 0, from 12: 3")]
    [InlineData("", "")]
    public void Ranges_AreRead(string text, string expected) => Assert.Equal(expected, EarlyWarningService.WriteBands(EarlyWarningService.ReadBands(text, "Pulse", 1)));

    [Theory]
    [InlineData("to 10: 2, 12-20: 0, from 21: 1", "have no points")]
    [InlineData("to 10: 2, 10-20: 0, from 21: 1", "overlap")]
    [InlineData("to 10: 2, 20-11: 0, from 21: 1", "lower value")]
    [InlineData("11-20: 0, from 21: 1", "begin with")]
    [InlineData("to 10: 2, 11-20: 0", "end with")]
    [InlineData("to 10: 2, from 11: 1", "0 points")]
    [InlineData("to 10: 21, from 11: 0", "at most 20")]
    [InlineData("to 10.5: 2, from 11: 0", "whole numbers")]
    [InlineData("10-20", "not understood")]
    [InlineData("to -5: 1, from 6: 0", "not understood")]
    public void WrongRanges_AreRefused(string text, string says) => Assert.Contains(says, Assert.Throws<ClinicalException>(() => EarlyWarningService.ReadBands(text, "Pulse", 1)).Message);

    [Fact]
    public void Temperature_HasOneDecimalPlace()
    {
        var d = EarlyWarningService.Checked(With(s => s.Points["Temperature"] = "to 35.0: 2, 35.1-38.0: 0, from 38.1: 1"));
        int At(decimal t) { var v = Normal(); v.Temperature = t; return EarlyWarningService.Calculate(d, v).Total; }
        Assert.Equal((2, 0, 0, 1), (At(35.04m), At(35.05m), At(38.04m), At(38.05m)));
    }

    private static WarningScaleInput With(Action<WarningScaleInput> change) { var s = Scale(); change(s); return s; }

    [Fact]
    public void WrongScales_AreRefused()
    {
        void No(string says, Action<WarningScaleInput> change) => Assert.Contains(says, Assert.Throws<ClinicalException>(() => EarlyWarningService.Checked(With(change))).Message);
        No("at least two measurements", s => { s.Points = new() { ["Pulse"] = "to 110: 1, from 111: 0" }; s.Consciousness.Clear(); });
        No("all five levels", s => s.Consciousness["Pain"] = null);
        No("\"Alert\" must", s => s.Consciousness["Alert"] = 1);
        No("two to eight", s => s.Steps = s.Steps.Take(1).ToList());
        No("total of 0", s => s.Steps[0].FromTotal = 1);
        No("same total", s => s.Steps[2].FromTotal = 2);
        No("repeated later", s => s.Steps[2].RepeatMinutes = 90);
        No("answered later", s => s.Steps[2].AnswerMinutes = 45);
        No("less severe", s => { s.Steps[2].Severity = "Info"; s.Steps[2].AnswerMinutes = 0; });
        No("needs a time for the answer", s => s.Steps[2].AnswerMinutes = null);
        No("needs an answer is", s => s.Steps[0].AnswerMinutes = 5);
        No("without oxygen", s => s.Points[EarlyWarningService.OnOxygenKey] = "to 90: 1, from 91: 0");
        No("name of its own", s => s.Steps[2].Name = "watch");
        No("what to do", s => s.Steps[1].Instruction = " ");
    }

    // ── Calculation ──
    [Fact]
    public void Score_AddsThePartsAndNamesWhatIsMissing()
    {
        var d = EarlyWarningService.Checked(Scale());
        var v = High();
        v.OnOxygen = true;
        var r = EarlyWarningService.Calculate(d, v);
        Assert.Equal((6, "Urgent"), (r.Total, r.Step.Name));
        Assert.Empty(r.Missing);
        v.Pulse = null;
        v.Consciousness = "";
        r = EarlyWarningService.Calculate(d, v);
        Assert.Equal(new[] { "Pulse", "Consciousness" }, r.Missing);
        Assert.Equal((4, "Watch"), (r.Total, r.Step.Name));
    }

    [Fact]
    public void OneHighMeasurement_IsEnoughForItsStep()
    {
        var input = With(s => { s.Steps[1].FromTotal = 4; });
        var v = Normal();
        Assert.Equal("Usual", EarlyWarningService.Calculate(EarlyWarningService.Checked(input), v).Step.Name);
        v.RespiratoryRate = 31;
        Assert.Equal((3, "Watch"), (EarlyWarningService.Calculate(EarlyWarningService.Checked(input), v).Total, EarlyWarningService.Calculate(EarlyWarningService.Checked(input), v).Step.Name));
    }

    [Fact]
    public void OxygenRangesOfTheirOwn_CountOnlyOnOxygen()
    {
        var d = EarlyWarningService.Checked(With(s => { s.OxygenPoints = 0; s.Points["OxygenSaturation"] = "to 70: 2, from 71: 0"; s.Points[EarlyWarningService.OnOxygenKey] = "to 70: 0, from 71: 3"; }));
        var v = Normal();
        v.OxygenSaturation = 80;
        Assert.Equal(0, EarlyWarningService.Calculate(d, v).Total);
        v.OnOxygen = true;
        Assert.Equal(3, EarlyWarningService.Calculate(d, v).Total);
    }

    [Theory]
    [InlineData("2020-01-31", "2021-01-30", 11)]
    [InlineData("2020-01-31", "2021-01-31", 12)]
    [InlineData("2020-05-10", "2020-05-01", 0)]
    public void Age_InFullMonths(string born, string on, int months) => Assert.Equal(months, EarlyWarningService.Months(DateTime.Parse(born), DateTime.Parse(on)));

    // ── Approval ──
    [Fact]
    public async Task WithoutAnApprovedScale_NothingIsScored()
    {
        var w = await WorldAsync(false);
        await w.Chart.AddVitalsAsync(High());
        await w.Act("Doctor", "first").Warning.ProposeAsync(Scale());
        await w.Chart.AddVitalsAsync(High());
        Assert.Empty(w.Db.EarlyWarningScores);
        Assert.Empty(w.Db.ClinicalAlerts);
        Assert.Empty(w.Db.CareTasks);
    }

    [Fact]
    public async Task AnotherDoctorApproves()
    {
        var w = await WorldAsync(false);
        await Refused(() => w.Act("Nurse").Warning.ProposeAsync(Scale()));
        var id = await w.Act("Doctor", "first").Warning.ProposeAsync(Scale());
        await Refused(() => w.Warning.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Act("Admin", "admin").Warning.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Act("Doctor", "second").Warning.ApproveAsync(id, " ", DateTime.Today.AddYears(1), null));
        await Refused(() => w.Warning.ApproveAsync(id, "Test", null, null));
        await Refused(() => w.Warning.ApproveAsync(id, "Test", DateTime.Today.AddYears(4), null));
        await Refused(() => w.Warning.ProposeAsync(Scale()));
        await w.Warning.ApproveAsync(id, "Test", DateTime.Today.AddYears(1), null);
        Assert.Equal(id, Assert.Single(await w.Warning.InUseAsync()).Id);
        await Refused(() => w.Warning.RejectAsync(id, "Too late"));
    }

    [Fact]
    public async Task TwoScalesForOneAge_AreRefused()
    {
        var w = await WorldAsync(false);
        await ApproveAsync(w, Scale("Children", 0, 16));
        var overlap = await w.Act("Doctor", "first").Warning.ProposeAsync(Scale("Adults", 15));
        Assert.Contains("Children", (await Refused(() => w.Act("Doctor", "second").Warning.ApproveAsync(overlap, "Test", DateTime.Today.AddYears(1), null))).Message);
        await w.Warning.RejectAsync(overlap, "Wrong age");
        await ApproveAsync(w, Scale("Adults", 16));
        var chosen = Scale("Special", 0);
        chosen.OnlyWhenChosen = true;
        await ApproveAsync(w, chosen);
        var inUse = await w.Warning.InUseAsync();
        Assert.Equal("Children", EarlyWarningService.ForAge(inUse, 191)!.Name);
        Assert.Equal("Adults", EarlyWarningService.ForAge(inUse, 192)!.Name);
    }

    [Fact]
    public async Task ANewVersionReplacesTheOldOne_AndTheOldOneCanReturn()
    {
        var w = await WorldAsync();
        var first = w.Db.EarlyWarningScales.Single().Id;
        var changed = Scale("TEST SCALE");
        changed.Points["Pulse"] = "to 110: 1, 111-120: 0, from 121: 2";
        var second = await ApproveAsync(w, changed);
        Assert.Equal(second, Assert.Single(await w.Warning.InUseAsync()).Id);
        await Refused(() => w.Warning.RollBackAsync(second, "Already"));
        await w.Warning.RollBackAsync(first, "Too many alerts");
        var now = Assert.Single(await w.Warning.InUseAsync());
        Assert.Equal((3, "Test"), (now.VersionNumber, now.ApprovingAuthority));
        await Refused(() => w.Warning.EndAsync(first, "Not in use"));
        await w.Warning.EndAsync(now.Id, "Pause");
        Assert.Empty(await w.Warning.InUseAsync()); // no older version returns by itself
        await w.Chart.AddVitalsAsync(High());
        Assert.Empty(w.Db.EarlyWarningScores);
    }

    // ── What follows ──
    [Fact]
    public async Task AHighScore_RaisesAnAlertAndATask()
    {
        var w = await WorldAsync();
        var v = High();
        await w.Chart.AddVitalsAsync(v);
        var s = Last(w);
        Assert.Equal((5, "Urgent", v.RecordedAt.AddMinutes(15)), (s.Total, s.StepName, s.NextDueAt));
        var alert = Assert.Single(w.Db.ClinicalAlerts);
        Assert.Equal((s.ClinicalAlertId, "Critical"), (alert.Id, alert.Severity));
        Assert.Contains("score 5", alert.Message);
        Assert.Equal(("Urgent", s.NextDueAt), (Assert.Single(w.Db.CareTasks).Priority, w.Db.CareTasks.Single().DueAt));
        await Refused(() => w.Act("Nurse", "nurse").Support.AnswerAlertAsync(alert.Id, "Seen"));
        await w.Act("Doctor", "second").Support.AnswerAlertAsync(alert.Id, "Seen the patient");
        Assert.NotEqual(ClinicalAlert.Open, alert.Status);
    }

    [Fact]
    public async Task ALowScore_IsQuiet_AndDoesNotCloseAnOpenAlert()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(Normal(DateTime.Now.AddMinutes(-30)));
        Assert.Empty(w.Db.ClinicalAlerts);
        await w.Chart.AddVitalsAsync(High(DateTime.Now.AddMinutes(-20)));
        await w.Chart.AddVitalsAsync(Normal());
        Assert.Equal(ClinicalAlert.Open, Assert.Single(w.Db.ClinicalAlerts).Status);
        Assert.Equal(new[] { CareTask.Done, CareTask.Done, CareTask.Pending }, w.Db.CareTasks.OrderBy(t => t.Id).Select(t => t.Status));
    }

    [Fact]
    public async Task ANewerAlert_TakesOverWithoutMoreTime()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(High(DateTime.Now.AddMinutes(-9)));
        var first = Last(w);
        first.AnswerBy = DateTime.Now.AddMinutes(-3);
        first.EscalationLevel = 1;
        await w.Db.SaveChangesAsync();
        var watch = Normal();
        watch.RespiratoryRate = 40;
        await w.Chart.AddVitalsAsync(watch);
        var second = Last(w);
        Assert.Equal(first.AnswerBy, second.AnswerBy);
        Assert.Equal((1, true, second.Id), (second.EscalationLevel, second.DoctorAnswers, first.ReplacedById!.Value));
        Assert.Equal(second.ClinicalAlertId, Assert.Single(w.Db.ClinicalAlerts.Where(a => a.Status == ClinicalAlert.Open)).Id);

        // Struck out: the one before applies again.
        await w.Chart.StrikeOutVitalsAsync(watch.Id, "Wrong patient");
        Assert.Equal(first.ClinicalAlertId, Assert.Single(w.Db.ClinicalAlerts.Where(a => a.Status == ClinicalAlert.Open)).Id);
        Assert.Equal(first.NextDueAt, Assert.Single(w.Db.CareTasks.Where(t => t.Status == CareTask.Pending)).DueAt);
        Assert.Equal(first.Id, (await w.Warning.LatestAsync(new[] { 1 }))[1].Id);
    }

    [Fact]
    public async Task OnlyObservationsStruckOut_EndTheAlertAndTheTask()
    {
        var w = await WorldAsync();
        var v = High();
        await w.Chart.AddVitalsAsync(v);
        await w.Chart.StrikeOutVitalsAsync(v.Id, "Wrong patient");
        Assert.Empty(w.Db.ClinicalAlerts.Where(a => a.Status == ClinicalAlert.Open));
        Assert.Equal(CareTask.Cancelled, Assert.Single(w.Db.CareTasks).Status);
        Assert.Equal(0, await w.Warning.EscalateAsync());
    }

    [Fact]
    public async Task ObservationsEnteredLate_OnlyCompleteTheCourse()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(Normal());
        await w.Chart.AddVitalsAsync(High(DateTime.Now.AddHours(-3)));
        Assert.Equal((5, null), (Last(w).Total, Last(w).AnswerBy));
        Assert.Empty(w.Db.ClinicalAlerts);
        Assert.Single(w.Db.CareTasks);
    }

    [Fact]
    public async Task WeightAlone_GivesNoScore()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(new VitalSign { PatientId = 1, RecordedAt = DateTime.Now, WeightKg = 70, Consciousness = "" });
        Assert.Empty(w.Db.EarlyWarningScores);
    }

    [Fact]
    public async Task NoAnswer_LeadsToReminders_UntilSomebodyAnswers()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(High());
        var s = Last(w);
        Assert.Equal(0, await w.Warning.EscalateAsync());
        s.AnswerBy = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Warning.EscalateAsync());
        Assert.Equal(0, await w.Warning.EscalateAsync()); // the next one waits for the same time again
        s.EscalatedAt = DateTime.Now.AddMinutes(-11);
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Warning.EscalateAsync());
        Assert.Equal(2, s.EscalationLevel);
        await w.Support.AnswerAlertAsync(s.ClinicalAlertId!.Value, "Seen the patient");
        s.EscalatedAt = DateTime.Now.AddMinutes(-11);
        s.NextDueAt = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Warning.EscalateAsync()); // the observations are late: said once
        Assert.Equal(0, await w.Warning.EscalateAsync());
        Assert.Equal(2, s.EscalationLevel);
    }

    [Fact]
    public async Task ADoctorCanChooseAnotherScaleOrNone()
    {
        var w = await WorldAsync();
        var special = Scale("Special");
        special.OnlyWhenChosen = true;
        special.Points["Pulse"] = "to 200: 0, from 201: 1";
        special.Points["RespiratoryRate"] = "to 60: 0, from 61: 1";
        await ApproveAsync(w, special);
        await Refused(() => w.Act("Nurse").Warning.ChooseAsync(1, "Special", false, "Test"));
        await Refused(() => w.Act("Doctor").Warning.ChooseAsync(1, "Special", false, ""));
        await Refused(() => w.Warning.ChooseAsync(1, "Unknown", false, "Test"));
        await w.Warning.ChooseAsync(1, "Special", false, "Test");
        await w.Chart.AddVitalsAsync(High(DateTime.Now.AddMinutes(-9)));
        Assert.Equal(0, Last(w).Total);
        await w.Warning.ChooseAsync(1, null, true, "Comfort care");
        Assert.Empty(w.Db.CareTasks.Where(t => t.Status == CareTask.Pending));
        await w.Chart.AddVitalsAsync(High(DateTime.Now.AddMinutes(-5)));
        Assert.Single(w.Db.EarlyWarningScores);
        await w.Warning.EndChoiceAsync(1);
        await w.Chart.AddVitalsAsync(High());
        Assert.Equal(5, Last(w).Total);
        await Refused(() => w.Warning.EndChoiceAsync(1));
    }

    [Fact]
    public async Task APatientWhoIsNotHere_GetsNoScore()
    {
        var w = await WorldAsync();
        w.Db.IPDAdmissions.Single().Status = "Discharged";
        await w.Db.SaveChangesAsync();
        await w.Chart.AddVitalsAsync(High());
        Assert.Empty(w.Db.EarlyWarningScores);
    }

    [Fact]
    public async Task Discharge_EndsTheTaskAndTheReminders()
    {
        var w = await WorldAsync();
        await w.Chart.AddVitalsAsync(High());
        Last(w).AnswerBy = DateTime.Now.AddMinutes(-1);
        var stay = w.Db.IPDAdmissions.Single();
        stay.Status = "Discharged";
        await EarlyWarningService.OnDischargeAsync(w.Db, stay);
        await w.Db.SaveChangesAsync();
        Assert.Equal(CareTask.Cancelled, Assert.Single(w.Db.CareTasks).Status);
        Assert.Equal(0, await w.Warning.EscalateAsync());
    }

    [Fact]
    public async Task AnAlertFromTheEmergencyDepartment_GoesWithThePatientToTheWard()
    {
        var w = await WorldAsync();
        var stay = w.Db.IPDAdmissions.Single();
        stay.Status = "Discharged";
        var visit = new EmergencyVisit { PatientId = 1, VisitNumber = "ED-T", ArrivedAt = DateTime.Now.AddHours(-1), Status = EmergencyVisit.OpenStatuses[0], PresentingComplaint = "Test" };
        w.Db.EmergencyVisits.Add(visit);
        await w.Db.SaveChangesAsync();
        await w.Chart.AddVitalsAsync(High());
        Assert.Equal(EncounterTypes.Emergency, Last(w).EncounterType);
        Assert.Empty(w.Db.CareTasks);
        Last(w).AnswerBy = DateTime.Now.AddMinutes(-1);
        visit.DispositionAt = DateTime.Now;
        await w.Db.SaveChangesAsync();
        Assert.Equal(0, await w.Warning.EscalateAsync()); // went home
        stay.Status = "Admitted";
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Warning.EscalateAsync());
    }
}
