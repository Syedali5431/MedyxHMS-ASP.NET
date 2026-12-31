using System.Collections.Concurrent;
using System.Globalization;
using MedyxHMS.Models;

// Purpose: The arithmetic of growth references (LMS method, as published by the CDC) and the reading of their tables.
namespace MedyxHMS.Services.Clinical
{
    public sealed record LmsPoint(double Age, double L, double M, double S)
    {
        /// <summary>How far a value is from the middle, in standard deviations.</summary>
        public double Z(double value) => Math.Abs(L) < 1e-9 ? Math.Log(value / M) / S : (Math.Pow(value / M, L) - 1) / (L * S);
        public double Value(double z) => Math.Abs(L) < 1e-9 ? M * Math.Exp(S * z) : M * Math.Pow(1 + L * S * z, 1 / L);
    }

    /// <summary>The tables of one reference by measure and sex.</summary>
    public sealed class GrowthTables
    {
        public const string Weight = "Weight", Length = "Length", Height = "Height", Head = "Head", Bmi = "BMI";
        public static readonly string[] Measures = { Weight, Length, Height, Head, Bmi };
        /// <summary>Days of a mean month, as the references count age.</summary>
        public const double MonthDays = 30.4375;
        /// <summary>Percentiles that are drawn, with their distance from the middle.</summary>
        public static readonly (int Percent, double Z)[] Lines = { (3, -1.880794), (10, -1.281552), (25, -0.674490), (50, 0), (75, 0.674490), (90, 1.281552), (97, 1.880794) };

        private readonly Dictionary<(string Measure, char Sex), LmsPoint[]> _tables;
        private GrowthTables(Dictionary<(string, char), LmsPoint[]> tables) => _tables = tables;

        public IEnumerable<(string Measure, char Sex, double From, double Until, int Rows)> Content =>
            _tables.OrderBy(t => Array.IndexOf(Measures, t.Key.Measure)).ThenByDescending(t => t.Key.Sex).Select(t => (t.Key.Measure, t.Key.Sex, t.Value[0].Age, t.Value[^1].Age, t.Value.Length));

        /// <summary>The values for an age, between two rows in proportion. Null outside the table: nothing is guessed beyond its ends.</summary>
        public LmsPoint? At(string measure, char sex, double age)
        {
            if (!_tables.TryGetValue((measure, sex), out var rows) || age < rows[0].Age || age > rows[^1].Age) return null;
            int low = 0, high = rows.Length - 1;
            while (high - low > 1) { var middle = (low + high) / 2; if (rows[middle].Age <= age) low = middle; else high = middle; }
            var (a, b) = (rows[low], rows[high]);
            var part = (age - a.Age) / (b.Age - a.Age);
            double Between(double x, double y) => x + (y - x) * part;
            return new LmsPoint(age, Between(a.L, b.L), Between(a.M, b.M), Between(a.S, b.S));
        }

        /// <summary>Share of children below the value, in percent.</summary>
        public static double Percentile(double z)
        {
            // Abramowitz and Stegun 26.2.17, error below 0.0000001.
            var t = 1 / (1 + 0.2316419 * Math.Abs(z));
            var tail = Math.Exp(-z * z / 2) / Math.Sqrt(2 * Math.PI) * t * (0.319381530 + t * (-0.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429))));
            return 100 * (z >= 0 ? 1 - tail : tail);
        }

        private static readonly ConcurrentDictionary<string, GrowthTables> Known = new();
        /// <summary>The tables of a stored reference. The text is never changed, so it is read once.</summary>
        public static GrowthTables Of(string data) => Known.GetOrAdd(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(data))), _ => Build(Rows(data)));

        private static IEnumerable<(string, char, LmsPoint)> Rows(string data) =>
            data.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split(';')).Select(f => (f[0], f[1][0], new LmsPoint(Number(f[2]), Number(f[3]), Number(f[4]), Number(f[5]))));
        private static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        public static string Text(IEnumerable<(string Measure, char Sex, LmsPoint P)> rows) =>
            string.Join('\n', rows.Select(r => string.Create(CultureInfo.InvariantCulture, $"{r.Measure};{r.Sex};{r.P.Age};{r.P.L};{r.P.M};{r.P.S}")));

        private static GrowthTables Build(IEnumerable<(string Measure, char Sex, LmsPoint P)> rows) =>
            new(rows.GroupBy(r => (r.Measure, r.Sex)).ToDictionary(g => g.Key, g => g.Select(r => r.P).OrderBy(p => p.Age).ToArray()));

        /// <summary>The six CDC files in the program: the infant tables below 24 months, the others from 24 months. Lying length goes on to its end.</summary>
        public static List<(string Measure, char Sex, LmsPoint P)> Cdc()
        {
            var rows = new List<(string, char, LmsPoint)>();
            foreach (var (file, measure, from, before) in new[] { ("wtageinf", Weight, 0, 24), ("wtage", Weight, 24, 999), ("lenageinf", Length, 0, 999), ("statage", Height, 24, 999), ("hcageinf", Head, 0, 999), ("bmiagerev", Bmi, 24, 999) })
            {
                using var stream = typeof(GrowthTables).Assembly.GetManifestResourceStream($"MedyxHMS.Resources.Growth.{file}.csv") ?? throw new InvalidOperationException($"{file}.csv is missing in the program.");
                using var reader = new StreamReader(stream);
                while (reader.ReadLine() is { } line)
                {
                    var f = line.Split(',');
                    if (f.Length < 5 || !double.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var age)) continue; // some files repeat the heading
                    if (age >= from && age < before) rows.Add((measure, f[0].Trim() == "1" ? 'M' : 'F', new LmsPoint(age, Number(f[2]), Number(f[3]), Number(f[4]))));
                }
            }
            return rows;
        }

        /// <summary>Reads a table of the hospital: Measure,Sex,AgeMonths,L,M,S with a heading. Every fault is named with its line.</summary>
        public static List<(string Measure, char Sex, LmsPoint P)> Read(string text)
        {
            var rows = new List<(string Measure, char Sex, LmsPoint P)>();
            var number = 0;
            foreach (var raw in text.TrimStart('\uFEFF').Split('\n'))
            {
                number++;
                var line = raw.Trim();
                if (line.Length == 0) continue;
                var f = line.Split(line.Contains(';') ? ';' : line.Contains('\t') ? '\t' : ',').Select(x => x.Trim().Trim('"')).ToArray();
                if (rows.Count == 0 && f[0].Equals("Measure", StringComparison.OrdinalIgnoreCase)) continue;
                ClinicalException Fault(string what) => new($"Line {number}: {what}");
                if (f.Length != 6) throw Fault("six columns are needed: Measure, Sex, AgeMonths, L, M, S.");
                var measure = Measures.FirstOrDefault(m => m.Equals(f[0], StringComparison.OrdinalIgnoreCase)) ?? throw Fault($"the measure must be one of {string.Join(", ", Measures)}.");
                var sex = f[1].ToUpperInvariant() switch { "M" or "1" or "MALE" => 'M', "F" or "2" or "FEMALE" => 'F', _ => throw Fault("the sex must be M or F.") };
                var v = f.Skip(2).Select(x => double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n : throw Fault($"\"{ClinicalStore.Cut(x, 20)}\" is not a number. Use a point for decimals.")).ToArray();
                if (v[0] is < 0 or > 240.5) throw Fault("the age must be from 0 to 240 months.");
                if (Math.Abs(v[1]) > 20 || v[2] is <= 0 or > 300 || v[3] is <= 0 or > 1) throw Fault("L, M or S cannot be right. M is the middle value in kg or cm, S is a small number such as 0.11.");
                rows.Add((measure, sex, new LmsPoint(v[0], v[1], v[2], v[3])));
                if (rows.Count > 20000) throw new ClinicalException("The table has more than 20000 lines.");
            }
            if (rows.Count == 0) throw new ClinicalException("The file holds no values.");
            foreach (var g in rows.GroupBy(r => (r.Measure, r.Sex)))
            {
                if (g.Count() < 2) throw new ClinicalException($"{g.Key.Measure} {g.Key.Sex}: at least two ages are needed.");
                if (g.Select(r => r.P.Age).Distinct().Count() != g.Count()) throw new ClinicalException($"{g.Key.Measure} {g.Key.Sex}: an age is there twice.");
                // A forgotten part of a table would give straight lines where the curve bends.
                var ages = g.Select(r => r.P.Age).Order().ToList();
                if (ages.Zip(ages.Skip(1)).Any(p => p.Second - p.First > 6.01)) throw new ClinicalException($"{g.Key.Measure} {g.Key.Sex}: there is a gap of more than six months.");
            }
            foreach (var measure in rows.Select(r => r.Measure).Distinct())
                if (rows.Where(r => r.Measure == measure).Select(r => r.Sex).Distinct().Count() < 2) throw new ClinicalException($"{measure}: the values for one sex are missing.");
            return rows;
        }
    }
}
