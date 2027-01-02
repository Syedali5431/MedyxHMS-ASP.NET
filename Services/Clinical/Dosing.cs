using System.Globalization;
using System.Text.RegularExpressions;
using MedyxHMS.Models;

// Purpose: Reads a written dose and compares it with a limit of the hospital. Everything that is not understood in full
// is reported as "not checked"; nothing is guessed.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>A medicine with what is needed to compare its dose. PerDay is null when the number of doses a day is not known.</summary>
    public sealed record DoseCase(string Name, string Generic, string Strength, string Dose, string Route, int? PerDay);

    /// <summary>What is known of the patient. Weight and kidney value are null when there is no recent one.</summary>
    public sealed record DosePatient(decimal? WeightKg, decimal? Kidney, double? AgeMonths);

    public static class Dosing
    {
        public const string Exceeded = "Dose", NotChecked = "Dose not checked";
        public static readonly string[] Units = { "mg", "g", "microgram", "units", "mmol", "mL" };
        private const string Number = @"(\d{1,3}(?:,\d{3})+(?:\.\d+)?|\d+(?:[.,]\d+)?)";
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static readonly Regex Written = new($@"^(?:{Number}\s*(?:-|–|to)\s*)?{Number}\s*([a-zµμ]+)(\s*(?:/|per)\s*kg)?\.?$", Loose);
        private static readonly Regex PerVolume = new($@"^{Number}\s*([a-zµμ]+)\s*(?:/|per|in)\s*{Number}?\s*(ml|millilit(?:er|re)s?)$", Loose);
        private static readonly Regex PerPiece = new($@"^{Number}\s*([a-zµμ]+)(?:\s*(?:/|per)\s*(?:tablet|tab|capsule|cap|vial|ampoule|sachet|dose|puff|suppository|patch))?$", Loose);
        private static readonly Regex Piece = new("^(tablets?|tabs?|capsules?|caps?|vials?|ampoules?|sachets?|puffs?|suppositor(y|ies)|patch(es)?)$", Loose);
        private static readonly Regex Several = new(@"[/+&,;]|\band\b|\bwith\b", Loose);

        private static decimal? Value(string text)
        {
            // "1,000" is a thousand, "0,125" and "1,5" are decimals.
            var thousands = Regex.IsMatch(text, @"^[1-9]\d{0,2}(,\d{3})+(\.\d+)?$");
            return decimal.TryParse(thousands ? text.Replace(",", "") : text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n < 1_000_000_000 ? n : null;
        }

        /// <summary>The unit it is compared in and how many of these one is: 1 g = 1000 mg.</summary>
        public static (string Base, decimal Factor)? Unit(string text) => text.ToLowerInvariant() switch
        {
            "mg" or "milligram" or "milligrams" => ("mg", 1m),
            "g" or "gram" or "grams" => ("mg", 1000m),
            "mcg" or "ug" or "µg" or "μg" or "microgram" or "micrograms" => ("mg", 0.001m),
            "unit" or "units" or "iu" or "u" => ("units", 1m),
            "mmol" => ("mmol", 1m),
            "ml" or "milliliter" or "milliliters" or "millilitre" or "millilitres" => ("mL", 1m),
            _ => null
        };

        /// <summary>The single dose in the base unit of the limit, or the reason why it cannot be compared. Of "1 to 2 tablets" the higher number counts.</summary>
        public static (decimal? Amount, string Problem) Read(string? dose, string? strength, string? generic, string wanted, decimal? weightKg)
        {
            var text = Regex.Replace((dose ?? "").Trim(), @"\s+", " ");
            var m = Written.Match(text);
            var high = m.Success ? Value(m.Groups[2].Value) : null;
            if (high == null) return (null, $"The dose \"{text}\" could not be read. Write it as a number and a unit, for example 500 mg.");
            if (m.Groups[1].Success) { if (Value(m.Groups[1].Value) is not { } low) return (null, $"The dose \"{text}\" could not be read."); high = Math.Max(high.Value, low); }
            var per = high.Value;
            if (m.Groups[4].Success)
            {
                if (weightKg == null) return (null, "The dose is written for each kilogram and there is no recent weight.");
                per *= weightKg.Value;
            }
            // With two substances in one medicine nobody can say which one a number belongs to.
            if (Several.IsMatch(generic ?? "")) return (null, "The medicine has several substances.");
            var written = m.Groups[3].Value;
            if (Unit(written) is { } unit && unit.Base == wanted) return (per * unit.Factor, "");

            var s = Regex.Replace((strength ?? "").Trim(), @"\s+", " ");
            if (Unit(written) is { Base: "mL" } volume)
            {
                var c = PerVolume.Match(s);
                if (c.Success && Value(c.Groups[1].Value) is { } amount && Unit(c.Groups[2].Value) is { } cu && cu.Base == wanted
                    && (c.Groups[3].Success ? Value(c.Groups[3].Value) : 1m) is { } each && each > 0) return (per * volume.Factor * amount * cu.Factor / each, "");
                return (null, $"The dose is written in mL and the strength \"{s}\" does not say how much one mL contains.");
            }
            if (Piece.IsMatch(written))
            {
                var c = PerPiece.Match(s);
                if (c.Success && Value(c.Groups[1].Value) is { } amount && Unit(c.Groups[2].Value) is { } cu && cu.Base == wanted) return (per * amount * cu.Factor, "");
                return (null, $"The dose is written in {written} and the strength \"{s}\" does not say how much one contains.");
            }
            return (null, $"The dose \"{text}\" cannot be compared with a limit in {wanted}.");
        }

        /// <summary>The most doses in 24 hours that the words allow; null when they do not say it clearly.</summary>
        public static int? TimesADay(string? frequency)
        {
            var t = Regex.Replace((frequency ?? "").Trim().ToLowerInvariant(), @"\s+", " ");
            t = Regex.Replace(t, @"^(up to|at most|max\.?|maximum)\s+", "");
            t = Regex.Replace(t, @"\s*,?\s*(if|when|as) (needed|required)$", "");
            var hours = Regex.Match(t, @"^(?:every (\d{1,2})(?:\s*(?:-|to)\s*\d{1,2})? ?(?:hours?|hrs?|h)|(\d{1,2})[- ]?hourly|q ?(\d{1,2}) ?h)$");
            if (hours.Success)
            {
                var n = int.Parse(hours.Groups.Values.Skip(1).First(g => g.Success).Value, CultureInfo.InvariantCulture);
                return n is > 0 and <= 24 ? (int)Math.Ceiling(24m / n) : null;
            }
            if (t is "daily" or "once daily" or "once a day" or "every day" or "once") return 1;
            var times = Regex.Match(t, @"^(twice|(\d{1,2}|two|three|four|five|six) times?|(\d{1,2})x) (?:a day|daily|per day|in 24 hours)$");
            if (!times.Success) return null;
            if (times.Groups[1].Value == "twice") return 2;
            var word = times.Groups[2].Success ? times.Groups[2].Value : times.Groups[3].Value;
            return word switch { "two" => 2, "three" => 3, "four" => 4, "five" => 5, "six" => 6, _ => int.Parse(word, CultureInfo.InvariantCulture) is > 0 and <= 24 and var n ? n : null };
        }

        public static bool IsFor(DoseLimit limit, string name, string? generic) =>
            DecisionSupportService.NamesMatch(limit.Substance, name) || DecisionSupportService.NamesMatch(limit.Substance, generic);

        /// <summary>An outpatient prescription has no route (empty): then a limit for one route may concern it, and nobody can say so.</summary>
        private static bool MayConcern(DoseLimit limit, string route) => limit.Route == "" || route == "" || limit.Route.Equals(route, StringComparison.OrdinalIgnoreCase);

        /// <summary>Who the limit is for, in words.</summary>
        public static string Who(DoseLimit l)
        {
            var parts = new List<string>();
            if (l.FromMonths != null || l.UntilMonths != null) parts.Add(l.UntilMonths == null ? $"from {Age(l.FromMonths!.Value)}" : l.FromMonths is null or 0 ? $"under {Age(l.UntilMonths.Value)}" : $"from {Age(l.FromMonths.Value)} to under {Age(l.UntilMonths.Value)}");
            if (l.KidneyBelow != null) parts.Add($"kidney value below {Show(l.KidneyBelow.Value)} mL/min");
            if (l.Route != "") parts.Add(l.Route.ToLowerInvariant());
            return parts.Count == 0 ? "everybody" : string.Join(", ", parts);
        }

        private static string Age(int months) => months % 12 == 0 && months >= 24 ? $"{months / 12} years" : $"{months} months";
        public static string Show(decimal v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>Compares one medicine with the limits in force. The other medicines count towards the amount of a day.</summary>
        public static List<CheckFinding> Check(IEnumerable<DoseLimit> inForce, DoseCase medicine, DosePatient patient, IReadOnlyCollection<DoseCase>? others = null)
        {
            var findings = new List<CheckFinding>();
            void Cannot(string why) => findings.Add(new(NotChecked, "Warning", $"{medicine.Name}: {why} Check the dose yourself."));
            foreach (var limit in inForce.Where(l => IsFor(l, medicine.Name, medicine.Generic) && MayConcern(l, medicine.Route)))
            {
                if (limit.FromMonths != null || limit.UntilMonths != null)
                {
                    if (patient.AgeMonths == null) { Cannot("the limit depends on the age, and the date of birth is missing."); continue; }
                    if (patient.AgeMonths < (limit.FromMonths ?? 0) || patient.AgeMonths >= (limit.UntilMonths ?? int.MaxValue)) continue;
                }
                if (limit.KidneyBelow != null)
                {
                    if (patient.Kidney == null) { Cannot("there is a limit for weak kidneys, and the patient has no recent kidney value."); continue; }
                    if (patient.Kidney >= limit.KidneyBelow) continue;
                }
                if (limit.Route != "" && medicine.Route == "") { Cannot($"the limit is for the route \"{limit.Route.ToLowerInvariant()}\", and the prescription does not say how the medicine is given."); continue; }
                var end = $"{(limit.Advice == "" ? "" : " " + limit.Advice)} Limit for {Who(limit)}. Source: {limit.Source}";
                if (limit.Avoid) { findings.Add(new(Exceeded, limit.Severity, $"{medicine.Name} should not be used for this patient.{end}")); continue; }

                var (wanted, factor) = Unit(limit.Unit)!.Value;
                string In(decimal amount) => $"{Show(amount / factor)} {limit.Unit}";
                var (single, problem) = Read(medicine.Dose, medicine.Strength, medicine.Generic, wanted, patient.WeightKg);
                if (single == null) { Cannot(problem); continue; }
                if ((limit.MaxSinglePerKg != null || limit.MaxDailyPerKg != null) && patient.WeightKg == null) Cannot("the limit depends on the weight, and there is no recent weight.");

                // The lower of the fixed limit and the limit by weight counts.
                decimal? Most(decimal? fixedLimit, decimal? perKg)
                {
                    var byWeight = perKg * patient.WeightKg;
                    return (fixedLimit == null ? byWeight : byWeight == null ? fixedLimit : Math.Min(fixedLimit.Value, byWeight.Value)) * factor;
                }
                if (Most(limit.MaxSingle, limit.MaxSinglePerKg) is { } most && single > most)
                    findings.Add(new(Exceeded, limit.Severity, $"{medicine.Name}: one dose of {In(single.Value)} is above the limit of {In(most)}.{end}"));
                if (Most(limit.MaxDaily, limit.MaxDailyPerKg) is not { } daily) continue;
                if (medicine.PerDay == null) { Cannot($"the number of doses a day is not clear from the order. The limit for 24 hours is {In(daily)}."); continue; }

                var total = single.Value * medicine.PerDay.Value;
                var with = new List<string>();
                foreach (var other in (others ?? Array.Empty<DoseCase>()).Where(o => IsFor(limit, o.Name, o.Generic) && MayConcern(limit, o.Route)))
                {
                    var (amount, _) = Read(other.Dose, other.Strength, other.Generic, wanted, patient.WeightKg);
                    if (amount == null || other.PerDay == null || (limit.Route != "" && other.Route == "")) { Cannot($"the amount from {other.Name} ({other.Dose}), which contains the same substance, could not be added."); continue; }
                    total += amount.Value * other.PerDay.Value;
                    with.Add(other.Name);
                }
                if (total > daily)
                    findings.Add(new(Exceeded, limit.Severity, $"{medicine.Name}: {In(total)} in 24 hours{(with.Count == 0 ? "" : ", together with " + string.Join(", ", with) + ",")} is above the limit of {In(daily)}.{end}"));
            }
            return findings.DistinctBy(f => f.Message).ToList();
        }
    }
}
