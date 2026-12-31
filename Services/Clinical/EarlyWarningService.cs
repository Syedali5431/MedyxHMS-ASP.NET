using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Early warning score. The hospital enters the scale it has adopted; a second doctor approves it. Each set of
// observations of a patient on a ward or in the emergency department then gets its score, the step that follows from it,
// an alert that has to be answered in time, and a task to repeat the observations.
namespace MedyxHMS.Services.Clinical
{
    public sealed record WarningBand(decimal? From, decimal? To, int Points);
    /// <summary>What happens from a total, or from one single measurement with many points.</summary>
    public sealed record WarningStep(int FromTotal, int? FromSingle, string Name, string Severity, string Instruction, int RepeatMinutes, int AnswerMinutes, bool DoctorAnswers);
    public sealed record WarningPart(string Name, string Value, int Points);

    public sealed class WarningDefinition
    {
        public Dictionary<string, List<WarningBand>> Measurements { get; set; } = new();
        public int OxygenPoints { get; set; }
        /// <summary>Points for Alert, Confused, Voice, Pain, Unresponsive. Empty when the scale does not use it.</summary>
        public Dictionary<string, int> Consciousness { get; set; } = new();
        public List<WarningStep> Steps { get; set; } = new();
    }

    public sealed record WarningResult(int Total, int HighestSingle, List<WarningPart> Parts, List<string> Missing, int Level, WarningStep Step);

    /// <summary>The form of a draft. Points are typed as text, for example "to 10: 2, 11-20: 0, from 21: 1".</summary>
    public sealed class WarningScaleInput
    {
        public string? Name { get; set; }
        public decimal? FromYears { get; set; }
        public decimal? BelowYears { get; set; }
        public bool OnlyWhenChosen { get; set; }
        public Dictionary<string, string?> Points { get; set; } = new();
        public int OxygenPoints { get; set; }
        public Dictionary<string, int?> Consciousness { get; set; } = new();
        public List<WarningStepInput> Steps { get; set; } = new();
        public string? Source { get; set; }
        public string? Reason { get; set; }
    }

    public sealed class WarningStepInput
    {
        public int? FromTotal { get; set; }
        public int? FromSingle { get; set; }
        public string? Name { get; set; }
        public string? Severity { get; set; }
        public string? Instruction { get; set; }
        public int? RepeatMinutes { get; set; }
        public int? AnswerMinutes { get; set; }
        public bool DoctorAnswers { get; set; }
    }

    /// <summary>One patient of the list with the newest score.</summary>
    public sealed record WarningPatient(Patient Patient, string EncounterType, int EncounterId, string Place, EarlyWarningScore? Score, EarlyWarningChoice? Choice, string? ScaleName, bool Waiting);

    public sealed record WarningPanel(int? AdmissionId, List<EarlyWarningScore> Scores, EarlyWarningScale? Scale, EarlyWarningChoice? Choice, List<EarlyWarningScale> InUse, ClinicalAlert? Waiting);

    public class EarlyWarningService
    {
        public const string AlertSource = "EarlyWarningScore";
        public const string AlertType = "Early warning score";
        public const string TaskTitle = "Repeat the observations (early warning score)";
        public const string OnOxygenKey = "OxygenSaturationOnOxygen";
        /// <summary>Key, label and smallest step of each measurement.</summary>
        public static readonly (string Key, string Label, decimal Unit)[] Measures =
        {
            ("RespiratoryRate", "Respirations (/min)", 1), ("OxygenSaturation", "Oxygen saturation (%)", 1), (OnOxygenKey, "Oxygen saturation while on oxygen (%)", 1),
            ("SystolicBp", "Systolic BP (mmHg)", 1), ("Pulse", "Pulse (/min)", 1), ("Temperature", "Temperature (°C)", 0.1m)
        };
        public static readonly string[] Levels = { "Alert", "Confused", "Voice", "Pain", "Unresponsive" };
        public static readonly string[] Severities = { "Info", "Warning", "Critical" };
        private const string Replaced = "Replaced by a newer score";

        private readonly ClinicalStore _store;
        private readonly DecisionSupportService _support;
        private readonly ApplicationDbContext _db;

        public EarlyWarningService(ClinicalStore store, DecisionSupportService support)
        {
            _store = store;
            _support = support;
            _db = store.Db;
        }

        // ── Points as text ───────────────────────────────────────
        /// <summary>Reads "to 10: 2, 11-20: 0, from 21: 1". Every possible value must have points, exactly once.</summary>
        public static List<WarningBand> ReadBands(string? text, string label, decimal unit)
        {
            var bands = new List<WarningBand>();
            ClinicalException Wrong(string what) => new($"{label}: {what}");
            foreach (var part in (text ?? "").Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                const string number = @"(\d{1,3}(?:\.\d)?)";
                var m = Regex.Match(part, $@"^(?:(?<to>to|<=|≤)\s*{number}|(?<from>from|>=|≥)\s*{number}|{number}\s*(?:-|–|to)\s*{number}|{number})\s*[:=]\s*(?<p>\d{{1,2}})$", RegexOptions.IgnoreCase);
                if (!m.Success) throw Wrong($"\"{ClinicalStore.Cut(part, 40)}\" was not understood. Write for example: to 10: 2, 11-20: 0, from 21: 1");
                decimal Number(int g) => decimal.Parse(m.Groups[g].Value, CultureInfo.InvariantCulture);
                var points = int.Parse(m.Groups["p"].Value, CultureInfo.InvariantCulture);
                bands.Add(m.Groups["to"].Success ? new(null, Number(1), points) : m.Groups["from"].Success ? new(Number(2), null, points)
                    : m.Groups[5].Success ? new(Number(5), Number(5), points) : new(Number(3), Number(4), points));
            }
            if (bands.Count == 0) return bands;
            if (bands.SelectMany(b => new[] { b.From, b.To }).Any(n => n != null && n % unit != 0)) throw Wrong(unit == 1 ? "use whole numbers." : "use at most one decimal place.");
            if (bands.Any(b => b.Points > 20)) throw Wrong("a measurement can have at most 20 points.");
            if (bands.Any(b => b.From > b.To)) throw Wrong("write the lower value of a range first.");
            bands = bands.OrderBy(b => b.From ?? decimal.MinValue).ToList();
            if (bands[0].From != null) throw Wrong("begin with \"to\", so that very low values have points too.");
            if (bands[^1].To != null) throw Wrong("end with \"from\", so that very high values have points too.");
            foreach (var (a, b) in bands.Zip(bands.Skip(1)))
            {
                if (a.To == null || b.From == null || b.From <= a.To) throw Wrong("two ranges overlap.");
                if (b.From != a.To + unit) throw Wrong($"values between {a.To:0.#} and {b.From:0.#} have no points.");
            }
            if (bands.All(b => b.Points > 0)) throw Wrong("one range must have 0 points.");
            return bands;
        }

        public static string WriteBands(IEnumerable<WarningBand> bands) => string.Join(", ", bands.Select(b => Range(b) + ": " + b.Points));

        public static string Range(WarningBand b)
        {
            static string N(decimal? n) => n!.Value.ToString("0.#", CultureInfo.InvariantCulture);
            return b.From == null ? "to " + N(b.To) : b.To == null ? "from " + N(b.From) : b.From == b.To ? N(b.From) : $"{N(b.From)}-{N(b.To)}";
        }

        public static WarningDefinition Read(EarlyWarningScale scale) => JsonSerializer.Deserialize<WarningDefinition>(scale.Definition) ?? new();
        public static List<WarningPart> ReadParts(EarlyWarningScore score) => JsonSerializer.Deserialize<List<WarningPart>>(score.Parts) ?? new();

        /// <summary>The whole scale, or a refusal that names what is wrong.</summary>
        public static WarningDefinition Checked(WarningScaleInput input)
        {
            var d = new WarningDefinition();
            foreach (var (key, label, unit) in Measures)
            {
                var bands = ReadBands(input.Points.GetValueOrDefault(key), label, unit);
                if (bands.Count > 0) d.Measurements[key] = bands;
            }
            if (d.Measurements.ContainsKey(OnOxygenKey) && !d.Measurements.ContainsKey("OxygenSaturation")) throw new ClinicalException("Enter the points for the oxygen saturation without oxygen too.");
            if (input.OxygenPoints is < 0 or > 20) throw new ClinicalException("The points for oxygen must be from 0 to 20.");
            d.OxygenPoints = input.OxygenPoints;
            var given = Levels.Where(l => input.Consciousness.GetValueOrDefault(l) != null).ToList();
            if (given.Count is > 0 and < 5) throw new ClinicalException("Enter points for all five levels of consciousness, or for none.");
            foreach (var l in given) d.Consciousness[l] = input.Consciousness[l] is >= 0 and <= 20 ? input.Consciousness[l]!.Value : throw new ClinicalException("The points for consciousness must be from 0 to 20.");
            if (d.Consciousness.Count > 0 && d.Consciousness["Alert"] != 0) throw new ClinicalException("\"Alert\" must have 0 points.");
            if (d.Measurements.Count + (d.Consciousness.Count > 0 ? 1 : 0) < 2) throw new ClinicalException("A scale needs at least two measurements.");

            foreach (var s in input.Steps.Where(s => !string.IsNullOrWhiteSpace(s.Name) || s.FromTotal != null || !string.IsNullOrWhiteSpace(s.Instruction)))
            {
                var name = ClinicalStore.Required(s.Name, "The name of each step", 80);
                if (s.FromTotal is null or < 0 or > 200) throw new ClinicalException($"{name}: enter the total from which the step applies.");
                if (s.FromSingle is < 1 or > 20) throw new ClinicalException($"{name}: the points of one measurement must be from 1 to 20.");
                if (s.RepeatMinutes is null or < 5 or > 10080) throw new ClinicalException($"{name}: repeat the observations after 5 minutes to 7 days.");
                if (s.AnswerMinutes is < 0 or > 1440) throw new ClinicalException($"{name}: the time for the answer must be from 0 to 1440 minutes.");
                var severity = ClinicalStore.OneOf(s.Severity, "Severity", Severities);
                if (severity == "Info" && s.AnswerMinutes > 0) throw new ClinicalException($"{name}: a step that needs an answer is a Warning or Critical.");
                if (severity == "Critical" && (s.AnswerMinutes ?? 0) == 0) throw new ClinicalException($"{name}: a critical step needs a time for the answer.");
                d.Steps.Add(new(s.FromTotal.Value, s.FromSingle, name, severity, ClinicalStore.Required(s.Instruction, $"{name}: what to do", 1000), s.RepeatMinutes.Value, s.AnswerMinutes ?? 0, s.DoctorAnswers && s.AnswerMinutes > 0));
            }
            if (d.Steps.Count is < 2 or > 8) throw new ClinicalException("A scale needs two to eight steps.");
            d.Steps = d.Steps.OrderBy(s => s.FromTotal).ToList();
            if (d.Steps[0].FromTotal != 0 || d.Steps[0].FromSingle != null) throw new ClinicalException("The first step must begin at a total of 0.");
            if (d.Steps.Select(s => s.FromTotal).Distinct().Count() != d.Steps.Count) throw new ClinicalException("Two steps begin at the same total.");
            if (d.Steps.Select(s => s.Name.ToLowerInvariant()).Distinct().Count() != d.Steps.Count) throw new ClinicalException("Every step needs a name of its own.");
            foreach (var (a, b) in d.Steps.Zip(d.Steps.Skip(1)))
            {
                if (b.RepeatMinutes > a.RepeatMinutes) throw new ClinicalException($"{b.Name}: a more urgent step cannot be repeated later than {a.Name}.");
                if (Array.IndexOf(Severities, b.Severity) < Array.IndexOf(Severities, a.Severity)) throw new ClinicalException($"{b.Name}: a more urgent step cannot be less severe than {a.Name}.");
                if (a.AnswerMinutes > 0 && (b.AnswerMinutes == 0 || b.AnswerMinutes > a.AnswerMinutes)) throw new ClinicalException($"{b.Name}: a more urgent step cannot be answered later than {a.Name}.");
            }
            return d;
        }

        // ── Calculation ──────────────────────────────────────────
        /// <summary>The score of these observations. A missing measurement is named and never counted as normal.</summary>
        public static WarningResult Calculate(WarningDefinition d, VitalSign v)
        {
            var parts = new List<WarningPart>();
            var missing = new List<string>();
            foreach (var (key, label, unit) in Measures)
            {
                if (key == OnOxygenKey || !d.Measurements.TryGetValue(key, out var bands)) continue;
                decimal? value = key switch { "RespiratoryRate" => v.RespiratoryRate, "OxygenSaturation" => v.OxygenSaturation, "SystolicBp" => v.SystolicBp, "Pulse" => v.Pulse, _ => v.Temperature };
                var name = Regex.Replace(label, @" \(.*\)$", "");
                if (value == null) { missing.Add(name); continue; }
                if (key == "OxygenSaturation" && v.OnOxygen && d.Measurements.TryGetValue(OnOxygenKey, out var other)) bands = other;
                var x = unit == 1 ? value.Value : Math.Round(value.Value, 1, MidpointRounding.AwayFromZero);
                parts.Add(new(name, x.ToString("0.#", CultureInfo.InvariantCulture), bands.First(b => (b.From == null || x >= b.From) && (b.To == null || x <= b.To)).Points));
            }
            if (d.OxygenPoints > 0) parts.Add(new("On oxygen", v.OnOxygen ? "Yes" : "No", v.OnOxygen ? d.OxygenPoints : 0));
            if (d.Consciousness.Count > 0)
            {
                if (d.Consciousness.TryGetValue(v.Consciousness ?? "", out var points)) parts.Add(new("Consciousness", v.Consciousness!, points));
                else missing.Add("Consciousness");
            }
            var total = parts.Sum(p => p.Points);
            var highest = parts.Count == 0 ? 0 : parts.Max(p => p.Points);
            var level = d.Steps.FindLastIndex(s => total >= s.FromTotal || highest >= s.FromSingle);
            return new(total, highest, parts, missing, level, d.Steps[level]);
        }

        public static int Months(DateTime born, DateTime on)
        {
            var months = (on.Year - born.Year) * 12 + on.Month - born.Month;
            return Math.Max(0, on.Day < born.Day ? months - 1 : months);
        }

        /// <summary>The versions in use: the newest approved version of each name, unless it was taken out of use.</summary>
        public static List<EarlyWarningScale> InUse(IEnumerable<EarlyWarningScale> all) =>
            all.Where(s => s.Status == EarlyWarningScale.Approved).GroupBy(s => s.Name.ToLowerInvariant()).Select(g => g.MaxBy(s => s.VersionNumber)!).Where(s => s.EndedAt == null).OrderBy(s => s.OnlyWhenChosen).ThenBy(s => s.FromMonths).ToList();

        public static EarlyWarningScale? ForAge(IEnumerable<EarlyWarningScale> inUse, int months) =>
            inUse.FirstOrDefault(s => !s.OnlyWhenChosen && months >= s.FromMonths && (s.BelowMonths == null || months < s.BelowMonths));

        public async Task<List<EarlyWarningScale>> InUseAsync() =>
            InUse(await _db.EarlyWarningScales.AsNoTracking().Where(s => s.Status == EarlyWarningScale.Approved).ToListAsync());

        // ── Scoring ──────────────────────────────────────────────
        /// <summary>
        /// Scores observations that were just saved. Nothing happens for patients who are not on a ward or in the
        /// emergency department, or for whom no scale is in use.
        /// </summary>
        public async Task<EarlyWarningScore?> ScoreAsync(VitalSign v)
        {
            var inUse = await InUseAsync();
            if (inUse.Count == 0) return null;
            var stay = await _db.IPDAdmissions.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == v.PatientId && a.Status == "Admitted").OrderByDescending(a => a.Id).Select(a => new { a.Id, a.HospitalId }).FirstOrDefaultAsync();
            var visit = stay != null ? null : await _db.EmergencyVisits.IgnoreQueryFilters().AsNoTracking().Where(e => e.PatientId == v.PatientId && e.DispositionAt == null && EmergencyVisit.OpenStatuses.Contains(e.Status)).OrderByDescending(e => e.Id).Select(e => new { e.Id, e.HospitalId }).FirstOrDefaultAsync();
            if (stay == null && visit == null) return null;

            EarlyWarningScale? scale;
            var choice = stay == null ? null : await _db.EarlyWarningChoices.IgnoreQueryFilters().AsNoTracking().Where(c => c.IPDAdmissionId == stay.Id && c.EndedAt == null).OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            if (choice is { ScaleName: "" }) return null;
            var born = await _db.Patients.Where(p => p.Id == v.PatientId).Select(p => p.DateOfBirth).FirstAsync();
            // A chosen scale that is no longer in use falls back to the one for the age: a wrong silence is worse.
            scale = inUse.FirstOrDefault(s => choice != null && s.Name.Equals(choice.ScaleName, StringComparison.OrdinalIgnoreCase)) ?? ForAge(inUse, Months(born, v.RecordedAt));
            if (scale == null) return null;

            var r = Calculate(Read(scale), v);
            if (r.Parts.Count == 0 || r.Parts.All(p => p.Name == "On oxygen")) return null; // only weight or pain, for example
            var now = DateTime.Now;
            var score = new EarlyWarningScore
            {
                HospitalId = stay?.HospitalId ?? visit?.HospitalId, PatientId = v.PatientId, VitalSignId = v.Id, EarlyWarningScaleId = scale.Id,
                EncounterType = stay != null ? EncounterTypes.Ipd : EncounterTypes.Emergency, EncounterId = stay?.Id ?? visit!.Id, TakenAt = v.RecordedAt,
                Total = r.Total, Missing = ClinicalStore.Cut(string.Join(", ", r.Missing), 300), Parts = JsonSerializer.Serialize(r.Parts), StepLevel = r.Level, StepName = r.Step.Name, Severity = r.Step.Severity, Instruction = r.Step.Instruction,
                NextDueAt = v.RecordedAt.AddMinutes(r.Step.RepeatMinutes), AnswerMinutes = r.Step.AnswerMinutes, AnswerBy = r.Step.AnswerMinutes > 0 ? now.AddMinutes(r.Step.AnswerMinutes) : null, DoctorAnswers = r.Step.DoctorAnswers
            };
            // Observations entered late, after newer ones or a day afterwards, only complete the course.
            var newer = v.RecordedAt < now.AddDays(-1) || await Valid().AnyAsync(s => s.PatientId == v.PatientId && s.TakenAt > v.RecordedAt);
            if (newer) { score.AnswerBy = null; score.AnswerMinutes = 0; }
            _db.EarlyWarningScores.Add(score);
            await _db.SaveChangesAsync();
            if (newer) return score;

            if (stay != null) await RenewTaskAsync(score, stay.Id);
            if (score.AnswerMinutes > 0) await AlertAsync(score);
            await _db.SaveChangesAsync();
            return score;
        }

        private IQueryable<EarlyWarningScore> Valid() => _db.EarlyWarningScores.IgnoreQueryFilters().Where(s => !s.VitalSign.IsStruckOut);

        private async Task AlertAsync(EarlyWarningScore score)
        {
            // One open alert per patient. The newer one takes over, and the time for the answer does not start again.
            var open = await _db.EarlyWarningScores.IgnoreQueryFilters().Include(s => s.ClinicalAlert)
                .Where(s => s.PatientId == score.PatientId && s.Id != score.Id && s.ClinicalAlert != null && s.ClinicalAlert.Status == ClinicalAlert.Open).ToListAsync();
            foreach (var old in open)
            {
                Close(old.ClinicalAlert!, $"{Replaced} ({score.Total}).");
                old.ReplacedById = score.Id;
                if (old.AnswerBy < score.AnswerBy) score.AnswerBy = old.AnswerBy;
                score.EscalationLevel = Math.Max(score.EscalationLevel, old.EscalationLevel);
                score.EscalatedAt = score.EscalatedAt > old.EscalatedAt ? score.EscalatedAt : old.EscalatedAt;
                score.DoctorAnswers |= old.DoctorAnswers;
            }
            var text = $"Early warning score {(score.IsComplete ? "" : "at least ")}{score.Total}: {score.StepName}. {score.Instruction}{(score.IsComplete ? "" : $" Not measured: {score.Missing}.")}";
            score.ClinicalAlert = await _support.RaiseAsync(score.PatientId, score.HospitalId, new(AlertType, score.Severity, text), AlertSource, score.Id);
        }

        private static void Close(ClinicalAlert alert, string note)
        {
            alert.Status = ClinicalAlert.Acknowledged;
            alert.AnsweredBy = "System";
            alert.AnsweredAt = DateTime.Now;
            alert.AnswerNote = note;
        }

        private async Task RenewTaskAsync(EarlyWarningScore score, int stayId)
        {
            foreach (var t in await OpenTasksAsync(_db, stayId))
            {
                t.Status = CareTask.Done; t.CompletedBy = _store.User.Name; t.CompletedAt = DateTime.Now; t.Outcome = $"Observations recorded, score {score.Total}.";
            }
            score.CareTask = new CareTask
            {
                HospitalId = score.HospitalId, PatientId = score.PatientId, EncounterType = EncounterTypes.Ipd, EncounterId = stayId, Title = TaskTitle, DueAt = score.NextDueAt,
                Priority = score.AnswerMinutes > 0 ? "Urgent" : "Routine", CreatedBy = "System"
            };
        }

        private static Task<List<CareTask>> OpenTasksAsync(ApplicationDbContext db, int stayId) =>
            db.CareTasks.IgnoreQueryFilters().Where(t => t.EncounterType == EncounterTypes.Ipd && t.EncounterId == stayId && t.Title == TaskTitle && t.CreatedBy == "System" && t.Status == CareTask.Pending).ToListAsync();

        /// <summary>Observations were struck out: their alert ends, and what they had replaced applies again.</summary>
        public async Task OnStruckOutAsync(VitalSign v)
        {
            var score = await _db.EarlyWarningScores.IgnoreQueryFilters().Include(s => s.ClinicalAlert).FirstOrDefaultAsync(s => s.VitalSignId == v.Id);
            if (score == null) return;
            if (score.ClinicalAlert is { Status: ClinicalAlert.Open } alert)
            {
                Close(alert, "The observations were struck out: " + ClinicalStore.Cut(v.StrikeOutReason, 300));
                foreach (var old in await Valid().Include(s => s.ClinicalAlert).Where(s => s.ReplacedById == score.Id).ToListAsync())
                {
                    old.ReplacedById = null;
                    if (old.ClinicalAlert == null) continue;
                    old.ClinicalAlert.Status = ClinicalAlert.Open; old.ClinicalAlert.AnsweredBy = ""; old.ClinicalAlert.AnsweredAt = null; old.ClinicalAlert.AnswerNote = "";
                }
            }
            if (score.EncounterType == EncounterTypes.Ipd && score.EncounterId is { } stayId)
            {
                var last = await Valid().Where(s => s.EncounterType == EncounterTypes.Ipd && s.EncounterId == stayId).OrderByDescending(s => s.TakenAt).ThenByDescending(s => s.Id).FirstOrDefaultAsync();
                foreach (var t in await OpenTasksAsync(_db, stayId))
                {
                    if (last == null) { t.Status = CareTask.Cancelled; t.CompletedBy = "System"; t.CompletedAt = DateTime.Now; t.Outcome = "The observations were struck out."; }
                    else { t.DueAt = last.NextDueAt; last.CareTaskId = t.Id; }
                }
            }
            await _db.SaveChangesAsync();
        }

        /// <summary>The patient leaves the ward; the caller saves.</summary>
        public static async Task OnDischargeAsync(ApplicationDbContext db, IPDAdmission stay)
        {
            foreach (var t in await OpenTasksAsync(db, stay.Id)) { t.Status = CareTask.Cancelled; t.CompletedBy = "System"; t.CompletedAt = DateTime.Now; t.Outcome = "Discharged from the hospital."; }
        }

        // ── Reminders ────────────────────────────────────────────
        /// <summary>Reminds when nobody answered in time, and once when the observations of an alarming score were not repeated.</summary>
        public async Task<int> EscalateAsync()
        {
            var now = DateTime.Now;
            var sent = 0;
            var yesterday = now.AddDays(-1);
            // An alert from the emergency department goes with the patient to the ward.
            IQueryable<EarlyWarningScore> Here() => Valid().Where(s => (s.EncounterType == EncounterTypes.Ipd && _db.IPDAdmissions.IgnoreQueryFilters().Any(a => a.Id == s.EncounterId && a.Status == "Admitted"))
                || (s.EncounterType == EncounterTypes.Emergency && (_db.EmergencyVisits.IgnoreQueryFilters().Any(e => e.Id == s.EncounterId && e.DispositionAt == null) || (s.TakenAt > yesterday && _db.IPDAdmissions.IgnoreQueryFilters().Any(a => a.PatientId == s.PatientId && a.Status == "Admitted")))));
            var waiting = await Here().Where(s => s.AnswerBy < now && s.ClinicalAlert != null && s.ClinicalAlert.Status == ClinicalAlert.Open).OrderBy(s => s.AnswerBy).Take(100).ToListAsync();
            foreach (var s in waiting.Where(s => s.EscalatedAt == null || s.EscalatedAt <= now.AddMinutes(-Math.Max(5, s.AnswerMinutes))))
            {
                s.EscalationLevel++;
                s.EscalatedAt = now;
                await _db.SaveChangesAsync();
                await _store.NotifyCareTeamAsync(s.PatientId, $"Early warning score not answered (reminder {s.EscalationLevel})", "An alert about a patient has not been answered in time. Open Early Warning to read it.", "Clinical", AlertSource, s.Id, includeManagers: s.EscalationLevel >= 2);
                await _store.AuditAsync("ESCALATE", AlertSource, s.Id, $"Level {s.EscalationLevel}");
                sent++;
            }
            var late = await Here().Where(s => s.AnswerMinutes > 0 && s.LateNoticeAt == null && s.NextDueAt < now && !_db.EarlyWarningScores.IgnoreQueryFilters().Any(n => n.PatientId == s.PatientId && !n.VitalSign.IsStruckOut && n.TakenAt > s.TakenAt)).Take(100).ToListAsync();
            foreach (var s in late)
            {
                s.LateNoticeAt = now;
                await _db.SaveChangesAsync();
                await _store.NotifyCareTeamAsync(s.PatientId, "Observations are late", "The observations of a patient with a raised early warning score were not repeated in time.", "Clinical", AlertSource, s.Id);
                sent++;
            }
            return sent;
        }

        // ── Lists ────────────────────────────────────────────────
        /// <summary>The newest valid score of each of these patients.</summary>
        public async Task<Dictionary<int, EarlyWarningScore>> LatestAsync(IReadOnlyCollection<int> patients)
        {
            var ids = await _db.EarlyWarningScores.Where(s => patients.Contains(s.PatientId) && !s.VitalSign.IsStruckOut).GroupBy(s => s.PatientId)
                .Select(g => g.OrderByDescending(s => s.TakenAt).ThenByDescending(s => s.Id).Select(s => s.Id).First()).ToListAsync();
            return await _db.EarlyWarningScores.AsNoTracking().Include(s => s.ClinicalAlert).Where(s => ids.Contains(s.Id)).ToDictionaryAsync(s => s.PatientId);
        }

        /// <summary>Everybody on a ward or in the emergency department, the most urgent first.</summary>
        public async Task<List<WarningPatient>> PatientsAsync(int? wardId = null)
        {
            var stays = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Bed).ThenInclude(b => b.Ward).Where(a => a.Status == "Admitted" && (wardId == null || a.Bed.WardId == wardId)).ToListAsync();
            var visits = wardId != null ? new() : await _db.EmergencyVisits.AsNoTracking().Include(e => e.Patient).Where(e => e.DispositionAt == null && EmergencyVisit.OpenStatuses.Contains(e.Status)).ToListAsync();
            var here = stays.Select(a => (a.Patient, Type: EncounterTypes.Ipd, a.Id, Place: $"{a.Bed?.Ward?.Name}, {a.Bed?.BedNumber}")).Concat(visits.Where(e => stays.All(a => a.PatientId != e.PatientId)).Select(e => (e.Patient, Type: EncounterTypes.Emergency, e.Id, Place: "Emergency department"))).ToList();
            var ids = here.Select(h => h.Patient.Id).ToHashSet();
            var scores = await LatestAsync(ids);
            var waiting = (await _db.ClinicalAlerts.AsNoTracking().Where(a => a.SourceType == AlertSource && a.Status == ClinicalAlert.Open && ids.Contains(a.PatientId)).Select(a => a.PatientId).ToListAsync()).ToHashSet();
            var choices = (await _db.EarlyWarningChoices.AsNoTracking().Where(c => c.EndedAt == null && c.IPDAdmission.Status == "Admitted").ToListAsync()).ToLookup(c => c.IPDAdmissionId);
            var inUse = await InUseAsync();
            return here.Select(h =>
            {
                var choice = h.Type == EncounterTypes.Ipd ? choices[h.Id].MaxBy(c => c.Id) : null;
                var scale = choice is { ScaleName: "" } ? null : inUse.FirstOrDefault(s => choice != null && s.Name.Equals(choice.ScaleName, StringComparison.OrdinalIgnoreCase)) ?? ForAge(inUse, Months(h.Patient.DateOfBirth, DateTime.Now));
                var score = scores.GetValueOrDefault(h.Patient.Id);
                // A score of an earlier stay says nothing about today.
                if (score != null && (score.EncounterType != h.Type || score.EncounterId != h.Id) && score.TakenAt < DateTime.Now.AddDays(-1)) score = null;
                return new WarningPatient(h.Patient, h.Type, h.Id, h.Place, score, choice, scale?.Name, waiting.Contains(h.Patient.Id));
            }).OrderByDescending(w => w.Waiting).ThenByDescending(w => w.Score?.StepLevel ?? -1).ThenByDescending(w => w.Score?.Total ?? -1).ThenBy(w => w.Score?.NextDueAt).ToList();
        }

        // ── One patient ──────────────────────────────────────────
        public async Task<Dictionary<int, EarlyWarningScore>> ForVitalsAsync(IEnumerable<int> vitalIds)
        {
            var ids = vitalIds.ToList();
            return await _db.EarlyWarningScores.AsNoTracking().Where(s => ids.Contains(s.VitalSignId)).ToDictionaryAsync(s => s.VitalSignId);
        }

        /// <summary>For the panel of a patient who is here now: the last scores, newest first, and what applies.</summary>
        public async Task<WarningPanel?> PanelAsync(int patientId)
        {
            var inUse = await InUseAsync();
            var stay = await _db.IPDAdmissions.AsNoTracking().Where(a => a.PatientId == patientId && a.Status == "Admitted").OrderByDescending(a => a.Id).Select(a => (int?)a.Id).FirstOrDefaultAsync();
            if (stay == null && !await _db.EmergencyVisits.AnyAsync(e => e.PatientId == patientId && e.DispositionAt == null && EmergencyVisit.OpenStatuses.Contains(e.Status))) return null;
            var since = DateTime.Now.AddDays(-7);
            var scores = await _db.EarlyWarningScores.AsNoTracking().Include(s => s.ClinicalAlert).Include(s => s.EarlyWarningScale).Where(s => s.PatientId == patientId && !s.VitalSign.IsStruckOut && s.TakenAt > since)
                .OrderByDescending(s => s.TakenAt).ThenByDescending(s => s.Id).Take(12).ToListAsync();
            if (inUse.Count == 0 && scores.Count == 0) return null;
            var choice = stay == null ? null : await _db.EarlyWarningChoices.AsNoTracking().Where(c => c.IPDAdmissionId == stay && c.EndedAt == null).OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            var born = await _db.Patients.Where(p => p.Id == patientId).Select(p => p.DateOfBirth).FirstAsync();
            var scale = choice is { ScaleName: "" } ? null : inUse.FirstOrDefault(s => choice != null && s.Name.Equals(choice.ScaleName, StringComparison.OrdinalIgnoreCase)) ?? ForAge(inUse, Months(born, DateTime.Now));
            var open = await _db.ClinicalAlerts.AsNoTracking().Where(a => a.PatientId == patientId && a.SourceType == AlertSource && a.Status == ClinicalAlert.Open).OrderByDescending(a => a.Id).FirstOrDefaultAsync();
            return new(stay, scores, scale, choice, inUse, open);
        }

        public async Task ChooseAsync(int admissionId, string? scaleName, bool noScore, string? reason)
        {
            _store.User.RequireDoctor("choose the scale of a patient");
            var stay = await _db.IPDAdmissions.FirstOrDefaultAsync(a => a.Id == admissionId && a.Status == "Admitted") ?? throw new ClinicalException("The patient is not in the hospital any more.");
            var scale = noScore ? null : (await InUseAsync()).FirstOrDefault(s => s.Name.Equals(scaleName?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? throw new ClinicalException("Choose a scale that is in use.");
            var why = ClinicalStore.Required(reason, "A reason", 500);
            await EndChoicesAsync(admissionId);
            _db.EarlyWarningChoices.Add(new EarlyWarningChoice { IPDAdmissionId = admissionId, PatientId = stay.PatientId, ScaleName = scale?.Name ?? "", Reason = why, SetBy = _store.User.Name });
            if (noScore) foreach (var t in await OpenTasksAsync(_db, admissionId)) { t.Status = CareTask.Cancelled; t.CompletedBy = _store.User.Name; t.CompletedAt = DateTime.Now; t.Outcome = "No early warning score for this patient."; }
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "EarlyWarningChoice", admissionId, $"{(noScore ? "No score" : scale!.Name)}: {why}");
        }

        public async Task EndChoiceAsync(int admissionId)
        {
            _store.User.RequireDoctor("choose the scale of a patient");
            if (await EndChoicesAsync(admissionId) == 0) throw new ClinicalException("The scale for the age is used already.");
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "EarlyWarningChoice", admissionId, "Back to the scale for the age");
        }

        private async Task<int> EndChoicesAsync(int admissionId)
        {
            var open = await _db.EarlyWarningChoices.Where(c => c.IPDAdmissionId == admissionId && c.EndedAt == null).ToListAsync();
            foreach (var c in open) { c.EndedAt = DateTime.Now; c.EndedBy = _store.User.Name; }
            return open.Count;
        }

        // ── Life of a scale ──────────────────────────────────────
        public async Task<int> ProposeAsync(WarningScaleInput input)
        {
            if (!_store.User.IsManager && !_store.User.IsDoctor) throw new ClinicalException("Only a doctor or an administrator can propose a scale.");
            var name = ClinicalStore.Required(input.Name, "The name of the scale", 100);
            if (input.FromYears is null or < 0 or > 120) throw new ClinicalException("Enter the age from which the scale applies, in years.");
            if (input.BelowYears is < 0 or > 120 || input.BelowYears <= input.FromYears) throw new ClinicalException("The upper age must be higher than the lower age.");
            var definition = Checked(input);
            var versions = await _db.EarlyWarningScales.Where(s => s.Name.ToLower() == name.ToLower()).ToListAsync();
            if (versions.Any(v => v.Status == EarlyWarningScale.Draft)) throw new ClinicalException("There is already a draft of this scale. Approve or reject it first.");
            var scale = new EarlyWarningScale
            {
                Name = versions.FirstOrDefault()?.Name ?? name, VersionNumber = Next(versions), FromMonths = (int)Math.Round(input.FromYears.Value * 12), BelowMonths = input.BelowYears == null ? null : (int)Math.Round(input.BelowYears.Value * 12),
                OnlyWhenChosen = input.OnlyWhenChosen, Definition = JsonSerializer.Serialize(definition), CreatedBy = _store.User.Name,
                SourceReference = ClinicalStore.Required(input.Source, "The source of the scale", 500), ChangeReason = ClinicalStore.Required(input.Reason, "The reason", 500)
            };
            await AddAsync(scale);
            return scale.Id;
        }

        private static int Next(List<EarlyWarningScale> versions) => versions.Select(v => v.VersionNumber).DefaultIfEmpty().Max() + 1;

        private async Task AddAsync(EarlyWarningScale scale)
        {
            _db.EarlyWarningScales.Add(scale);
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { _db.ChangeTracker.Clear(); throw new ClinicalException("Someone else has just changed this scale. Reload the page."); }
            await _store.AuditAsync("CREATE", "EarlyWarningScale", scale.Id, $"{scale.Name}, version {scale.VersionNumber}: {scale.ChangeReason}");
        }

        private async Task<EarlyWarningScale> DraftAsync(int id)
        {
            var scale = await _db.EarlyWarningScales.FindAsync(id) ?? throw new ClinicalException("The scale was not found.");
            return scale.Status == EarlyWarningScale.Draft ? scale : throw new ClinicalException("This version has already been decided.");
        }

        public async Task ApproveAsync(int id, string? authority, DateTime? reviewOn, string? note)
        {
            _store.User.RequireDoctor("approve an early warning scale");
            var scale = await DraftAsync(id);
            if (scale.CreatedBy == _store.User.Name) throw new ClinicalException("A different doctor must approve a scale you entered.");
            if (reviewOn == null || reviewOn <= DateTime.Today || reviewOn > DateTime.Today.AddYears(3)) throw new ClinicalException("Enter the date of the next review, within three years.");
            await RequireOwnAgesAsync(scale);
            scale.ApprovingAuthority = ClinicalStore.Required(authority, "The approving authority", 300);
            scale.DecisionNote = ClinicalStore.Cut(note, 1000);
            scale.ReviewOn = reviewOn.Value.Date;
            Decide(scale, EarlyWarningScale.Approved);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("VALIDATE", "EarlyWarningScale", id, $"{scale.Name}, version {scale.VersionNumber}: {scale.ApprovingAuthority}");
        }

        /// <summary>Two scales for one age would leave open which one counts.</summary>
        private async Task RequireOwnAgesAsync(EarlyWarningScale scale)
        {
            if (scale.OnlyWhenChosen) return;
            var other = (await InUseAsync()).FirstOrDefault(s => !s.OnlyWhenChosen && !s.Name.Equals(scale.Name, StringComparison.OrdinalIgnoreCase)
                && scale.FromMonths < (s.BelowMonths ?? int.MaxValue) && s.FromMonths < (scale.BelowMonths ?? int.MaxValue));
            if (other != null) throw new ClinicalException($"The scale \"{other.Name}\" is in use for some of these ages. Change the ages or take it out of use first.");
        }

        public async Task RejectAsync(int id, string? note)
        {
            _store.User.RequireDoctor("reject an early warning scale");
            var scale = await DraftAsync(id);
            scale.DecisionNote = ClinicalStore.Required(note, "A reason", 1000);
            Decide(scale, EarlyWarningScale.Rejected);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REJECT", "EarlyWarningScale", id, $"{scale.Name}, version {scale.VersionNumber}: {scale.DecisionNote}");
        }

        /// <summary>Takes a scale out of use. From then on it gives no scores; those that exist stay.</summary>
        public async Task EndAsync(int id, string? reason)
        {
            _store.User.RequireDoctor("take a scale out of use");
            var current = InUse(await _db.EarlyWarningScales.Where(s => s.Status == EarlyWarningScale.Approved).ToListAsync()).FirstOrDefault(s => s.Id == id) ?? throw new ClinicalException("This version is not in use.");
            current.EndReason = ClinicalStore.Required(reason, "A reason", 500);
            current.EndedAt = DateTime.Now;
            current.EndedBy = _store.User.Name;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("END", "EarlyWarningScale", id, $"{current.Name}: {current.EndReason}");
        }

        /// <summary>Puts an approved earlier version in use again, as a new version with the approval it already had.</summary>
        public async Task RollBackAsync(int id, string? reason)
        {
            _store.User.RequireDoctor("return to an earlier scale");
            var old = await _db.EarlyWarningScales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id) ?? throw new ClinicalException("The scale was not found.");
            if (old.Status != EarlyWarningScale.Approved) throw new ClinicalException("Only a version that was approved can be put back.");
            if ((await InUseAsync()).Any(s => s.Id == id)) throw new ClinicalException("This version is already in use.");
            await RequireOwnAgesAsync(old);
            var scale = new EarlyWarningScale
            {
                Name = old.Name, VersionNumber = Next(await _db.EarlyWarningScales.AsNoTracking().Where(s => s.Name == old.Name).ToListAsync()), FromMonths = old.FromMonths, BelowMonths = old.BelowMonths, OnlyWhenChosen = old.OnlyWhenChosen,
                Definition = old.Definition, SourceReference = old.SourceReference, CreatedBy = _store.User.Name, ApprovingAuthority = old.ApprovingAuthority, ReviewOn = old.ReviewOn,
                ChangeReason = ClinicalStore.Cut($"Back to version {old.VersionNumber}: {ClinicalStore.Required(reason, "A reason", 400)}", 500)
            };
            Decide(scale, EarlyWarningScale.Approved);
            await AddAsync(scale);
        }

        private void Decide(EarlyWarningScale scale, string status)
        {
            scale.Status = status;
            scale.DecidedBy = _store.User.Name;
            scale.DecidedAt = DateTime.Now;
        }

        public static string Ages(EarlyWarningScale s)
        {
            static string Age(int months) => months % 12 == 0 ? (months == 12 ? "1 year" : $"{months / 12} years") : $"{months} months";
            return s.BelowMonths == null ? s.FromMonths == 0 ? "All ages" : $"From {Age(s.FromMonths)}" : $"{Age(s.FromMonths)} to under {Age(s.BelowMonths.Value)}";
        }
    }
}
