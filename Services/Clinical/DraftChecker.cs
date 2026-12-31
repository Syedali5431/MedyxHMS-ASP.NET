using System.Text.RegularExpressions;

// Purpose: Compares every line the language model wrote with the entries of the record it names. The model is not trusted:
// what the record does not say is left out here, by rules, before a doctor sees the draft.
namespace MedyxHMS.Services.Clinical
{
    /// <param name="Important">The doctor is told when the draft does not mention it.</param>
    /// <param name="Sent">False: the entry did not fit and the model did not see it.</param>
    public sealed record DraftFact(int Number, string Text, bool Important = false, bool Sent = true);

    /// <param name="LeftOut">Why the line cannot be taken over; empty when it can.</param>
    /// <param name="Look">What the doctor should compare; empty when nothing was noticed.</param>
    public sealed record DraftLine(string Text, int[] Facts, string LeftOut = "", string Look = "");

    public static class DraftChecker
    {
        private static readonly Regex References = new(@"\[\s*(\d+(?:\s*,\s*\d+)*)\s*\]", RegexOptions.Compiled);
        private static readonly Regex SentenceEnd = new(@"(?<=[\p{L}\d%)][.!?])\s+(?=\p{Lu}\p{Ll}*\s)(?<!\b(?:Dr|Mr|Mrs|Ms|Prof|No|approx|vs)\.\s+)", RegexOptions.Compiled);
        private static readonly Regex Token = new(@"\d+(?:[.,/:]\d+)*|\p{L}+(?:'\p{L}+)?|[.;:,!?()]", RegexOptions.Compiled);

        // Words that add nothing to what the record says.
        private static readonly HashSet<string> Plain = Set(@"a an the this that these those and or of on in at to by for from with as is was were are be been being had has have did do does it its he she they his her their him them
            patient patients who which where when while during after before then until since also both each per into over about there all other further same still
            admitted admission admissions hospital ward stay stayed day days date time year years old age aged man woman male female person
            showed show shows shown revealed found finding findings recorded record measured noted reported stated described documented observed observation observations
            level levels value values result results test tests examination laboratory imaging scan report diagnosis diagnosed reason known history problem problems condition medicine medicines medication ordered prescribed order started start starting
            presented presenting complaint complained included including follows called name once first last");

        // Words that carry a judgement, a cause, a side or an act. Only the record may say them.
        private static readonly string[] Claims = Set(@"improved improving improvement better worse worsened deteriorated resolved recovered recovery cured healed stable unstable normal abnormal unremarkable likely probably possibly possible presumably suspected
            suggested suggesting suggests consistent confirmed confirming excluded due because caused causing secondary therefore thus hence resulting successful successfully uneventful complication complications complicated responded response effective well tolerated tolerating
            performed underwent done taken following next later indicate indicates indicated indicating indicative suggest suggestive imply implies implying reflecting should recommend recommended recommendation consider advised advice must needs needed plan planned continue continued administered given gave received treated treatment managed
            high low higher lower elevated raised decreased increased reduced rising falling severe mild moderate significant acute chronic left right bilateral positive negative critical safe unsafe fit ready").ToArray();

        private static readonly HashSet<string> No = Set("no not without never none nil neither nor denied denies deny denying cannot absent negative absence");
        private static readonly HashSet<string> Backwards = Set("not absent negative");
        private static readonly Dictionary<string, string> NumberWords = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" }.Select((w, i) => (w, i)).ToDictionary(x => x.w, x => x.i.ToString());
        private static readonly HashSet<string> Endings = new() { "", "s", "es", "ed", "d", "ing", "e", "y", "ies", "ied", "led", "ling", "ped", "ping", "ted", "ting" };

        private static readonly HashSet<string> Months = Set("jan feb mar apr may jun jul aug sep oct nov dec january february march april june july august september october november december");

        /// <summary>"Continue" and "review" in a note are a plan; "continued" and "reviewed" say that it was done.</summary>
        private static bool IsPlanOf(string done, string plan) => done.EndsWith("ed") && plan.Length > 2
            && (done == plan + "ed" || done == plan + "d" || plan.EndsWith('y') && done == plan[..^1] + "ied" || done == plan + plan[^1] + "ed");

        private static HashSet<string> Set(string words) => words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        private static bool IsNumber(string t) => char.IsDigit(t[0]);
        private static bool IsWord(string t) => char.IsLetter(t[0]);
        private static List<string> Tokens(string text) => Token.Matches(text.Replace('’', '\'').ToLowerInvariant()).Select(m => m.Value.EndsWith("'s") ? m.Value[..^2] : m.Value.EndsWith("n't") ? "not" : m.Value)
            .Select(t => NumberWords.GetValueOrDefault(t, t)).ToList();

        /// <summary>The same word in another form ("denied" and "denies"), never a similar one ("prednisone" and "prednisolone").</summary>
        public static bool SameWord(string a, string b)
        {
            if (a == b) return true;
            var n = 0;
            while (n < a.Length && n < b.Length && a[n] == b[n]) n++;
            return n >= 4 && Endings.Contains(a[n..]) && Endings.Contains(b[n..]);
        }

        private static bool Said(string word, IEnumerable<string> words) => words.Any(w => SameWord(w, word));

        /// <summary>For every word with a meaning: is it said, denied, or both?</summary>
        private static List<(string Word, bool Denied)> Meaning(List<string> tokens)
        {
            var denied = new bool[tokens.Count];
            for (var i = 0; i < tokens.Count; i++)
            {
                if (!No.Contains(tokens[i])) continue;
                Mark(i, 1);
                if (Backwards.Contains(tokens[i])) Mark(i, -1);
            }
            void Mark(int from, int step)
            {
                var words = 0;
                for (var i = from + step; i >= 0 && i < tokens.Count && words < 5; i += step)
                {
                    if (!IsWord(tokens[i]) && !IsNumber(tokens[i]) || tokens[i] is "but" or "and" && step > 0 && i + 1 < tokens.Count && tokens[i + 1] is "was" or "is") return;
                    if (IsWord(tokens[i]) && !Plain.Contains(tokens[i]) && !No.Contains(tokens[i])) { denied[i] = true; words++; }
                }
            }
            return tokens.Select((t, i) => (t, i)).Where(x => IsWord(x.t) && !Plain.Contains(x.t) && !No.Contains(x.t)).Select(x => (x.t, denied[x.i])).ToList();
        }

        /// <param name="medicines">Names of medicines the hospital knows, in small letters.</param>
        public static List<DraftLine> Check(string answer, IReadOnlyList<DraftFact> facts, IReadOnlySet<string> medicines)
        {
            var sent = facts.Where(f => f.Sent).ToDictionary(f => f.Number);
            var lines = new List<DraftLine>();
            foreach (var raw in answer.Split('\n'))
            {
                var numbers = References.Matches(raw).SelectMany(m => m.Groups[1].Value.Split(',')).Select(n => int.TryParse(n, out var i) ? i : 0).Distinct().ToArray();
                var text = Regex.Replace(References.Replace(raw, ""), @"\s+", " ").Trim(' ', '-', '*', '•', '#').Replace(" .", ".").Trim();
                if (text.Length < 3) continue;
                // Every sentence is compared by itself, so that a wrong one does not take the others with it or hide among them.
                foreach (var sentence in SentenceEnd.Split(text).Where(s => s.Length >= 3))
                {
                    var line = new DraftLine(sentence.Length > 1000 ? sentence[..1000] : sentence, numbers.Where(sent.ContainsKey).ToArray());
                    if (lines.Any(l => l.Text.Equals(line.Text, StringComparison.OrdinalIgnoreCase))) continue;
                    var why = sentence.Length > 1000 ? "The line is too long." : numbers.Length == 0 || line.Facts.Length != numbers.Length ? "No entry of the record is named for it." : null;
                    lines.Add(why != null ? line with { LeftOut = why } : Compare(line, line.Facts.Select(n => sent[n].Text).ToList(), medicines));
                }
            }
            return lines;
        }

        private static DraftLine Compare(DraftLine line, List<string> texts, IReadOnlySet<string> medicines)
        {
            var mine = Tokens(line.Text);
            var theirs = texts.Select(Tokens).ToList();
            var all = theirs.SelectMany(t => t).ToList();

            var number = mine.FirstOrDefault(t => IsNumber(t) && !all.Contains(t));
            if (number != null) return line with { LeftOut = $"The number {number} is not in the entry." };
            var month = Enumerable.Range(1, Math.Max(0, mine.Count - 1)).Where(i => IsNumber(mine[i - 1]) && Months.Contains(mine[i])).Select(i => mine[i]).FirstOrDefault(m => !all.Any(t => t.Length >= 3 && Months.Contains(t) && t[..3] == m[..3]));
            if (month != null) return line with { LeftOut = $"The month {month} is not in the entry." };
            var medicine = mine.FirstOrDefault(t => medicines.Contains(t) && !all.Contains(t));
            if (medicine != null) return line with { LeftOut = $"The medicine {medicine} is not in the entry." };
            var claim = mine.FirstOrDefault(t => IsWord(t) && Claims.Contains(t) && !Said(t, all));
            if (claim != null) return line with { LeftOut = $"The entry does not say \"{claim}\"." };

            var plan = mine.FirstOrDefault(t => !Plain.Contains(t) && !all.Contains(t) && all.Any(r => IsPlanOf(t, r)));
            if (plan != null) return line with { LeftOut = $"The entry does not say that it was {plan}. It may be a plan." };

            var record = theirs.SelectMany(Meaning).ToList();
            var said = Meaning(mine);
            if (mine.Any(No.Contains) && !all.Any(No.Contains)) return line with { LeftOut = "The entry does not deny anything." };
            foreach (var (word, denied) in said)
            {
                var there = record.Where(r => SameWord(r.Word, word)).ToList();
                if (there.Count > 0 && there.All(r => r.Denied != denied)) return line with { LeftOut = denied ? $"The entry does not deny \"{word}\"." : $"The entry denies \"{word}\"." };
            }

            var look = new List<string>();
            var unknown = said.Select(s => s.Word).Where(w => !Said(w, all)).Distinct().ToList();
            if (unknown.Count > 0) look.Add("Not in the entry: " + string.Join(", ", unknown));
            // A right number at the wrong place: the word before or after it must be the same as in the record.
            var misplaced = Enumerable.Range(0, mine.Count).Where(i => IsNumber(mine[i]) && !theirs.Any(t => Enumerable.Range(0, t.Count).Any(k => t[k] == mine[i] && Near(mine, i, t, k)))).Select(i => mine[i]).Distinct().ToList();
            if (misplaced.Count > 0) look.Add("Compare the number " + string.Join(", ", misplaced));
            return line with { Look = string.Join(". ", look) };
        }

        private static bool Near(List<string> a, int i, List<string> b, int k)
        {
            string? Beside(List<string> t, int at, int step) { for (var n = at + step; n >= 0 && n < t.Count; n += step) if (IsNumber(t[n]) || IsWord(t[n]) && !Plain.Contains(t[n])) return t[n]; return null; }
            var (before, after) = (Beside(a, i, -1), Beside(a, i, 1));
            return before != null && Beside(b, k, -1) is { } p && SameWord(p, before) || after != null && Beside(b, k, 1) is { } q && SameWord(q, after) || before == null && after == null;
        }

        /// <summary>Entries no usable line mentions, the important ones first.</summary>
        public static List<DraftFact> NotMentioned(IReadOnlyList<DraftFact> facts, IEnumerable<DraftLine> lines)
        {
            var used = lines.Where(l => l.LeftOut == "").SelectMany(l => l.Facts).ToHashSet();
            return facts.Where(f => !used.Contains(f.Number)).OrderByDescending(f => f.Important).ThenBy(f => f.Number).ToList();
        }
    }
}
