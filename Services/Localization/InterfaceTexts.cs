using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;

// Purpose: the texts of the interface in other languages. The English text is the key, so a page keeps working when a
// translation is missing. Words that guide treatment stay English until a doctor of the hospital has approved them.
namespace MedyxHMS.Services.Localization
{
    public sealed record InterfaceLanguage(string Code, string Name, string EnglishName, bool RightToLeft);

    public static class InterfaceTexts
    {
        public static readonly InterfaceLanguage[] Languages =
        {
            new("en", "English", "English", false), new("es", "Español", "Spanish", false),
            new("fr", "Français", "French", false), new("ar", "العربية", "Arabic", true)
        };

        public sealed record Entry(string English, bool Clinical, IReadOnlyDictionary<string, string> Translations);

        private static Dictionary<string, Entry> _texts = new(StringComparer.Ordinal);
        private static volatile HashSet<string> _approved = new();

        public static IReadOnlyCollection<Entry> All => _texts.Values;

        /// <summary>Languages whose clinical words are approved. Set by <see cref="LanguageService"/>.</summary>
        public static void SetApproved(IEnumerable<string> codes) => _approved = codes.ToHashSet();

        public static InterfaceLanguage Language(string? code) => Languages.FirstOrDefault(l => l.Code == code) ?? Languages[0];
        public static InterfaceLanguage Current => Language(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

        public static void Load(string file) => _texts = Parse(File.ReadAllLines(file, Encoding.UTF8));

        public static Dictionary<string, Entry> Parse(IEnumerable<string> lines)
        {
            var texts = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var clinical = false;
            foreach (var line in lines)
            {
                if (line.StartsWith("# clinical", StringComparison.Ordinal)) clinical = true;
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split('|');
                if (parts.Length != Languages.Length) throw new InvalidDataException($"A line of the translations has {parts.Length} columns: {line}");
                texts.Add(parts[0], new Entry(parts[0], clinical, Languages.Skip(1).Select((l, i) => (l.Code, Text: parts[i + 1])).Where(t => t.Text.Length > 0).ToDictionary(t => t.Code, t => t.Text)));
            }
            return texts;
        }

        /// <summary>The text in the language of the reader, or null when it is not translated or not approved.</summary>
        public static string? Find(string text, string language)
        {
            if (language == "en") return null;
            if (!_texts.TryGetValue(text, out var entry)) return FromPattern(text, language);
            if (entry.Clinical && !_approved.Contains(language)) return null;
            return entry.Translations.GetValueOrDefault(language);
        }

        /// <summary>"Email is required", "Notes cannot exceed 500 characters": the sentence and the name of the field are translated apart.</summary>
        private static string? FromPattern(string text, string language)
        {
            const string required = " is required", longest = " cannot exceed ";
            if (text.EndsWith(required, StringComparison.Ordinal))
                return Find("{0}" + required, language) is { } pattern && Find(text[..^required.Length], language) is { } field ? pattern.Replace("{0}", field) : null;
            var at = text.IndexOf(longest, StringComparison.Ordinal);
            if (at <= 0 || !text.EndsWith(" characters", StringComparison.Ordinal)) return null;
            var number = text[(at + longest.Length)..^" characters".Length];
            return number.All(char.IsDigit) && Find("{0} cannot exceed {1} characters", language) is { } sentence && Find(text[..at], language) is { } name
                ? sentence.Replace("{1}", number).Replace("{0}", name) : null;
        }

        /// <summary>The text in the language of the reader, or the English text.</summary>
        public static string T(string text) => Find(text, Current.Code) ?? text;

        /// <summary>For PDF and Excel files: the fonts of the PDF have no Arabic letters, so these files stay in English there.</summary>
        public static string ForFile(string? text) => text == null ? "" : Current.RightToLeft ? text : T(text);

        /// <summary>Changes with every clinical translation of the language: an approval counts only for the words that were read.</summary>
        public static string ClinicalFingerprint(string language) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", _texts.Values.Where(t => t.Clinical)
                .OrderBy(t => t.English, StringComparer.Ordinal).Select(t => t.English + "=" + t.Translations.GetValueOrDefault(language))))));
    }

    /// <summary>Lets ASP.NET Core (labels, validation messages, IStringLocalizer in code) read the same texts.</summary>
    public sealed class InterfaceTextsLocalizer : IStringLocalizer, IStringLocalizerFactory
    {
        public LocalizedString this[string name]
        {
            get { var found = InterfaceTexts.Find(name, InterfaceTexts.Current.Code); return new LocalizedString(name, found ?? name, found == null); }
        }
        public LocalizedString this[string name, params object[] arguments]
        {
            get { var text = this[name]; return new LocalizedString(name, string.Format(CultureInfo.CurrentCulture, text.Value, arguments), text.ResourceNotFound); }
        }
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => InterfaceTexts.All.Select(t => this[t.English]);
        public IStringLocalizer Create(Type resourceSource) => this;
        public IStringLocalizer Create(string baseName, string location) => this;
    }

    /// <summary>
    /// Puts the translations into a finished page. A piece of text is replaced only when the whole piece is a known text of the
    /// interface; everything else, such as names and notes, is left as it was written. Scripts, styles and text boxes are not touched.
    /// </summary>
    public static class PageTranslator
    {
        private static readonly Regex Pieces = new(@"<!--.*?-->|<(script|style|textarea|pre|code)\b.*?</\1\s*>|<[a-zA-Z/!](?:[^>""']|""[^""]*""|'[^']*')*>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Attributes = new(@"\s(title|aria-label|placeholder|alt)=""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Lang = new(@"\slang=""[^""]*""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex HasValue = new(@"\svalue\s*=", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Translate(string html, string language)
        {
            var target = InterfaceTexts.Language(language);
            if (target.Code == "en") return html;
            var result = new StringBuilder(html.Length + 2048);
            var at = 0;
            string tag = "";
            var tagStart = 0;
            foreach (Match piece in Pieces.Matches(html))
            {
                Text(html[at..piece.Index]);
                at = piece.Index + piece.Length;
                tagStart = result.Length;
                tag = piece.Value;
                result.Append(piece.Groups[1].Success || tag.StartsWith("<!", StringComparison.Ordinal) ? tag : Tag(tag));
            }
            Text(html[at..]);
            return result.ToString();

            string Tag(string value)
            {
                if (Is(value, "<html")) return Lang.Replace(value, $" lang=\"{target.Code}\" dir=\"{(target.RightToLeft ? "rtl" : "ltr")}\"", 1);
                if (target.RightToLeft && Is(value, "<link")) return value.Replace("/css/bootstrap.min.css", "/css/bootstrap.rtl.min.css");
                if (target.RightToLeft && Is(value, "</head")) return "<link rel=\"stylesheet\" href=\"/css/right-to-left.css\" />" + value;
                return Attributes.Replace(value, m => Lookup(m.Groups[2].Value) is { } found ? $" {m.Groups[1].Value}=\"{Encode(found)}\"" : m.Value);
            }

            void Text(string text)
            {
                if (string.IsNullOrWhiteSpace(text) || tag.Contains("translate=\"no\"", StringComparison.Ordinal)) { result.Append(text); return; }
                var core = text.Trim();
                var found = Is(tag, "<title") ? Title(core) : Lookup(core);
                if (found == null) { result.Append(text); return; }
                // A list entry without a value sends its text: what is sent must stay English.
                if (Is(tag, "<option") && !HasValue.IsMatch(tag))
                    result.Insert(tagStart + "<option".Length, $" value=\"{core.Replace("\"", "&quot;")}\"");
                var start = text.IndexOf(core, StringComparison.Ordinal);
                result.Append(text, 0, start).Append(Encode(found)).Append(text, start + core.Length, text.Length - start - core.Length);
            }

            string? Title(string core)
            {
                var cut = core.IndexOf(" - ", StringComparison.Ordinal);
                return cut > 0 && Lookup(core[..cut]) is { } found ? found + WebUtility.HtmlDecode(core[cut..]) : Lookup(core);
            }

            string? Lookup(string encoded)
            {
                if (encoded.Length > 400) return null;
                var text = WebUtility.HtmlDecode(encoded).Trim();
                if (InterfaceTexts.Find(text, target.Code) is { } whole) return whole;
                foreach (var end in new[] { ":", " *", "*", "..." })
                    if (text.EndsWith(end, StringComparison.Ordinal) && InterfaceTexts.Find(text[..^end.Length].TrimEnd(), target.Code) is { } part) return part + end;
                return null;
            }
        }

        private static bool Is(string tag, string start) => tag.StartsWith(start, StringComparison.OrdinalIgnoreCase) && (tag.Length == start.Length || !char.IsLetterOrDigit(tag[start.Length]));
        private static string Encode(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
