using System.Reflection;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>The rules that keep patients safe: alerts, doses, orders, confidential charts. Medicine names are invented.</summary>
public class ClinicalSafetyTests
{
    /// <summary>An interface whose methods do nothing.</summary>
    public class Silent : DispatchProxy
    {
        public static T Of<T>() where T : class => Create<T, Silent>();
        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var type = method!.ReturnType;
            if (type == typeof(Task)) return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var result = type.GetGenericArguments()[0];
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(result).Invoke(null, new[] { result.IsValueType ? Activator.CreateInstance(result) : null });
            }
            return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
        }
    }

    internal sealed class Person : ClinicalUser
    {
        private readonly string _role, _name;
        public Person(string role, string? name = null) : base(new HttpContextAccessor()) { _role = role; _name = name ?? role; }
        public override string Id => "user-" + _name;
        public override string Email => _role + "@test.local";
        public override string Name => "Test " + _name;
        public override bool IsInRole(string role) => role == _role;
    }

    /// <summary>Knows the people "nurse2", "doctor2" and "pharmacist2" with the password "right".</summary>
    internal sealed class Second : SecondPersonCheck
    {
        public Second(ClinicalStore store) : base(store, null!, null!, null!) { }
        public override Task<Signature> VerifyAsync(SecondPersonInput input, int? hospitalId) =>
            input is { SecondUser: "nurse2" or "doctor2" or "pharmacist2", SecondPassword: "right" }
                ? Task.FromResult(new Signature("id-" + input.SecondUser, input.SecondUser, input.SecondUser == "pharmacist2"))
                : throw new ClinicalException("The second person did not sign.");
    }

    internal sealed class World
    {
        public ApplicationDbContext Db { get; }
        public DecisionSupportService Support { get; private set; } = null!;
        public RuleGovernanceService Rules { get; private set; } = null!;
        public MedicineReferenceService Reference { get; private set; } = null!;
        public ChartService Chart { get; private set; } = null!;
        public OrderService Orders { get; private set; } = null!;
        public MedicationAdministrationService Doses { get; private set; } = null!;
        public OperationsService Operations { get; private set; } = null!;
        public TriageScaleService Triage { get; private set; } = null!;
        public EarlyWarningService Warning { get; private set; } = null!;
        public ControlledMedicineService Controlled { get; private set; } = null!;
        public OrderSetService Sets { get; private set; } = null!;
        public MicrobiologyService Micro { get; private set; } = null!;
        public WaitingListService Waiting { get; private set; } = null!;
        public PatientSmsService Sms { get; private set; } = null!;
        public PortalAccessService Access { get; private set; } = null!;
        public PatientMessageService Letters { get; private set; } = null!;
        public GrowthService Growth { get; private set; } = null!;
        public BedForecastService Forecast { get; private set; } = null!;
        public CareDecisionService Care { get; private set; } = null!;
        public DoseLimitService Limits { get; private set; } = null!;
        public DietService Diet { get; private set; } = null!;
        public PrescriptionSafetyService Prescribing { get; private set; } = null!;
        public DraftService Drafts { get; private set; } = null!;
        public DraftTests.Writer Writer { get; } = new();
        public DraftQueue Queue { get; set; } = new();
        /// <summary>The SMS that would have been sent.</summary>
        public WaitingListTests.Phone Phone { get; } = new();

        public World(string role, MedyxHMS.Services.Implementations.HospitalContext? hospital = null)
        {
            Db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, hospital!);
            Db.Patients.Add(new Patient { Id = 1, PatientId = "P-TEST-1", FirstName = "Synthetic", LastName = "One", Email = "one@test.local", Phone = "0", Gender = "Other", IsActive = true });
            Db.Medicines.Add(new Medicine { Id = 1, Name = "Testamycin 250", GenericName = "testamycin", IsActive = true });
            Db.SaveChanges();
            Act(role);
        }

        public World Act(string role, string? name = null)
        {
            var store = new ClinicalStore(Db, new Person(role, name), Silent.Of<IAuditService>(), Silent.Of<ISystemNotificationService>());
            Support = new DecisionSupportService(store);
            Rules = new RuleGovernanceService(store);
            Triage = new TriageScaleService(store);
            Warning = new EarlyWarningService(store, Support);
            Reference = new MedicineReferenceService(store);
            Chart = new ChartService(store, Support);
            Orders = new OrderService(store, Chart, Support, Silent.Of<ILabService>(), Silent.Of<IRadiologyService>());
            Sets = new OrderSetService(store, Chart, Support, Orders);
            Controlled = new ControlledMedicineService(store, Chart, new Second(store), new MedyxHMS.Services.Implementations.PrescriptionService(Db));
            Doses = new MedicationAdministrationService(store, Chart, Support, Controlled);
            Operations = new OperationsService(store, Chart, Silent.Of<ILabService>(), Silent.Of<IBillingService>(), null!);
            Micro = new MicrobiologyService(store, Chart, Support, Operations, new MedyxHMS.Services.Implementations.LabTraceabilityService(Db, new Microsoft.AspNetCore.Http.HttpContextAccessor()));
            Sms = new PatientSmsService(Db, Phone, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), Microsoft.Extensions.Logging.Abstractions.NullLogger<PatientSmsService>.Instance) { Clock = () => DateTime.Today.AddHours(12) };
            Waiting = new WaitingListService(store, Sms);
            Access = new PortalAccessService(store);
            Letters = new PatientMessageService(store, Chart, Access);
            Growth = new GrowthService(store, Chart);
            Forecast = new BedForecastService(store, Chart);
            Care = new CareDecisionService(store, Chart);
            Limits = new DoseLimitService(store, Chart, Support);
            Diet = new DietService(store, Chart);
            Prescribing = new PrescriptionSafetyService(store, Chart, Support, new MedyxHMS.Services.Implementations.PrescriptionService(Db));
            Drafts = new DraftService(store, Chart, Writer, Queue);
            return this;
        }

        public ClinicalStore Store(string role, string? name = null) => new(Db, new Person(role, name), Silent.Of<IAuditService>(), Silent.Of<ISystemNotificationService>());

        public void Rule(string type, string a, string b = "", bool validated = true, string severity = "Critical", decimal? low = null, decimal? high = null, int? test = null)
        {
            Db.ClinicalRules.Add(new ClinicalRule { RuleType = type, Name = "Test rule", TermA = a, TermB = b, Severity = severity, Message = "Test message.", SourceReference = "Synthetic", LowLimit = low, HighLimit = high, LabTestId = test, IsActive = true, ValidatedAt = validated ? DateTime.Now : null });
            Db.SaveChanges();
        }

        public MedicationOrder Order(string name = "Testamycin 250", string status = MedicationOrder.Active, string times = "08:00,20:00", bool prn = false)
        {
            var order = new MedicationOrder { PatientId = 1, MedicineName = name, GenericName = "", Dose = "1 tablet", Route = "Oral", Frequency = "Twice a day", ScheduleTimes = prn ? "" : times, IsPrn = prn, Status = status, StartAt = DateTime.Today.AddDays(-2) };
            Db.MedicationOrders.Add(order);
            Db.SaveChanges();
            return order;
        }
    }

    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static OrderRequest Medicine(string? reason = null) => new() { PatientId = 1, OrderType = ClinicalOrder.Medication, MedicineId = 1, Dose = "1 tablet", Route = "Oral", Frequency = "Twice a day", ScheduleTimes = "08:00,20:00", ClinicalReason = "Test", OverrideReason = reason };

    // ── Names and numbers ──
    [Theory]
    [InlineData("Testamycin 250mg", "testamycin", true)]
    [InlineData("testamycin", "Testamycin-Forte", true)]
    [InlineData("Testamycin", "Amycin", false)]
    [InlineData("ab", "ab", false)]
    [InlineData("", "testamycin", false)]
    public void Names_MatchOnlyAsWholeWords(string a, string b, bool same) => Assert.Equal(same, DecisionSupportService.NamesMatch(a, b));

    [Theory]
    [InlineData("7.2", "7.2")]
    [InlineData("7,2 mmol/L", "7.2")]
    [InlineData("< 0.5", "0.5")]
    [InlineData("12,500", "12500")]
    [InlineData("-3", "-3")]
    [InlineData("Positive", null)]
    [InlineData("see 7.2", null)]
    public void ResultNumbers_AreReadCorrectly(string text, string? expected) =>
        Assert.Equal(expected == null ? null : decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), DecisionSupportService.ReadNumber(text));

    [Fact]
    public void FreeTextAllergies_WithoutNone() => Assert.Equal(new[] { "Testamycin", "nuts" }, DecisionSupportService.LegacyAllergies("None; Testamycin, nuts / no known allergies"));

    // ── Alerts ──
    [Fact]
    public async Task Allergy_OfTheRegistrationForm_IsCritical()
    {
        var w = new World("Doctor");
        w.Db.Patients.Single().Allergies = "testamycin";
        await w.Db.SaveChangesAsync();
        var finding = Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", "testamycin"));
        Assert.Equal(("Allergy", "Critical", true), (finding.AlertType, finding.Severity, finding.NeedsOverride));
    }

    [Fact]
    public async Task Rules_CountOnlyAfterValidation()
    {
        var w = new World("Doctor");
        w.Order("Otherol 10");
        w.Rule(ClinicalRule.Interaction, "testamycin", "otherol", validated: false);
        Assert.Empty(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null));
        w.Rule(ClinicalRule.Interaction, "otherol", "testamycin");
        Assert.Equal("Interaction", Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null)).AlertType);
    }

    [Fact]
    public async Task SameGroupAsAnAllergy_IsFound()
    {
        var w = new World("Doctor");
        w.Rule(ClinicalRule.DuplicateTherapy, "testamycin, relatamycin");
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Relatamycin", Severity = "Severe" });
        await w.Db.SaveChangesAsync();
        Assert.Contains("same group", Assert.Single(await w.Support.CheckMedicineAsync(1, "Testamycin 250", null)).Message);
    }

    [Fact]
    public async Task CriticalLimits_WorkOnBothSides()
    {
        var w = new World("Doctor");
        w.Rule(ClinicalRule.CriticalResult, "", low: 2, high: 6, test: 5);
        async Task<bool> Critical(string value, int test = 5, string note = "") => (await w.Support.CheckLabResultAsync(new LabResult { LabTestId = test, ResultValue = value, Interpretation = note })).Critical;
        Assert.True(await Critical("1.9"));
        Assert.True(await Critical("6,1"));
        Assert.False(await Critical("6.0"));
        Assert.False(await Critical("9", test: 6));
        Assert.False(await Critical("high"));
        Assert.True(await Critical("4", note: "CRITICAL – phoned"));
    }

    // ── Orders ──
    [Fact]
    public async Task CriticalAlert_NeedsAReason_AndIsKept()
    {
        var w = new World("Doctor");
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Testamycin" });
        await w.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<OverrideNeededException>(() => w.Orders.PlaceAsync(Medicine()));
        Assert.Empty(w.Db.MedicationOrders);

        await w.Orders.PlaceAsync(Medicine("Desensitised, agreed with the patient"));
        var alert = Assert.Single(w.Db.ClinicalAlerts);
        Assert.Equal(ClinicalAlert.Overridden, alert.Status);
        Assert.Contains("Desensitised", alert.AnswerNote);
    }

    [Fact]
    public async Task NurseCannotOverride_AndHerOrderWaitsForADoctor()
    {
        var w = new World("Nurse");
        var order = await w.Orders.PlaceAsync(Medicine());
        Assert.Equal(ClinicalOrder.AwaitingAuthorisation, order.Status);
        Assert.Equal(MedicationOrder.Pending, w.Db.MedicationOrders.Single().Status);
        await Refused(() => w.Orders.AuthoriseAsync(order.Id));
        await Refused(() => w.Orders.PlaceAsync(Medicine("I think it is fine")));

        await w.Act("Doctor").Orders.AuthoriseAsync(order.Id);
        Assert.Equal(MedicationOrder.Active, w.Db.MedicationOrders.Single().Status);
        Assert.Equal("Test Doctor", w.Db.MedicationOrders.Single().PrescriberName);
    }

    [Fact]
    public async Task AStayOfSomebodyElse_IsRefused()
    {
        var w = new World("Doctor");
        foreach (int? stay in new int?[] { null, 999 })
        {
            var order = Medicine(); order.EncounterType = EncounterTypes.Ipd; order.EncounterId = stay;
            await Refused(() => w.Orders.PlaceAsync(order));
            await Refused(() => w.Chart.AddNoteAsync(1, EncounterTypes.Ipd, stay, null, "Note", "Text"));
            await Refused(() => w.Chart.AddVitalsAsync(new VitalSign { PatientId = 1, EncounterType = EncounterTypes.Emergency, EncounterId = stay, Pulse = 80 }));
        }
        Assert.Empty(w.Db.ClinicalOrders);
        Assert.Empty(w.Db.ClinicalNotes);
        Assert.Empty(w.Db.VitalSigns);
    }

    [Fact]
    public async Task OtherRoles_CannotOrder() => await Refused(() => new World("Receptionist").Orders.PlaceAsync(Medicine()));

    [Fact]
    public void Times_AreSortedAndChecked()
    {
        Assert.Equal("08:00,20:00", OrderService.NormaliseTimes("20:00, 8:00;08:00"));
        Assert.Throws<ClinicalException>(() => OrderService.NormaliseTimes("8 in the morning"));
        Assert.Throws<ClinicalException>(() => OrderService.NormaliseTimes("25:00"));
    }

    // ── Doses ──
    [Fact]
    public void DoseSlots_RespectStartEndAndStop()
    {
        var day = new DateTime(2026, 3, 10);
        var order = new MedicationOrder { Status = MedicationOrder.Active, ScheduleTimes = "08:00,20:00", StartAt = day.AddHours(9), EndAt = day.AddDays(1).AddHours(8) };
        Assert.Equal(new[] { day.AddHours(20), day.AddDays(1).AddHours(8) }, MedicationAdministrationService.DueTimes(order, day, day.AddDays(5)));
        order.StoppedAt = day.AddHours(12);
        Assert.Empty(MedicationAdministrationService.DueTimes(order, day, day.AddDays(5)));

        order.StoppedAt = null;
        string State(double hour) => MedicationAdministrationService.Slots(new[] { order }, day, day.AddHours(23), day.AddHours(hour), 60).Single().State;
        Assert.Equal(("Upcoming", "Due", "Due", "Overdue"), (State(18.5), State(19), State(21), State(21.1)));
    }

    // V66: around midnight the ward list counted a dose that today's chart did not show.
    [Fact]
    public void TodaysChart_ShowsOpenDosesAcrossMidnight()
    {
        var day = new DateTime(2026, 3, 10);
        var order = new MedicationOrder { Status = MedicationOrder.Active, ScheduleTimes = "00:10,23:50", StartAt = day.AddDays(-1).AddHours(12) };
        List<DateTime> Shown(DateTime date, DateTime now) => MedicationAdministrationService.DaySlots(new[] { order }, date, now, 60).Select(s => s.DueAt).ToList();
        var late = day.AddMinutes(-10); var early = day.AddMinutes(10); var evening = day.AddHours(23).AddMinutes(50); var next = day.AddDays(1).AddMinutes(10);

        Assert.Equal(new[] { late, early, evening }, Shown(day, day.AddHours(2)));
        Assert.Equal(new[] { early, evening, next }, Shown(day, day.AddHours(23).AddMinutes(55)));
        Assert.Equal(new[] { early, evening }, Shown(day, day.AddDays(3)));

        order.Administrations.Add(new MedicationAdministration { ScheduledAt = late, Outcome = "Given" });
        Assert.Equal(new[] { early, evening }, Shown(day, day.AddHours(2)));
        order.Status = MedicationOrder.Stopped; order.Administrations.Clear();
        Assert.DoesNotContain(late, Shown(day, day.AddHours(2)));
    }

    [Fact]
    public async Task SameDose_IsRecordedOnlyOnce()
    {
        var w = new World("Nurse");
        var order = w.Order(times: "00:00");
        var dose = new ChartDoseRequest { OrderId = order.Id, ScheduledAt = DateTime.Today, Outcome = "Given", ManualCheck = true };
        await w.Doses.ChartAsync(dose);
        Assert.Contains("already been recorded", (await Refused(() => w.Doses.ChartAsync(dose))).Message);
        Assert.Single(w.Db.MedicationAdministrations);
    }

    [Theory]
    [InlineData("P-OTHER", "", "Wrong patient")]
    [InlineData("P-TEST-1", "DOSE2", "Wrong medicine")]
    [InlineData("P-TEST-1", "", "confirm that you checked")]
    public async Task WrongOrMissingBarcode_StopsTheDose(string patient, string label, string message)
    {
        var w = new World("Nurse");
        var order = w.Order(prn: true);
        Assert.Contains(message, (await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", PatientCode = patient, DoseCode = label }))).Message);
        Assert.Empty(w.Db.MedicationAdministrations);
    }

    [Fact]
    public async Task AllergyRecordedLater_StopsTheDose()
    {
        var w = new World("Nurse");
        var order = w.Order(prn: true);
        w.Db.PatientAllergies.Add(new PatientAllergy { PatientId = 1, Substance = "Testamycin" });
        await w.Db.SaveChangesAsync();
        Assert.Contains("Do not give this dose", (await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = "Given", ManualCheck = true }))).Message);
    }

    [Theory]
    [InlineData(MedicationOrder.Pending, "Given", null, "not authorised")]
    [InlineData(MedicationOrder.Stopped, "Given", null, "stopped")]
    [InlineData(MedicationOrder.Active, "Refused", null, "reason")]
    [InlineData(MedicationOrder.Active, "Swallowed", "x", "Outcome")]
    public async Task Dose_IsRefused(string status, string outcome, string? reason, string message)
    {
        var w = new World("Nurse");
        var order = w.Order(status: status, prn: true);
        Assert.Contains(message, (await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, Outcome = outcome, Reason = reason, ManualCheck = true }))).Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FutureDose_CannotBeGiven()
    {
        var w = new World("Nurse");
        var order = w.Order(times: "00:00");
        await Refused(() => w.Doses.ChartAsync(new ChartDoseRequest { OrderId = order.Id, ScheduledAt = DateTime.Today.AddDays(2), Outcome = "Given", ManualCheck = true }));
    }

    // ── Confidential charts ──
    [Fact]
    public async Task ConfidentialChart_OpensOnlyWithAReason_AndForALimitedTime()
    {
        var w = new World("Doctor");
        w.Db.PatientRestrictions.Add(new PatientRestriction { PatientId = 1, IsActive = true, SetBy = "Somebody else", Reason = "Test" });
        await w.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => w.Chart.RequireAccessAsync(1));
        await Refused(() => w.Chart.GrantEmergencyAccessAsync(1, " "));
        await w.Chart.GrantEmergencyAccessAsync(1, "Unconscious patient in the emergency department");
        await w.Chart.RequireAccessAsync(1);

        var grant = w.Db.EmergencyAccessGrants.Single();
        Assert.True(grant.ExpiresAt > DateTime.Now);
        grant.ExpiresAt = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => w.Chart.RequireAccessAsync(1));
    }

    // ── Laboratory control, claims, roster, forms ──
    [Theory]
    [InlineData(2, "In control")]
    [InlineData(-2.1, "Warning")]
    [InlineData(3.01, "Rejected")]
    public void QualityControl_IsJudgedByDeviation(double z, string outcome) => Assert.Equal(outcome, OperationsService.QcOutcome((decimal)z));

    [Fact]
    public void Claims_HaveNoShortcutToSettled() =>
        Assert.Equal(new[] { "Approved" }, OperationsService.ClaimSteps.Where(s => s.Value.Contains("Settled")).Select(s => s.Key));

    [Fact]
    public async Task Claim_CannotBeApprovedAboveTheClaimedAmount()
    {
        var w = new World("Accountant");
        w.Db.TpaClaims.Add(new TpaClaim { Id = 1, ClaimNumber = "T1", PatientId = 1, Status = "Submitted", ClaimedAmount = 100 });
        await w.Db.SaveChangesAsync();
        await Refused(() => w.Operations.MoveClaimAsync(1, "Settled", 50, null));
        await Refused(() => w.Operations.MoveClaimAsync(1, "Approved", 101, null));
        await Refused(() => w.Operations.MoveClaimAsync(1, "Rejected", null, " "));
        await w.Operations.MoveClaimAsync(1, "Approved", 80, null);
        await Refused(() => w.Operations.MoveClaimAsync(1, "Settled", 81, null));
        await w.Operations.MoveClaimAsync(1, "Settled", 80, null);
        Assert.Equal("Settled", w.Db.TpaClaims.Single().Status);
    }

    [Fact]
    public void NightShift_BelongsToTheEveningItStarted()
    {
        var shifts = new[] { new RosterShift { Name = "Day", StartTime = TimeSpan.FromHours(7), EndTime = TimeSpan.FromHours(19) }, new RosterShift { Name = "Night", StartTime = TimeSpan.FromHours(19), EndTime = TimeSpan.FromHours(7) } };
        var day = new DateTime(2026, 3, 10);
        Assert.Equal(("Night", day), NursingService.CurrentShift(shifts, day.AddHours(23)));
        Assert.Equal(("Night", day), NursingService.CurrentShift(shifts, day.AddDays(1).AddHours(3)));
        Assert.Equal(("Day", day), NursingService.CurrentShift(shifts, day.AddHours(7)));
    }

    [Fact]
    public void ClinicalForms_CheckEveryAnswer()
    {
        var form = ClinicalFormCatalog.Find("ot-checklist")!;
        Assert.Throws<ClinicalException>(() => ChartService.Validate(form, new Dictionary<string, string?>()));
        var choice = form.Fields.First(f => f.Type is FieldType.Select or FieldType.YesNo);
        Assert.Throws<ClinicalException>(() => ChartService.Validate(form, new Dictionary<string, string?> { [choice.Key] = "<script>" }));
    }
}
