using System.Globalization;
using System.Text;

// Purpose: Reads the messages of laboratory analysers. Only published formats are here: HL7 v2 results (ORU^R01, OUL^R22),
// ASTM E1394 records and plain CSV. A manufacturer's own format is added as another IAnalyserFormat, from its documentation.
namespace MedyxHMS.Services.Integration
{
    public sealed record AnalyserReading(string SampleId, string Code, string Value, string Unit, string Flag, DateTime? MeasuredAt, string DeviceStatus, IReadOnlyList<string> PatientNumbers);
    public sealed record AnalyserMessage(string ControlId, IReadOnlyList<AnalyserReading> Readings);

    /// <summary>The message cannot be read. The text is safe to show and to send back.</summary>
    public sealed class AnalyserFormatException : Exception { public AnalyserFormatException(string message) : base(message) { } }

    public interface IAnalyserFormat
    {
        string Name { get; }
        AnalyserMessage Read(string text, string sampleField);
    }

    public static class AnalyserFormats
    {
        public const int MaxLength = 262_144;
        public static readonly IReadOnlyList<IAnalyserFormat> All = new IAnalyserFormat[] { new Hl7Format(), new AstmFormat(), new CsvFormat() };
        public static IAnalyserFormat Get(string name) => All.FirstOrDefault(f => f.Name == name) ?? throw new AnalyserFormatException($"The format {name} is not known.");

        /// <summary>HL7 and ASTM times: yyyyMMdd[HHmm[ss]]; the rest is ignored.</summary>
        internal static DateTime? Time(string text)
        {
            var digits = new string(text.TakeWhile(char.IsAsciiDigit).ToArray());
            var format = digits.Length switch { >= 14 => "yyyyMMddHHmmss", >= 12 => "yyyyMMddHHmm", >= 8 => "yyyyMMdd", _ => null };
            return format != null && DateTime.TryParseExact(digits[..format.Length], format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
        }

        internal static string At(string[] parts, int index) => index >= 0 && index < parts.Length ? parts[index] : "";
    }

    public sealed class Hl7Format : IAnalyserFormat
    {
        public static readonly string[] SampleFields = { "SPM-2", "OBR-2", "OBR-3" };
        public string Name => "HL7";

        public AnalyserMessage Read(string text, string sampleField)
        {
            var segments = text.Trim('\u000b', '\u001c', '\r', '\n', ' ', '\uFEFF').Replace("\r\n", "\r").Replace('\n', '\r').Split('\r', StringSplitOptions.RemoveEmptyEntries);
            var header = segments.Length > 0 ? segments[0] : "";
            if (!header.StartsWith("MSH") || header.Length < 9) throw new AnalyserFormatException("The message does not begin with an MSH segment.");
            char field = header[3], component = header[4], repeat = header[5], escape = header[6], sub = header[7];
            string Plain(string s) => Unescape(s, field, component, repeat, escape, sub);
            string First(string f) => Plain(f.Split(repeat)[0].Split(component)[0].Split(sub)[0]).Trim();
            // MSH-1 is the separator itself, so MSH-n is at n-1.
            var msh = header.Split(field);
            var type = AnalyserFormats.At(msh, 8).Split(component);
            var name = type[0] + "^" + AnalyserFormats.At(type, 1);
            if (name is not ("ORU^R01" or "OUL^R22")) throw new AnalyserFormatException($"The message type {Short(name)} is not supported. Expected ORU^R01 or OUL^R22.");
            var control = AnalyserFormats.At(msh, 9);
            if (control.Length is 0 or > 100) throw new AnalyserFormatException("MSH-10 (message control id) is missing or too long.");

            var readings = new List<AnalyserReading>();
            var patient = new List<string>();
            string sample = "", specimen = "", measured = "";
            foreach (var segment in segments.Skip(1))
            {
                var f = segment.Split(field);
                switch (f[0])
                {
                    case "PID":
                        // PID-3 may repeat: number^...~number^...
                        patient = (AnalyserFormats.At(f, 3) + repeat + AnalyserFormats.At(f, 2)).Split(repeat).Select(First).Where(p => p.Length > 0).Distinct().ToList();
                        sample = specimen = "";
                        break;
                    case "SPM":
                        specimen = First(AnalyserFormats.At(f, 2));
                        break;
                    case "OBR":
                        sample = First(AnalyserFormats.At(f, sampleField == "OBR-2" ? 2 : 3));
                        measured = AnalyserFormats.At(f, 7);
                        break;
                    case "OBX":
                        var id = AnalyserFormats.At(f, 3).Split(component);
                        var time = AnalyserFormats.At(f, 14);
                        readings.Add(new(sampleField == "SPM-2" ? specimen : sample, Plain(id[0]).Trim(), Plain(AnalyserFormats.At(f, 5)).Trim(), First(AnalyserFormats.At(f, 6)), First(AnalyserFormats.At(f, 8)),
                            AnalyserFormats.Time(time.Length > 0 ? time : measured), First(AnalyserFormats.At(f, 11)), patient));
                        break;
                }
            }
            if (readings.Count == 0) throw new AnalyserFormatException("The message contains no result (OBX).");
            return new(control, readings);
        }

        private static string Short(string s) => new(s.Where(c => char.IsLetterOrDigit(c) || c == '^').Take(20).ToArray());

        private static string Unescape(string s, char field, char component, char repeat, char escape, char sub)
        {
            if (!s.Contains(escape)) return s;
            var text = new StringBuilder();
            for (var i = 0; i < s.Length; i++)
            {
                var end = s[i] == escape ? s.IndexOf(escape, i + 1) : -1;
                if (end < 0) { text.Append(s[i]); continue; }
                text.Append(s[(i + 1)..end] switch { "F" => field, "S" => component, "T" => sub, "R" => repeat, "E" => escape, _ => ' ' });
                i = end;
            }
            return text.ToString();
        }

        /// <summary>The answer an analyser waits for. AA: stored. AE: could not be read. AR: refused.</summary>
        public static string Acknowledge(string message, string code, string text = "")
        {
            var msh = (message.TrimStart('\u000b', '\r', '\n').Split('\r', '\n')[0] + "|||||||||||||").Split('|');
            string Safe(string s) => new(s.Where(c => c is >= ' ' and < (char)127 and not '|').Take(100).ToArray());
            var version = Safe(msh[11]);
            return $"MSH|^~\\&|MedyxHMS||{Safe(msh[2])}|{Safe(msh[3])}|{DateTime.Now:yyyyMMddHHmmss}||ACK|{Guid.NewGuid().ToString("N")[..20]}|P|{(version.Length > 0 ? version : "2.5.1")}\rMSA|{code}|{Safe(msh[9])}|{Safe(text)}\r";
        }
    }

    public sealed class AstmFormat : IAnalyserFormat
    {
        public string Name => "ASTM";

        public AnalyserMessage Read(string text, string sampleField)
        {
            var records = Unframe(text).Replace("\r\n", "\r").Replace('\n', '\r').Split('\r', StringSplitOptions.RemoveEmptyEntries).Select(r => r.Trim()).Where(r => r.Length > 0).ToList();
            if (records.Count == 0 || records[0].Length < 5 || records[0][0] != 'H') throw new AnalyserFormatException("The message does not begin with a header record (H).");
            if (records[^1][0] != 'L') throw new AnalyserFormatException("The message is incomplete: the terminator record (L) is missing.");
            // H|\^& names the separators: field, repeat, component, escape.
            char field = records[0][1], repeat = records[0][2], component = records[0][3];
            string First(string f) => f.Split(repeat)[0].Split(component)[0].Trim();
            var readings = new List<AnalyserReading>();
            var patient = new List<string>();
            var sample = "";
            foreach (var record in records)
            {
                var f = record.Split(field);
                switch (char.ToUpperInvariant(record[0]))
                {
                    case 'P':
                        patient = new[] { 2, 3, 4 }.Select(i => First(AnalyserFormats.At(f, i))).Where(p => p.Length > 0).Distinct().ToList();
                        sample = "";
                        break;
                    case 'O':
                        sample = First(AnalyserFormats.At(f, 2));
                        break;
                    case 'R':
                        // Universal test id: ^^^code. The first three parts are reserved.
                        var id = AnalyserFormats.At(f, 2).Split(repeat)[0].Split(component);
                        var code = AnalyserFormats.At(id, 3).Trim();
                        if (code.Length == 0) code = id.FirstOrDefault(p => p.Trim().Length > 0)?.Trim() ?? "";
                        var ended = AnalyserFormats.At(f, 12);
                        readings.Add(new(sample, code, AnalyserFormats.At(f, 3).Trim(), First(AnalyserFormats.At(f, 4)), First(AnalyserFormats.At(f, 6)), AnalyserFormats.Time(ended.Length > 0 ? ended : AnalyserFormats.At(f, 11)), First(AnalyserFormats.At(f, 8)), patient));
                        break;
                }
            }
            if (readings.Count == 0) throw new AnalyserFormatException("The message contains no result record (R).");
            var control = AnalyserFormats.At(records[0].Split(field), 2);
            return new(control.Length > 100 ? control[..100] : control, readings);
        }

        /// <summary>Removes the frames of ASTM E1381 (STX, number, text, ETX or ETB, checksum) and checks every checksum.</summary>
        public static string Unframe(string text)
        {
            const char Stx = '\u0002', Etx = '\u0003', Etb = '\u0017';
            if (!text.Contains(Stx)) return text;
            var content = new StringBuilder();
            for (var at = text.IndexOf(Stx); at >= 0; at = text.IndexOf(Stx, at + 1))
            {
                var end = text.IndexOfAny(new[] { Etx, Etb }, at);
                if (end < 0 || end + 2 >= text.Length || end < at + 2) throw new AnalyserFormatException("A frame of the message is incomplete.");
                var sum = text[(at + 1)..(end + 1)].Sum(c => c) % 256;
                if (!string.Equals(sum.ToString("X2"), text.Substring(end + 1, 2), StringComparison.OrdinalIgnoreCase)) throw new AnalyserFormatException("The checksum of a frame is wrong: the message was damaged on the way.");
                content.Append(text, at + 2, end - at - 2);
                at = end;
            }
            return content.ToString();
        }
    }

    /// <summary>Lines of sample,code,value,unit,flag. A first line that begins with "sample" is a heading.</summary>
    public sealed class CsvFormat : IAnalyserFormat
    {
        public string Name => "CSV";

        public AnalyserMessage Read(string text, string sampleField)
        {
            var lines = text.TrimStart('\uFEFF').Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count > 0 && lines[0].StartsWith("sample", StringComparison.OrdinalIgnoreCase)) lines.RemoveAt(0);
            if (lines.Count == 0) throw new AnalyserFormatException("The file contains no result.");
            return new("", lines.Select((line, i) =>
            {
                var p = line.Split(',').Select(x => x.Trim().Trim('"').Trim()).ToArray();
                if (p.Length < 3) throw new AnalyserFormatException($"Line {i + 1} needs at least sample, code and value.");
                return new AnalyserReading(p[0], p[1], p[2], AnalyserFormats.At(p, 3), AnalyserFormats.At(p, 4), null, "", Array.Empty<string>());
            }).ToList());
        }
    }
}
