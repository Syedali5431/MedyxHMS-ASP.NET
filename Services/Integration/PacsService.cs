using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MedyxHMS.Services.Clinical;

// Purpose: The connection to the hospital's image archive (PACS) through DICOMweb: find a study, list its series, show a
// small preview. The images stay in the PACS. The browser never gets the address or the sign-in of the PACS.
namespace MedyxHMS.Services.Integration
{
    public sealed record PacsSeries(string Uid, string Modality, string Description, int Images);

    public class PacsService
    {
        public static readonly string[] SignIns = { "None", "Basic", "Bearer" };
        private const int MaxPreview = 5_000_000;
        private readonly ClinicalStore _store;
        private readonly IHttpClientFactory _http;

        public PacsService(ClinicalStore store, IHttpClientFactory http)
        {
            _store = store;
            _http = http;
        }

        public async Task<bool> IsOnAsync() => string.Equals(await _store.SettingAsync("Pacs:Enabled"), "true", StringComparison.OrdinalIgnoreCase);
        public static bool IsUid(string? uid) => uid is { Length: > 0 and <= 64 } && Regex.IsMatch(uid, @"^[0-9]+(\.[0-9]+)+$");

        private async Task<(byte[] Content, string Type)?> GetAsync(string path, string accept, int limit)
        {
            if (!await IsOnAsync()) throw new ClinicalException("No PACS is connected. Ask an administrator to connect it.");
            var signIn = await _store.SettingAsync("Pacs:SignIn", "None");
            if (!Uri.TryCreate((await _store.SettingAsync("Pacs:DicomWebUrl")).TrimEnd('/') + path, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http")) throw new ClinicalException("The PACS address in the settings is not valid.");
            if (signIn != "None" && url.Scheme != "https" && !url.IsLoopback) throw new ClinicalException("The PACS sign-in is sent over https only. Change the PACS address.");
            try
            {
                using var client = _http.CreateClient("pacs");
                client.Timeout = TimeSpan.FromSeconds(10);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Accept.ParseAdd(accept);
                var secret = Security.SecretProtector.Unprotect(await _store.SettingAsync("Pacs:Password")) ?? "";
                if (signIn == "Basic") request.Headers.Authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(await _store.SettingAsync("Pacs:Username") + ":" + secret)));
                if (signIn == "Bearer") request.Headers.Authorization = new("Bearer", secret);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound) return null;
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw new ClinicalException("The PACS refused the sign-in. Ask an administrator to check it.");
                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync();
                using var content = new MemoryStream();
                var buffer = new byte[81920];
                for (int n; (n = await stream.ReadAsync(buffer)) > 0;)
                {
                    content.Write(buffer, 0, n);
                    if (content.Length > limit) throw new ClinicalException("The answer of the PACS is too large.");
                }
                return (content.ToArray(), response.Content.Headers.ContentType?.MediaType ?? "");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or FormatException) { throw new ClinicalException("The PACS did not answer. Try again later."); }
        }

        private async Task<List<JsonElement>> ListAsync(string path)
        {
            if (await GetAsync(path, "application/dicom+json", 2_000_000) is not { } answer || answer.Content.Length == 0) return new();
            try
            {
                using var document = JsonDocument.Parse(answer.Content);
                if (document.RootElement.ValueKind != JsonValueKind.Array) throw new ClinicalException("The PACS sent an unexpected answer.");
                return document.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
            }
            catch (JsonException) { throw new ClinicalException("The PACS sent an unexpected answer."); }
        }

        /// <summary>First value of a DICOM JSON attribute as text.</summary>
        public static string Value(JsonElement item, string tag)
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(tag, out var a) || !a.TryGetProperty("Value", out var v) || v.ValueKind != JsonValueKind.Array || v.GetArrayLength() == 0) return "";
            return v[0].ValueKind switch { JsonValueKind.String => v[0].GetString() ?? "", JsonValueKind.Number => v[0].GetRawText(), JsonValueKind.Object => v[0].TryGetProperty("Alphabetic", out var n) ? n.GetString() ?? "" : "", _ => "" };
        }

        /// <summary>Finds the study of an order. It must be the only one, and of the same patient.</summary>
        public async Task<string> FindAsync(string orderNumber, string patientNumber)
        {
            var found = await ListAsync("/studies?AccessionNumber=" + Uri.EscapeDataString(orderNumber) + "&includefield=00100020&limit=2");
            if (found.Count == 0) throw new ClinicalException("The PACS has no study for this order yet.");
            if (found.Count > 1) throw new ClinicalException("The PACS has more than one study for this order. Type the right Study Instance UID.");
            RequireSamePatient(found[0], patientNumber);
            return Value(found[0], "0020000D") is { Length: > 0 } uid ? uid : throw new ClinicalException("The PACS answer contains no Study Instance UID.");
        }

        /// <summary>Checks a typed study: it must exist and belong to the patient.</summary>
        public async Task CheckAsync(string studyUid, string patientNumber)
        {
            var found = await ListAsync("/studies?StudyInstanceUID=" + studyUid + "&includefield=00100020&limit=2");
            if (found.Count == 0) throw new ClinicalException("The PACS has no study with this UID.");
            RequireSamePatient(found[0], patientNumber);
        }

        private static void RequireSamePatient(JsonElement study, string patientNumber)
        {
            var other = Value(study, "00100020").Trim();
            if (other.Length == 0) throw new ClinicalException("The PACS sent no patient number for this study, so it cannot be checked. It was not linked.");
            if (!string.Equals(other, patientNumber, StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("The images in the PACS belong to a different patient number. They were not linked. Tell the radiology department.");
        }

        public async Task<List<PacsSeries>> SeriesAsync(string studyUid) =>
            (await ListAsync($"/studies/{studyUid}/series?includefield=0008103E&includefield=00201209")).Select(s => new PacsSeries(Value(s, "0020000E"), Value(s, "00080060"), Value(s, "0008103E"), int.TryParse(Value(s, "00201209"), out var n) ? n : 0)).Where(s => IsUid(s.Uid)).Take(50).ToList();

        /// <summary>The first image of a series as a picture. For orientation only, not for diagnosis.</summary>
        public async Task<(byte[] Content, string Type)?> PreviewAsync(string studyUid, string seriesUid)
        {
            var first = (await ListAsync($"/studies/{studyUid}/series/{seriesUid}/instances?limit=1")).Select(i => Value(i, "00080018")).FirstOrDefault(IsUid);
            if (first == null || await GetAsync($"/studies/{studyUid}/series/{seriesUid}/instances/{first}/rendered?viewport=256,256", "image/jpeg, image/png", MaxPreview) is not { } picture) return null;
            var bytes = picture.Content;
            // The kind is taken from the content, not from what the other side says.
            return bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) ? (bytes, "image/jpeg") : bytes.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) ? (bytes, "image/png") : null;
        }

        /// <summary>Asks for one study, to check address and sign-in.</summary>
        public Task TestAsync() => ListAsync("/studies?limit=1");
    }
}
