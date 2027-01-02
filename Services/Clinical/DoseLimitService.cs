using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Dose limits of the hospital (entered by one pharmacist or doctor, approved by another), kidney values, and the
// check of a patient's orders against them.
namespace MedyxHMS.Services.Clinical
{
    public sealed record DoseFact(decimal Value, DateTime On, string From);
    public sealed record DosePage(Patient Patient, DoseFact? Weight, DoseFact? Kidney, int WeightDays, int KidneyDays, List<KidneyValue> Entered, List<(MedicationOrder Order, List<CheckFinding> Findings, bool HasLimit)> Medicines, int LimitsInForce);

    public partial class DecisionSupportService
    {
        public const string WeightDays = "Dose:WeightDays", ChildWeightDays = "Dose:ChildWeightDays", KidneyDays = "Dose:KidneyDays", KidneyTest = "Dose:KidneyLabTestId";

        public Task<List<DoseLimit>> DoseLimitsInForceAsync() => _db.DoseLimits.AsNoTracking().Where(l => l.Status == DoseLimit.Approved).ToListAsync();

        public static double? AgeInMonths(Patient p) => p.DateOfBirth.Year < 1900 || p.DateOfBirth.Date > DateTime.Today ? null : GrowthService.AgeMonths(p.DateOfBirth, DateTime.Today);

        public async Task<int> WeightAgeLimitAsync(double? months) => Math.Clamp(months < 216 ? await _store.IntSettingAsync(ChildWeightDays, 30) : await _store.IntSettingAsync(WeightDays, 180), 1, 3650);

        /// <summary>The newest weight from the vital signs or the growth page.</summary>
        public async Task<DoseFact?> LastWeightAsync(int patientId)
        {
            var vital = await _db.VitalSigns.AsNoTracking().Where(v => v.PatientId == patientId && !v.IsStruckOut && v.WeightKg > 0).OrderByDescending(v => v.RecordedAt).ThenByDescending(v => v.Id).FirstOrDefaultAsync();
            var growth = await _db.GrowthMeasurements.AsNoTracking().Where(g => g.PatientId == patientId && !g.IsStruckOut && g.WeightKg > 0).OrderByDescending(g => g.MeasuredOn).ThenByDescending(g => g.Id).FirstOrDefaultAsync();
            if (growth != null && (vital == null || growth.MeasuredOn.Date > vital.RecordedAt.Date)) return new(growth.WeightKg!.Value, growth.MeasuredOn, "growth page");
            return vital == null ? null : new(vital.WeightKg!.Value, vital.RecordedAt, "vital signs");
        }

        /// <summary>The newest kidney value: entered by hand, or from the laboratory test the hospital has chosen.</summary>
        public async Task<DoseFact?> LastKidneyAsync(int patientId)
        {
            var hand = await _db.KidneyValues.AsNoTracking().Where(k => k.PatientId == patientId && !k.IsStruckOut).OrderByDescending(k => k.MeasuredOn).ThenByDescending(k => k.Id).FirstOrDefaultAsync();
            var byHand = hand == null ? null : new DoseFact(hand.Value, hand.MeasuredOn, hand.Method);
            var test = await _store.IntSettingAsync(KidneyTest, 0);
            if (test == 0) return byHand;
            // A value of another hospital of the group counts too.
            var results = await _db.LabResults.IgnoreQueryFilters().AsNoTracking().Where(r => r.PatientId == patientId && r.LabTestId == test && r.Status == "Completed")
                .OrderByDescending(r => r.CollectedAt ?? r.ResultDate ?? r.OrderDate).ThenByDescending(r => r.Id).Take(5).ToListAsync();
            var lab = results.Select(r => (Result: r, Value: ReadNumber(r.ResultValue))).Where(r => r.Value is >= 0 and < 1000)
                // "< 15" is below a limit of 15.
                .Select(r => new DoseFact(r.Value!.Value - (r.Result.ResultValue.TrimStart().StartsWith('<') ? 0.01m : 0), r.Result.CollectedAt ?? r.Result.ResultDate ?? r.Result.OrderDate, "laboratory")).FirstOrDefault();
            return lab == null ? byHand : byHand == null || lab.On.Date >= byHand.On.Date ? lab : byHand;
        }

        private async Task<DosePatient> DosePatientAsync(int patientId)
        {
            var patient = await _db.Patients.AsNoTracking().FirstAsync(p => p.Id == patientId);
            var age = AgeInMonths(patient);
            var (weight, kidney) = (await LastWeightAsync(patientId), await LastKidneyAsync(patientId));
            var kidneyDays = Math.Clamp(await _store.IntSettingAsync(KidneyDays, 90), 1, 3650);
            return new(weight != null && weight.On >= DateTime.Today.AddDays(-await WeightAgeLimitAsync(age)) ? weight.Value : null, kidney != null && kidney.On >= DateTime.Today.AddDays(-kidneyDays) ? kidney.Value : null, age);
        }

        private async Task<List<DoseCase>> CasesAsync(IReadOnlyCollection<MedicationOrder> orders)
        {
            var ids = orders.Select(o => o.MedicineId).Where(i => i != null).Distinct().ToList();
            var strengths = await _db.Medicines.IgnoreQueryFilters().AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Strength);
            return orders.Select(o => new DoseCase(Label(o), o.GenericName, strengths.GetValueOrDefault(o.MedicineId ?? 0) ?? "", o.Dose, o.Route,
                o.IsPrn ? Dosing.TimesADay(o.Frequency) : o.ScheduleTimes.Split(',', StringSplitOptions.RemoveEmptyEntries).Length is > 0 and var n ? n : null)).ToList();
        }

        /// <summary>Compares the dose with the limits of the hospital. Without approved limits nothing is checked.</summary>
        /// <param name="together">Medicines that are ordered in the same step and are not saved yet.</param>
        public async Task<List<CheckFinding>> CheckDoseAsync(int patientId, MedicationOrder order, IReadOnlyCollection<MedicationOrder>? together = null)
        {
            var limits = (await DoseLimitsInForceAsync()).Where(l => Dosing.IsFor(l, order.MedicineName, order.GenericName)).ToList();
            if (limits.Count == 0) return new();
            var now = DateTime.Now;
            var active = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.PatientId == patientId && o.Id != order.Id && (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending) && (o.EndAt == null || o.EndAt > now)).ToListAsync();
            active.AddRange(await CurrentPrescriptionsAsync(patientId));
            if (together != null) active.AddRange(together.Where(o => o != order));
            var mine = (await CasesAsync(new[] { order }))[0] with { Name = order.MedicineName };
            return Dosing.Check(limits, mine, await DosePatientAsync(patientId), await CasesAsync(active));
        }

        /// <summary>After a new weight or kidney value: an alert for every active medicine whose dose is now above a limit.</summary>
        public async Task<int> RecheckDosesAsync(int patientId)
        {
            if (!await _db.DoseLimits.AnyAsync(l => l.Status == DoseLimit.Approved)) return 0;
            var now = DateTime.Now;
            var orders = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking().Where(o => o.PatientId == patientId && o.Status == MedicationOrder.Active && (o.EndAt == null || o.EndAt > now)).ToListAsync();
            var raised = 0;
            foreach (var order in orders)
                foreach (var finding in (await CheckDoseAsync(patientId, order)).Where(f => f.AlertType == Dosing.Exceeded))
                {
                    var message = ClinicalStore.Cut(finding.Message, 1500);
                    // What a doctor has already decided about the same amount is not asked again.
                    if (await _db.ClinicalAlerts.IgnoreQueryFilters().AnyAsync(a => a.SourceType == "MedicationOrder" && a.SourceId == order.Id && a.AlertType == Dosing.Exceeded && a.Message.EndsWith(message))) continue;
                    await RaiseAsync(patientId, order.HospitalId, finding with { Message = message }, "MedicationOrder", order.Id);
                    raised++;
                }
            return raised;
        }

        /// <summary>For an as-needed dose: what was given in the last 24 hours with this dose is above a limit. Null: no limit, or not above it.</summary>
        public async Task<string?> DayTotalAsync(MedicationOrder order, string doseGiven, DateTime now)
        {
            var limits = (await DoseLimitsInForceAsync()).Where(l => Dosing.IsFor(l, order.MedicineName, order.GenericName)).ToList();
            if (limits.Count == 0) return null;
            var since = now.AddHours(-24);
            var given = await _db.MedicationAdministrations.IgnoreQueryFilters().AsNoTracking().Include(a => a.MedicationOrder)
                .Where(a => a.MedicationOrder.PatientId == order.PatientId && a.Outcome == "Given" && a.AdministeredAt > since).ToListAsync();
            var others = new List<DoseCase>();
            foreach (var g in given)
            {
                var copy = new MedicationOrder { Id = g.MedicationOrderId, MedicineId = g.MedicationOrder.MedicineId, MedicineName = g.MedicationOrder.MedicineName, GenericName = g.MedicationOrder.GenericName, Dose = g.DoseGiven, Route = g.MedicationOrder.Route, ScheduleTimes = "x" };
                others.Add((await CasesAsync(new[] { copy }))[0]);
            }
            var mine = (await CasesAsync(new[] { order }))[0] with { Dose = doseGiven, PerDay = 1 };
            return Dosing.Check(limits, mine, await DosePatientAsync(order.PatientId), others).FirstOrDefault(f => f.AlertType == Dosing.Exceeded && f.Message.Contains("in 24 hours"))?.Message;
        }
    }

    public class DoseLimitService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public DoseLimitService(ClinicalStore store, ChartService chart, DecisionSupportService support)
        {
            (_store, _chart, _support) = (store, chart, support);
            _db = store.Db;
        }

        private void RequireExpert()
        {
            if (!User.IsDoctor && !User.IsInRole("Pharmacist")) throw new ClinicalException("Only a pharmacist or a doctor can do this.");
        }

        public async Task<int> ProposeAsync(DoseLimit input)
        {
            RequireExpert();
            var limit = new DoseLimit
            {
                Substance = ClinicalStore.Required(input.Substance, "The substance", 200), Route = string.IsNullOrWhiteSpace(input.Route) ? "" : ClinicalStore.OneOf(input.Route, "Route", MedicationOrder.Routes),
                Unit = ClinicalStore.OneOf(input.Unit, "Unit", Dosing.Units), FromMonths = input.FromMonths, UntilMonths = input.UntilMonths, KidneyBelow = input.KidneyBelow, Avoid = input.Avoid,
                MaxSingle = input.Avoid ? null : input.MaxSingle, MaxDaily = input.Avoid ? null : input.MaxDaily, MaxSinglePerKg = input.Avoid ? null : input.MaxSinglePerKg, MaxDailyPerKg = input.Avoid ? null : input.MaxDailyPerKg,
                Severity = ClinicalStore.OneOf(input.Severity, "Kind of alert", "Critical", "Warning"), Advice = ClinicalStore.Optional(input.Advice, "The advice", 500), Source = ClinicalStore.Required(input.Source, "The source", 500),
                ReplacesId = input.ReplacesId, EnteredByUserId = User.Id, EnteredBy = User.Name
            };
            if (limit.Substance.Trim().Length < 3) throw new ClinicalException("Write the whole name of the substance.");
            var amounts = new[] { limit.MaxSingle, limit.MaxDaily, limit.MaxSinglePerKg, limit.MaxDailyPerKg };
            if (!limit.Avoid && amounts.All(a => a == null)) throw new ClinicalException("Enter at least one highest dose, or tick that the medicine should not be used.");
            if (amounts.Any(a => a is <= 0 or > 10_000_000)) throw new ClinicalException("A highest dose must be more than 0.");
            if (amounts.Any(a => a != null && decimal.Round(a.Value, 4) != a)) throw new ClinicalException("Use at most four digits after the point, or a smaller unit.");
            if (limit.MaxSingle > limit.MaxDaily || limit.MaxSinglePerKg > limit.MaxDailyPerKg) throw new ClinicalException("The highest dose of a day cannot be lower than the highest single dose.");
            if (limit.FromMonths is < 0 or > 1800 || limit.UntilMonths is < 1 or > 1800 || limit.FromMonths >= limit.UntilMonths) throw new ClinicalException("Check the ages: they are in months, and \"from\" comes before \"until\".");
            if (limit.KidneyBelow is <= 0 or > 200) throw new ClinicalException("The kidney value must be between 1 and 200 mL/min.");
            if (limit.ReplacesId != null && !await _db.DoseLimits.AnyAsync(l => l.Id == limit.ReplacesId && l.Status == DoseLimit.Approved)) throw new ClinicalException("The limit you want to change is not in use any more.");
            _db.DoseLimits.Add(limit);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "DoseLimit", limit.Id, $"{limit.Substance}, {Dosing.Who(limit)}");
            return limit.Id;
        }

        private static bool SamePatients(DoseLimit a, DoseLimit b) => a.Substance.Equals(b.Substance, StringComparison.OrdinalIgnoreCase) && a.Route == b.Route && a.KidneyBelow == b.KidneyBelow
            && (a.FromMonths ?? 0) < (b.UntilMonths ?? int.MaxValue) && (b.FromMonths ?? 0) < (a.UntilMonths ?? int.MaxValue);

        public async Task DecideAsync(int id, bool approve, DateTime? reviewOn, string? note)
        {
            RequireExpert();
            var limit = await _db.DoseLimits.FindAsync(id) ?? throw new ClinicalException("The limit was not found.");
            if (limit.Status != DoseLimit.Draft) throw new ClinicalException("This limit has already been decided.");
            if (approve && limit.EnteredByUserId == User.Id) throw new ClinicalException("Another pharmacist or doctor must approve a limit you entered.");
            limit.DecisionNote = approve ? ClinicalStore.Optional(note, "The note", 500) : ClinicalStore.Required(note, "A reason", 500);
            if (approve)
            {
                if (reviewOn == null || reviewOn <= DateTime.Today || reviewOn > DateTime.Today.AddYears(3)) throw new ClinicalException("Enter the date of the next review, within three years.");
                limit.ReviewOn = reviewOn.Value.Date;
                var old = limit.ReplacesId == null ? null : await _db.DoseLimits.FindAsync(limit.ReplacesId);
                if (old is { Status: DoseLimit.Approved }) End(old, $"Replaced by limit {limit.Id}.");
                var twin = (await _db.DoseLimits.Where(l => l.Status == DoseLimit.Approved && l.Id != limit.ReplacesId).ToListAsync()).FirstOrDefault(l => SamePatients(l, limit));
                if (twin != null) { _db.ChangeTracker.Clear(); throw new ClinicalException($"Limit {twin.Id} for {twin.Substance} ({Dosing.Who(twin)}) is already in use for the same patients. Change that one, or end it first."); }
            }
            (limit.Status, limit.DecidedBy, limit.DecidedAt) = (approve ? DoseLimit.Approved : DoseLimit.Rejected, User.Name, DateTime.Now);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(approve ? "VALIDATE" : "REJECT", "DoseLimit", id, $"{limit.Substance}, {Dosing.Who(limit)}. {limit.DecisionNote}");
        }

        private void End(DoseLimit limit, string reason) => (limit.Status, limit.EndedBy, limit.EndedAt, limit.EndReason) = (DoseLimit.Ended, User.Name, DateTime.Now, reason);

        public async Task EndAsync(int id, string? reason)
        {
            RequireExpert();
            var limit = await _db.DoseLimits.FindAsync(id) ?? throw new ClinicalException("The limit was not found.");
            if (limit.Status != DoseLimit.Approved) throw new ClinicalException("This limit is not in use.");
            End(limit, ClinicalStore.Required(reason, "A reason", 500));
            await _db.SaveChangesAsync();
            await _store.AuditAsync("END", "DoseLimit", id, $"{limit.Substance}: {limit.EndReason}");
        }

        /// <summary>The laboratory test whose result is the kidney value of a patient. 0: none.</summary>
        public async Task SetKidneyTestAsync(int testId)
        {
            RequireExpert();
            if (testId != 0 && !await _db.LabTests.AnyAsync(t => t.Id == testId && t.IsActive)) throw new ClinicalException("Choose a laboratory test.");
            var setting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == DecisionSupportService.KidneyTest);
            if (setting == null) _db.Settings.Add(setting = new Setting { Key = DecisionSupportService.KidneyTest, Type = "int", Category = "Clinical", Description = "Laboratory test whose result is the kidney value.", IsSystem = true, CreatedDate = DateTime.Now });
            setting.Value = testId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            setting.ModifiedBy = ClinicalStore.Cut(User.Name, 100);
            setting.ModifiedDate = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Setting", setting.Key, $"Kidney value from laboratory test {testId}");
        }

        public async Task<int> AddKidneyAsync(int patientId, decimal value, DateTime? on, string? method)
        {
            if (!User.IsClinician) RequireExpert();
            await _chart.RequireAccessAsync(patientId);
            if (value is <= 0 or > 300) throw new ClinicalException("The kidney value must be between 1 and 300 mL/min. The creatinine itself does not belong here.");
            var day = (on ?? DateTime.Today).Date;
            if (day > DateTime.Today || day < DateTime.Today.AddYears(-1)) throw new ClinicalException("The day must be within the last year and not in the future.");
            var entry = new KidneyValue { PatientId = patientId, Value = decimal.Round(value, 2), MeasuredOn = day, Method = ClinicalStore.OneOf(method, "Method", KidneyValue.Methods), RecordedBy = User.Name };
            _db.KidneyValues.Add(entry);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "KidneyValue", entry.Id, $"Patient {patientId}");
            return await _support.RecheckDosesAsync(patientId);
        }

        public async Task StrikeOutKidneyAsync(int id, string? reason)
        {
            if (!User.IsClinician) RequireExpert();
            var entry = await _db.KidneyValues.FindAsync(id) ?? throw new ClinicalException("The value was not found.");
            await _chart.RequireAccessAsync(entry.PatientId);
            if (entry.IsStruckOut) throw new ClinicalException("This value is already struck out.");
            (entry.StrikeOutReason, entry.IsStruckOut, entry.StruckOutBy) = (ClinicalStore.Required(reason, "A reason", 300), true, User.Name);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("STRIKE_OUT", "KidneyValue", id, entry.StrikeOutReason);
            await _support.RecheckDosesAsync(entry.PatientId);
        }

        public async Task<DosePage> PageAsync(int patientId)
        {
            await _chart.RequireAccessAsync(patientId);
            var patient = await _db.Patients.AsNoTracking().FirstAsync(p => p.Id == patientId);
            var limits = await _support.DoseLimitsInForceAsync();
            var now = DateTime.Now;
            var rows = new List<(MedicationOrder, List<CheckFinding>, bool)>();
            foreach (var o in await _db.MedicationOrders.AsNoTracking().Where(o => o.PatientId == patientId && (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending) && (o.EndAt == null || o.EndAt > now)).OrderBy(o => o.MedicineName).ToListAsync())
                rows.Add((o, await _support.CheckDoseAsync(patientId, o), limits.Any(l => Dosing.IsFor(l, o.MedicineName, o.GenericName))));
            return new(patient, await _support.LastWeightAsync(patientId), await _support.LastKidneyAsync(patientId), await _support.WeightAgeLimitAsync(DecisionSupportService.AgeInMonths(patient)),
                Math.Clamp(await _store.IntSettingAsync(DecisionSupportService.KidneyDays, 90), 1, 3650), await _db.KidneyValues.AsNoTracking().Where(k => k.PatientId == patientId).OrderByDescending(k => k.MeasuredOn).ThenByDescending(k => k.Id).Take(50).ToListAsync(), rows, limits.Count);
        }
    }
}
