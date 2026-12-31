using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Growth of a child: measurements from the growth page and from the vital signs, compared with the approved references.
namespace MedyxHMS.Services.Clinical
{
    public sealed class GrowthInput
    {
        public int PatientId { get; set; }
        public DateTime? MeasuredOn { get; set; }
        public decimal? WeightKg { get; set; }
        public decimal? LengthCm { get; set; }
        /// <summary>Lying, Standing.</summary>
        public string? Position { get; set; }
        public decimal? HeadCm { get; set; }
        public string? Notes { get; set; }
    }

    /// <summary>A value with its place in the reference. Z is null when no approved table covers age, position and sex.</summary>
    public sealed record GrowthValue(string Measure, double Value, double? Z)
    {
        public double? Percentile => Z == null ? null : GrowthTables.Percentile(Z.Value);
        public string Place => Percentile switch
        {
            null => "",
            // The CDC says that its BMI table does not describe values beyond the 97th percentile well.
            > 97 when Measure == GrowthTables.Bmi => "above 97th",
            < 0.1 => "below 0.1",
            > 99.9 => "above 99.9",
            { } p => p.ToString(p is < 1 or > 99 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture)
        };
        /// <summary>So far out that a wrong number or unit is likely.</summary>
        public bool Unlikely => Math.Abs(Z ?? 0) > 5;
    }

    public sealed record GrowthRow(DateTime On, double AgeMonths, double UsedAge, bool Lying, string From, int Id, string RecordedBy, string Notes, bool StruckOut, string StrikeOutReason, List<GrowthValue> Values)
    {
        public GrowthValue? Of(params string[] measures) => Values.FirstOrDefault(v => measures.Contains(v.Measure));
        public bool Corrected => Math.Abs(UsedAge - AgeMonths) > 0.001;
    }

    public sealed record GrowthLine(int Percent, List<(double Age, double Value)> Points);
    public sealed record GrowthChart(string Title, string Unit, double FromAge, double UntilAge, double Low, double High, List<GrowthLine> Lines, List<(double Age, double Value, string Text)> Points);

    public sealed class GrowthPage
    {
        public Patient Patient { get; init; } = null!;
        public char? Sex { get; init; }
        public GestationRecord? Gestation { get; init; }
        public int CorrectUntil { get; init; }
        public List<GrowthReference> References { get; init; } = new();
        /// <summary>Newest first.</summary>
        public List<GrowthRow> Rows { get; init; } = new();
        public List<GrowthChart> Charts { get; init; } = new();
    }

    public class GrowthService
    {
        public const string Until = "Growth:CorrectUntilMonths";
        public const int OldestMonths = 240, EarlyBeforeWeeks = 37;
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public GrowthService(ClinicalStore store, ChartService chart)
        {
            _store = store;
            _chart = chart;
            _db = store.Db;
        }

        public static double AgeMonths(DateTime born, DateTime on) => (on.Date - born.Date).TotalDays / GrowthTables.MonthDays;

        /// <summary>The age counted from the day the child was due, for children born before 37 weeks and only until the set age.</summary>
        public static double UsedAge(double age, GestationRecord? birth, int until) =>
            birth == null || birth.Weeks >= EarlyBeforeWeeks || age >= until ? age : age - (280 - birth.Weeks * 7 - birth.Days) / GrowthTables.MonthDays;

        // ── The page ─────────────────────────────────────────────
        public async Task<GrowthPage> PageAsync(int patientId)
        {
            await _chart.RequireAccessAsync(patientId);
            var patient = await _db.Patients.AsNoTracking().FirstAsync(p => p.Id == patientId);
            var recorded = await _db.PatientNationalDetails.AsNoTracking().Where(n => n.PatientId == patientId).Select(n => n.SexAtBirth).FirstOrDefaultAsync();
            // The curves are published for boys and girls. For anybody else the values are shown without a comparison.
            char? sex = (string.IsNullOrEmpty(recorded) ? patient.Gender ?? "" : recorded).Trim().ToLowerInvariant() switch { "male" or "m" => 'M', "female" or "f" => 'F', _ => null };
            var birth = await _db.GestationRecords.AsNoTracking().Where(g => g.PatientId == patientId).OrderByDescending(g => g.Id).FirstOrDefaultAsync();
            var until = await _store.IntSettingAsync(Until, 24);
            var references = await InUse(_db.GrowthReferences).AsNoTracking().OrderBy(r => r.FromMonths).ToListAsync();

            LmsPoint? At(string measure, double age) => sex == null ? null
                : references.Where(r => age >= r.FromMonths && age < r.UntilMonths + (r.UntilMonths >= OldestMonths ? 1 : 0)).Select(r => GrowthTables.Of(r.Data).At(measure, sex.Value, age)).FirstOrDefault(p => p != null);

            GrowthRow Row(DateTime on, decimal? weight, decimal? length, decimal? head, bool lying, string from, int id, string by, string notes, bool struck, string why)
            {
                var age = AgeMonths(patient.DateOfBirth, on);
                var used = UsedAge(age, birth, until);
                var values = new List<GrowthValue>();
                void Add(string measure, double value) => values.Add(new GrowthValue(measure, value, At(measure, used)?.Z(value)));
                if (weight > 0) Add(GrowthTables.Weight, (double)weight);
                if (length > 0) Add(lying ? GrowthTables.Length : GrowthTables.Height, (double)length);
                if (head > 0) Add(GrowthTables.Head, (double)head);
                if (weight > 0 && length > 0 && !lying && age >= 24) Add(GrowthTables.Bmi, (double)(weight.Value * 10000 / (length.Value * length.Value)));
                return new GrowthRow(on, age, used, lying, from, id, by, notes, struck, why, values);
            }

            var measured = await _db.GrowthMeasurements.AsNoTracking().Where(m => m.PatientId == patientId).ToListAsync();
            var vitals = await _db.VitalSigns.AsNoTracking().Where(v => v.PatientId == patientId && !v.IsStruckOut && (v.WeightKg > 0 || v.HeightCm > 0)).ToListAsync();
            var last = patient.DateOfBirth.Date.AddDays((OldestMonths + 1) * GrowthTables.MonthDays);
            var rows = measured.Select(m => Row(m.MeasuredOn, m.WeightKg, m.LengthCm, m.HeadCm, m.Lying, "Growth", m.Id, m.RecordedBy, m.Notes, m.IsStruckOut, m.StrikeOutReason))
                // The vital signs do not say how the height was taken. Below two years children are measured lying down.
                .Concat(vitals.Where(v => v.RecordedAt.Date >= patient.DateOfBirth.Date && v.RecordedAt < last)
                    .Select(v => Row(v.RecordedAt, v.WeightKg, v.HeightCm, null, AgeMonths(patient.DateOfBirth, v.RecordedAt) < 24, "Vital signs", v.Id, v.RecordedBy, "", false, "")))
                .OrderByDescending(r => r.On).ThenByDescending(r => r.Id).ToList();

            await _store.AuditAsync("VIEW", "Growth", patientId, "Growth opened");
            return new GrowthPage { Patient = patient, Sex = sex, Gestation = birth, CorrectUntil = until, References = references, Rows = rows, Charts = Charts(rows, At) };
        }

        private static List<GrowthChart> Charts(List<GrowthRow> all, Func<string, double, LmsPoint?> at)
        {
            var rows = all.Where(r => !r.StruckOut).OrderBy(r => r.On).ToList();
            var charts = new List<GrowthChart>();
            foreach (var (title, unit, measures) in new[] { ("Weight", "kg", new[] { GrowthTables.Weight }), ("Length and height", "cm", new[] { GrowthTables.Length, GrowthTables.Height }), ("Head circumference", "cm", new[] { GrowthTables.Head }), ("Body mass index", "kg/m²", new[] { GrowthTables.Bmi }) })
            {
                var points = rows.Select(r => (r.UsedAge, V: r.Of(measures), r.On)).Where(x => x.V != null && x.UsedAge >= 0)
                    .Select(x => (Age: x.UsedAge, x.V!.Value, Text: $"{x.On:dd-MMM-yyyy}: {x.V.Value:0.##} {unit}{(x.V.Place.Length > 0 ? $", percentile {x.V.Place}" : "")}")).ToList();
                if (points.Count == 0) continue;
                double oldest = points.Max(p => p.Age), youngest = points.Min(p => p.Age);
                var from = youngest >= 24 ? 24d : 0d;
                var until = oldest <= 24 ? 24d : oldest <= 60 ? 60d : 240d;
                LmsPoint? Reference(double age) => measures.Length == 1 ? at(measures[0], age) : at(age < 24 ? GrowthTables.Length : GrowthTables.Height, age);
                var steps = Enumerable.Range(0, 121).Select(i => from + (until - from) * i / 120).Select(a => (Age: a, P: Reference(a))).Where(x => x.P != null).ToList();
                var lines = steps.Count < 2 ? new List<GrowthLine>() : GrowthTables.Lines.Select(l => new GrowthLine(l.Percent, steps.Select(s => (s.Age, s.P!.Value(l.Z))).ToList())).ToList();
                var values = points.Select(p => p.Value).Concat(lines.SelectMany(l => l.Points.Select(p => p.Value))).ToList();
                double low = values.Min(), high = values.Max(), room = Math.Max((high - low) * 0.05, 0.5);
                charts.Add(new GrowthChart(title, unit, from, until, Math.Max(0, low - room), high + room, lines, points));
            }
            return charts;
        }

        // ── Measurements ─────────────────────────────────────────
        public async Task AddAsync(GrowthInput input)
        {
            User.RequireClinician();
            await _chart.RequireAccessAsync(input.PatientId);
            var born = await _db.Patients.Where(p => p.Id == input.PatientId).Select(p => p.DateOfBirth).FirstAsync();
            var on = input.MeasuredOn?.Date ?? throw new ClinicalException("Enter the day of the measurement.");
            if (on > DateTime.Today) throw new ClinicalException("The day of the measurement is in the future.");
            if (on < born.Date) throw new ClinicalException($"The day is before the birth on {born:dd-MMM-yyyy}.");
            if (AgeMonths(born, on) > OldestMonths) throw new ClinicalException("Growth is recorded until the age of 20 years.");
            if (input.WeightKg == null && input.LengthCm == null && input.HeadCm == null) throw new ClinicalException("Enter at least one value.");
            if (input.WeightKg is < 0.2m or > 300) throw new ClinicalException("The weight must be from 0.2 to 300 kg. Enter kilograms, not grams.");
            if (input.LengthCm is < 20 or > 230) throw new ClinicalException("The length or height must be from 20 to 230 cm.");
            if (input.HeadCm is < 15 or > 70) throw new ClinicalException("The head circumference must be from 15 to 70 cm.");
            var lying = input.LengthCm != null && ClinicalStore.OneOf(input.Position, "Measured", "Lying", "Standing") == "Lying";
            var row = new GrowthMeasurement
            {
                PatientId = input.PatientId, MeasuredOn = on, WeightKg = input.WeightKg, LengthCm = input.LengthCm, HeadCm = input.HeadCm, Lying = lying,
                Notes = ClinicalStore.Optional(input.Notes, "The note", 500), RecordedBy = User.Name
            };
            _db.GrowthMeasurements.Add(row);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "GrowthMeasurement", row.Id, $"Patient {input.PatientId}, {on:yyyy-MM-dd}: {row.WeightKg} kg, {row.LengthCm} cm, head {row.HeadCm} cm");
        }

        public async Task StrikeOutAsync(int id, string? reason)
        {
            User.RequireClinician();
            var row = await _db.GrowthMeasurements.FindAsync(id) ?? throw new ClinicalException("The measurement was not found.");
            await _chart.RequireAccessAsync(row.PatientId);
            if (row.IsStruckOut) throw new ClinicalException("This measurement is already struck out.");
            row.StrikeOutReason = ClinicalStore.Required(reason, "A reason", 300);
            row.IsStruckOut = true;
            row.StruckOutBy = User.Name;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("STRIKE_OUT", "GrowthMeasurement", id, row.StrikeOutReason);
        }

        public async Task SetGestationAsync(int patientId, int weeks, int days)
        {
            User.RequireClinician();
            await _chart.RequireAccessAsync(patientId);
            if (weeks is < 21 or > 43 || days is < 0 or > 6) throw new ClinicalException("Enter 21 to 43 weeks and 0 to 6 days.");
            _db.GestationRecords.Add(new GestationRecord { PatientId = patientId, Weeks = weeks, Days = days, RecordedBy = User.Name });
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Gestation", patientId, $"{weeks} weeks and {days} days at birth");
        }

        // ── References ───────────────────────────────────────────
        public static IQueryable<GrowthReference> InUse(IQueryable<GrowthReference> all) => all.Where(r => r.Status == GrowthReference.Approved);

        private void RequireOffice()
        {
            if (!User.IsDoctor && !User.IsManager) throw new ClinicalException("Only a doctor or an administrator can do this.");
        }

        private static void CheckAges(int from, int until)
        {
            if (from < 0 || until > OldestMonths || from >= until) throw new ClinicalException("Enter the ages in months, from 0 to 240. The first must be smaller than the second.");
        }

        public Task LoadCdcAsync(int from, int until) => LoadAsync("CDC Growth Charts 2000", "Centers for Disease Control and Prevention (CDC), National Center for Health Statistics: 2000 CDC Growth Charts, LMS tables. Free of charge at www.cdc.gov/growthcharts.",
            "The CDC allows the use when it is named as the source. This is no endorsement by the CDC, the HHS or the United States Government.", from, until, GrowthTables.Cdc());

        public Task ImportAsync(string? name, string? source, string? right, int from, int until, string text) =>
            LoadAsync(ClinicalStore.Required(name, "The name", 150), ClinicalStore.Required(source, "The source", 500), ClinicalStore.Required(right, "The right to use the table", 500), from, until, GrowthTables.Read(text));

        private async Task LoadAsync(string name, string source, string right, int from, int until, List<(string, char, LmsPoint)> rows)
        {
            RequireOffice();
            CheckAges(from, until);
            if (await _db.GrowthReferences.AnyAsync(r => r.Status == GrowthReference.Draft)) throw new ClinicalException("There is already a draft. A doctor approves or rejects it first.");
            var reference = new GrowthReference { Name = name, Source = source, RightToUse = right, FromMonths = from, UntilMonths = until, Data = GrowthTables.Text(rows), LoadedBy = User.Name, LoadedByUserId = User.Id };
            _db.GrowthReferences.Add(reference);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "GrowthReference", reference.Id, $"{name}, {from} to {until} months");
        }

        public async Task DecideAsync(int id, bool approve, string? note)
        {
            User.RequireDoctor("decide about a growth reference");
            var reference = await _db.GrowthReferences.FindAsync(id) ?? throw new ClinicalException("The reference was not found.");
            if (reference.Status != GrowthReference.Draft) throw new ClinicalException("This reference has already been decided.");
            if (approve && reference.LoadedByUserId == User.Id) throw new ClinicalException("A different doctor must approve a reference you loaded.");
            reference.DecisionNote = ClinicalStore.Required(note, approve ? "The approving authority" : "A reason", 500);
            if (approve && await InUse(_db.GrowthReferences).Where(r => r.FromMonths < reference.UntilMonths && reference.FromMonths < r.UntilMonths).Select(r => r.Name).FirstOrDefaultAsync() is { } other)
                throw new ClinicalException($"\"{other}\" is in use for some of the same ages. Two references for one age would give two answers. Take it out of use first, or load this one for other ages.");
            reference.Status = approve ? GrowthReference.Approved : GrowthReference.Rejected;
            reference.DecidedBy = User.Name;
            reference.DecidedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(approve ? "VALIDATE" : "REJECT", "GrowthReference", id, reference.DecisionNote);
        }

        public async Task EndAsync(int id, string? reason)
        {
            User.RequireDoctor("take a growth reference out of use");
            var reference = await _db.GrowthReferences.FindAsync(id) ?? throw new ClinicalException("The reference was not found.");
            if (reference.Status != GrowthReference.Approved) throw new ClinicalException("This reference is not in use.");
            var why = ClinicalStore.Required(reason, "A reason", 300);
            reference.Status = GrowthReference.Ended;
            reference.EndedBy = User.Name;
            reference.EndedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("DEACTIVATE", "GrowthReference", id, why);
        }
    }
}
