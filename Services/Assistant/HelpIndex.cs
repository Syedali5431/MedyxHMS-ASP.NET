using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

// Purpose: The assistant's knowledge. Reads Help/topics/*.md (procedures written by people) and Help/pages.json
// (fields and buttons of the real pages, made by tests/browser/build-help-index.js) and finds the parts that fit a
// question. It holds no patient data. Files that change on disk are read again without a restart.
namespace MedyxHMS.Services.Assistant
{
    /// <summary>One question with its verified answer.</summary>
    public sealed record HelpSection(string Title, string Module, string Url, string Body)
    {
        /// <summary>The page a link should open: the page itself, or the list it is reached from when it needs a record.</summary>
        public string OpenUrl { get; init; } = Url;
        public string Keywords { get; init; } = "";
        /// <summary>"Patient": for the patient portal only. Empty: for staff.</summary>
        public string Audience { get; init; } = "";
        public IReadOnlyList<string> Buttons { get; init; } = Array.Empty<string>();
        /// <summary>How people ask for this in their own words (Help/examples.txt).</summary>
        public IReadOnlyList<string> Examples { get; init; } = Array.Empty<string>();
        /// <summary>Belongs to no page: anyone may read it.</summary>
        public bool IsGeneral => Url == "/";
    }

    public sealed record HelpField(string Label, bool Required, string Type);
    public sealed record HelpPage(string Url, string Title, List<HelpField> Fields, List<string> Buttons, List<string> Columns);

    /// <param name="Confidence">0 to 1: how much of the question is covered by the section.</param>
    public sealed record HelpHit(HelpSection Section, double Score, double Confidence);

    public sealed class HelpIndex
    {
        private sealed record Entry(HelpSection Section, Dictionary<string, double> Terms, HashSet<string> Strong, double Length, string[] Phrases);
        private sealed record Data(List<HelpSection> Sections, List<HelpPage> Pages, List<Entry> Entries, Dictionary<string, double> Idf, double AverageLength, DateTime Stamp, List<string> Problems);

        private readonly string _folder;
        private readonly ILogger<HelpIndex>? _logger;
        private readonly object _lock = new();
        private Data? _data;
        private DateTime _nextCheck = DateTime.MinValue;

        public HelpIndex(string folder, ILogger<HelpIndex>? logger = null)
        {
            _folder = folder;
            _logger = logger;
        }

        public IReadOnlyList<HelpSection> Sections => Current().Sections;
        public IReadOnlyList<HelpPage> Pages => Current().Pages;
        public IReadOnlyList<string> Problems => Current().Problems;
        public DateTime LastChanged => Current().Stamp;

        /// <summary>Reads all files again now.</summary>
        public void Refresh()
        {
            lock (_lock) { _data = Load(); _nextCheck = DateTime.UtcNow.AddMinutes(1); }
        }

        private Data Current()
        {
            lock (_lock)
            {
                if (_data == null || (DateTime.UtcNow >= _nextCheck && Stamp() != _data.Stamp)) _data = Load();
                if (DateTime.UtcNow >= _nextCheck) _nextCheck = DateTime.UtcNow.AddMinutes(1);
                return _data;
            }
        }

        private IEnumerable<string> Files() => Directory.Exists(_folder)
            ? Directory.EnumerateFiles(_folder, "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || f.EndsWith("pages.json", StringComparison.OrdinalIgnoreCase) || f.EndsWith("examples.txt", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.Ordinal)
            : Enumerable.Empty<string>();

        private DateTime Stamp() => Files().Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();

        private Data Load()
        {
            var sections = new List<HelpSection>();
            var pages = new List<HelpPage>();
            var problems = new List<string>();
            var examples = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Files())
            {
                try
                {
                    if (file.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) sections.AddRange(Parse(File.ReadAllText(file)));
                    else if (file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) foreach (var parts in File.ReadLines(file).Select(l => l.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length > 1)) examples[parts[0]] = parts[1..];
                    else pages = JsonSerializer.Deserialize<List<HelpPage>>(File.ReadAllText(file), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? pages;
                }
                catch (Exception ex) when (ex is IOException or JsonException or FormatException)
                {
                    problems.Add($"{Path.GetFileName(file)}: {ex.Message}");
                    _logger?.LogWarning(ex, "Help file {File} could not be read", file);
                }
            }
            sections = sections.Select(s => examples.TryGetValue(s.Title, out var own) ? s with { Examples = own } : s).ToList();
            foreach (var title in examples.Keys.Where(t => !sections.Any(s => s.Title.Equals(t, StringComparison.OrdinalIgnoreCase)))) problems.Add($"examples.txt: there is no topic \"{title}\".");
            if (sections.Count == 0) problems.Add($"No help topics were found in {_folder}.");

            var entries = sections.Select(s =>
            {
                var terms = new Dictionary<string, double>();
                var strong = new HashSet<string>();
                void Add(string text, double weight, bool isStrong)
                {
                    foreach (var term in Terms(text))
                    {
                        terms[term] = terms.GetValueOrDefault(term) + weight;
                        if (isStrong) strong.Add(term);
                    }
                }
                Add(s.Title, 3, true);
                Add(s.Keywords, 2, true);
                Add(s.Module, 1, true);
                Add(s.Body, 0.6, false);
                foreach (var example in s.Examples) Add(example, 1, true);
                var phrases = s.Keywords.Split(',').Select(k => Plain(k)).Where(k => k.Count(c => c == ' ') >= 4).ToArray(); // three words or more
                return new Entry(s, terms, strong, terms.Values.Sum(), phrases);
            }).ToList();

            var idf = entries.SelectMany(e => e.Terms.Keys).GroupBy(t => t)
                .ToDictionary(g => g.Key, g => Math.Log(1 + (entries.Count - g.Count() + 0.5) / (g.Count() + 0.5)));
            return new Data(sections, pages, entries, idf, entries.Count == 0 ? 1 : entries.Average(e => e.Length), Stamp(), problems);
        }

        /// <summary>Splits a topic file: "# Module", then "## Question", a "> url: ... | keywords: ..." line and the answer.</summary>
        public static List<HelpSection> Parse(string markdown)
        {
            var module = "";
            var result = new List<HelpSection>();
            foreach (var block in Regex.Split(markdown.Replace("\r\n", "\n"), @"^(?=#{1,2} )", RegexOptions.Multiline))
            {
                if (block.StartsWith("# ")) { module = block[2..].Split('\n')[0].Trim(); continue; }
                if (!block.StartsWith("## ")) continue;
                var lines = block[3..].Split('\n');
                var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var from = 1;
                if (lines.Length > 1 && lines[1].StartsWith('>'))
                {
                    from = 2;
                    foreach (var pair in lines[1][1..].Split('|'))
                    {
                        var at = pair.IndexOf(':');
                        if (at > 0) meta[pair[..at].Trim()] = pair[(at + 1)..].Trim();
                    }
                }
                if (!meta.TryGetValue("url", out var url)) throw new FormatException($"\"{lines[0].Trim()}\" has no url.");
                result.Add(new HelpSection(lines[0].Trim(), module, url, string.Join('\n', lines.Skip(from)).Trim())
                {
                    OpenUrl = meta.GetValueOrDefault("open", url),
                    Keywords = meta.GetValueOrDefault("keywords", ""),
                    Audience = meta.GetValueOrDefault("for", ""),
                    Buttons = meta.GetValueOrDefault("button", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                });
            }
            return result;
        }

        /// <summary>The best sections for a question, best first. Only sections that pass the filter are considered.</summary>
        public IReadOnlyList<HelpHit> Search(string question, Func<HelpSection, bool>? filter = null, int take = 4)
        {
            var data = Current();
            var query = Terms(question).Distinct().Select(t => data.Idf.ContainsKey(t) ? t : Nearest(t, data.Idf.Keys)).Distinct().ToList();
            if (query.Count == 0) return Array.Empty<HelpHit>();
            // A word the help does not know counts as rare: it lowers the confidence, so the assistant does not guess.
            var unknown = data.Idf.Count == 0 ? 1 : data.Idf.Values.Max();
            var total = query.Sum(t => data.Idf.GetValueOrDefault(t, unknown));
            var hits = new List<HelpHit>();
            var asked = Plain(question);
            foreach (var entry in data.Entries)
            {
                if (filter != null && !filter(entry.Section)) continue;
                double score = 0, covered = 0;
                foreach (var term in query)
                {
                    if (!entry.Terms.TryGetValue(term, out var weight)) continue;
                    var idf = data.Idf[term];
                    score += idf * weight * 2.2 / (weight + 1.2 * (0.4 + 0.6 * entry.Length / data.AverageLength));
                    covered += idf * (entry.Strong.Contains(term) ? 1 : 0.5);
                }
                if (score <= 0) continue;
                // Words of the title that are in the question: "register a patient" beats "register an emergency patient".
                var title = Terms(entry.Section.Title).Distinct().ToList();
                var fit = title.Count == 0 ? 0 : (double)title.Count(query.Contains) / title.Count;
                // A whole phrase the topic lists itself ("fell out of bed") says more than single words.
                var phrase = entry.Phrases.Any(asked.Contains);
                hits.Add(new HelpHit(entry.Section, score * (1 + 0.35 * fit) * (phrase ? 1.6 : 1), phrase ? Math.Max(0.9, covered / total) : covered / total));
            }
            return hits.OrderByDescending(h => h.Score).Take(take).ToList();
        }

        /// <summary>The captured facts of the page with this path (a record number at the end is ignored).</summary>
        public HelpPage? PageFor(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var parts = path.Split('?')[0].Trim('/').Split('/').Where(p => p.Length > 0 && !p.Any(char.IsDigit)).ToList();
            if (parts.Count > 1 && parts[^1].Equals("Index", StringComparison.OrdinalIgnoreCase)) parts.RemoveAt(parts.Count - 1);
            var route = "/" + string.Join('/', parts);
            return Pages.FirstOrDefault(p => p.Url.Split('?')[0].Equals(route, StringComparison.OrdinalIgnoreCase));
        }

        // ── Words ────────────────────────────────────────────────────────────

        private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
        {
            "a", "an", "the", "i", "me", "my", "we", "our", "you", "your", "it", "its", "this", "that", "these", "those", "is", "are", "was", "be", "been", "am", "do", "does", "did", "done",
            "how", "what", "where", "when", "which", "who", "why", "can", "could", "should", "would", "will", "shall", "may", "might", "must", "to", "of", "in", "on", "at", "for", "from", "by",
            "with", "and", "or", "if", "then", "than", "as", "so", "please", "tell", "want", "need", "like", "about", "into", "there", "here", "have", "has", "had", "get", "go", "use", "using",
            "system", "medyx", "medyxhms", "hms", "application", "app", "some", "any", "one", "s", "t", "just", "also", "way", "steps", "step", "exactly", "someone", "thing", "hi", "hello", "thanks",
        };

        // Different words people use for the same thing. The second word is the one that is counted.
        private static readonly Dictionary<string, string> Synonyms = new(StringComparer.Ordinal)
        {
            ["invoice"] = "bill", ["invoic"] = "bill", ["billing"] = "bill", ["laboratory"] = "lab", ["pathology"] = "lab", ["labs"] = "lab", ["enrol"] = "register", ["enroll"] = "register", ["signup"] = "register",
            ["registration"] = "register", ["create"] = "add", ["new"] = "add", ["make"] = "add", ["insert"] = "add", ["drug"] = "medicine", ["medication"] = "medicine", ["med"] = "medicine", ["meds"] = "medicine", ["pill"] = "medicine",
            ["physician"] = "doctor", ["dr"] = "doctor", ["employee"] = "staff", ["worker"] = "staff", ["rota"] = "roster", ["casualty"] = "emergency", ["ed"] = "emergency", ["er"] = "emergency",
            ["xray"] = "imaging", ["radiology"] = "imaging", ["scan"] = "imaging", ["modify"] = "change", ["edit"] = "change", ["update"] = "change", ["amend"] = "change", ["alter"] = "change", ["setting"] = "setting", ["configure"] = "setting", ["configuration"] = "setting",
            ["salary"] = "payroll", ["salaries"] = "payroll", ["wage"] = "payroll", ["vitals"] = "observation", ["obs"] = "observation", ["admission"] = "admit", ["inpatient"] = "admit", ["delete"] = "remove", ["erase"] = "remove",
            ["licence"] = "license", ["surgery"] = "operation", ["theatre"] = "operation", ["theater"] = "operation", ["ot"] = "operation", ["telemedicine"] = "online", ["video"] = "online", ["login"] = "signin", ["logon"] = "signin", ["logout"] = "signout", ["logoff"] = "signout",
            ["supplier"] = "vendor", ["analyzer"] = "analyser", ["colour"] = "color", ["branch"] = "hospital", ["authorize"] = "authorise", ["permission"] = "permission", ["right"] = "permission", ["privilege"] = "permission",
            ["print"] = "print", ["request"] = "order", ["see"] = "view", ["check"] = "view", ["look"] = "view", ["find"] = "view", ["show"] = "view", ["search"] = "view", ["record"] = "record", ["generate"] = "add", ["produce"] = "add", ["test"] = "test",
        };

        /// <summary>Small letters, one blank between the words and around them, so that whole words are compared.</summary>
        private static string Plain(string text) => " " + string.Join(' ', Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{Nd}]+").Select(m => m.Value)) + " ";

        /// <summary>The meaningful words of a text in a simple common form.</summary>
        public static IEnumerable<string> Terms(string text)
        {
            text = text.ToLower(CultureInfo.InvariantCulture).Replace("x-ray", "xray").Replace("back up", "backup").Replace("log in", "login").Replace("sign in", "login").Replace("log out", "logout").Replace("sign out", "logout")
                .Replace("signed out", "logout").Replace("two-step", "twostep").Replace("two step", "twostep").Replace("n't", "nt").Replace("’", "'").Replace("'s ", " ");
            foreach (Match match in Regex.Matches(text, @"[\p{L}\p{Nd}]+"))
            {
                var word = match.Value;
                if (StopWords.Contains(word)) continue;
                if (Synonyms.TryGetValue(word, out var same)) { yield return Stem(same); continue; }
                var stem = Stem(word);
                yield return Synonyms.TryGetValue(stem, out same) ? Stem(same) : stem;
            }
        }

        private static string Stem(string word)
        {
            if (word.Length > 4 && word.EndsWith("ies")) return word[..^3] + "y";
            if (word.Length > 5 && word.EndsWith("ing")) word = Undouble(word[..^3]);
            else if (word.Length > 4 && word.EndsWith("ed")) word = Undouble(word[..^2]);
            else if (word.Length > 3 && word.EndsWith("s") && !word.EndsWith("ss") && !word.EndsWith("us") && !word.EndsWith("is")) word = word[..^1];
            return word.Length > 4 && word.EndsWith('e') ? word[..^1] : word;
        }

        private static string Undouble(string word) => word.Length > 3 && word[^1] == word[^2] && word[^1] is not ('l' or 's') ? word[..^1] : word;

        /// <summary>A known word that differs by one typing mistake, or the word itself.</summary>
        private static string Nearest(string term, IEnumerable<string> known)
        {
            if (term.Length < 6) return term; // short words are too alike: "smart" is not "start"
            return known.Where(k => Math.Abs(k.Length - term.Length) <= 1 && k[0] == term[0] && OneMistake(k, term)).OrderBy(k => k, StringComparer.Ordinal).FirstOrDefault() ?? term;
        }

        private static bool OneMistake(string a, string b)
        {
            var start = 0;
            while (start < a.Length && start < b.Length && a[start] == b[start]) start++;
            var end = 0;
            while (end < a.Length - start && end < b.Length - start && a[^(end + 1)] == b[^(end + 1)]) end++;
            int restA = a.Length - start - end, restB = b.Length - start - end;
            return Math.Max(restA, restB) <= 1 || (restA == 2 && restB == 2 && a[start] == b[start + 1] && a[start + 1] == b[start]);
        }
    }
}
