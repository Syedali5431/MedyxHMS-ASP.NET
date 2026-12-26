using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

// Purpose: Reads and searches for the FHIR interface. The hospital filter of the database context is on for every
// request; on top of it a client sees only patients who have a record at its hospital and whose chart is not confidential.
namespace MedyxHMS.Services.Integration
{
    /// <summary>A refusal in the form of FHIR: HTTP status, issue code and a text without internal details.</summary>
    public sealed class FhirException : Exception
    {
        public int Status { get; }
        public string Code { get; }
        public FhirException(int status, string code, string message) : base(message) { Status = status; Code = code; }
        public static FhirException Invalid(string message) => new(400, "invalid", message);
        public static FhirException NotFound() => new(404, "not-found", "The resource was not found.");
    }

    public sealed record FhirPage(IReadOnlyList<JsonObject> Items, int Total, int Offset, int Count);

    public class FhirService
    {
        /// <summary>Resource types and their search parameters. The capability statement is made from this list.</summary>
        public static readonly IReadOnlyDictionary<string, string[]> Supported = new Dictionary<string, string[]>
        {
            ["Patient"] = new[] { "_id", "identifier", "name", "family", "given", "birthdate", "gender" },
            ["Practitioner"] = new[] { "_id", "identifier", "name" },
            ["Organization"] = new[] { "_id", "identifier", "name" },
            ["Encounter"] = new[] { "_id", "patient", "date", "status" },
            ["Appointment"] = new[] { "_id", "patient", "date", "status" },
            ["Observation"] = new[] { "_id", "patient", "date", "status", "category" },
            ["Condition"] = new[] { "_id", "patient", "clinical-status" },
            ["AllergyIntolerance"] = new[] { "_id", "patient", "clinical-status" },
            ["MedicationRequest"] = new[] { "_id", "patient", "date", "status" },
            ["MedicationAdministration"] = new[] { "_id", "patient", "date", "status" },
            ["DiagnosticReport"] = new[] { "_id", "patient", "date", "status", "category" },
            ["ServiceRequest"] = new[] { "_id", "patient", "date", "status" },
            ["Procedure"] = new[] { "_id", "patient", "date", "status" },
            ["DocumentReference"] = new[] { "_id", "patient", "date" },
        };
        public static readonly string[] Shared = { "Patient", "Practitioner", "Organization" };
        public const int MaxCount = 100;
        private const int DefaultCount = 20;

        private readonly ApplicationDbContext _db;
        public FhirService(ApplicationDbContext db) => _db = db;

        /// <summary>Set for clients with the right "National". Without it none of these details is loaded or searched.</summary>
        public bool National { get; set; }

        /// <summary>Set for clients with the right "Snomed": vital signs carry the SNOMED CT codes of AU Core beside the LOINC codes.</summary>
        public bool Snomed { get; set; }

        /// <summary>Set when a person allowed an app to read one patient: nobody else can be found or read.</summary>
        public int? OnlyPatientId { get; set; }

        private async Task<List<FhirEntry>> PeopleAsync(List<Patient> found)
        {
            var ids = found.Select(p => p.Id).ToList();
            var more = National ? await _db.PatientNationalDetails.AsNoTracking().Where(d => ids.Contains(d.PatientId)).ToDictionaryAsync(d => d.PatientId) : new();
            return found.Select(p => FhirMapper.Patient(p, more.GetValueOrDefault(p.Id))).ToList();
        }

        private async Task<List<FhirEntry>> PeopleAsync(List<Doctor> found)
        {
            var ids = found.Select(d => d.Id).ToList();
            var more = National ? await _db.DoctorNationalNumbers.AsNoTracking().Where(d => ids.Contains(d.DoctorId)).ToDictionaryAsync(d => d.DoctorId) : new();
            return found.Select(d => FhirMapper.Practitioner(d, more.GetValueOrDefault(d.Id))).ToList();
        }

        private async Task<List<FhirEntry>> PlacesAsync(List<Hospital> found)
        {
            var ids = found.Select(h => h.Id).ToList();
            var more = National ? await _db.HospitalNationalNumbers.AsNoTracking().Where(h => ids.Contains(h.HospitalId)).ToDictionaryAsync(h => h.HospitalId) : new();
            return found.Select(h => FhirMapper.Organization(h, more.GetValueOrDefault(h.Id))).ToList();
        }

        /// <summary>"address|number" or a number alone. A number alone is the hospital's own; a national one is found with its address only.</summary>
        private (string? System, string? Number) IdentifierOf(string? text, params string[] national)
        {
            if (text == null) return (null, null);
            var parts = text.Split('|', 2);
            var number = parts[^1].Trim();
            if (parts.Length == 1 || !national.Contains(parts[0])) return (null, number);
            if (!National) throw new FhirException(403, "forbidden", "This client may not search by national numbers.");
            return (parts[0], AustralianNumbers.Digits(number).ToUpperInvariant());
        }

        // ── Access ───────────────────────────────────────────────
        private IQueryable<Patient> Visible() => _db.Patients.AsNoTracking().Where(p => (OnlyPatientId == null || p.Id == OnlyPatientId)
            && !_db.PatientRestrictions.Any(r => r.PatientId == p.Id && r.IsActive)
            && (_db.Appointments.Any(a => a.PatientId == p.Id) || _db.OPDVisits.Any(a => a.PatientId == p.Id) || _db.IPDAdmissions.Any(a => a.PatientId == p.Id) || _db.EmergencyVisits.Any(a => a.PatientId == p.Id)
                || _db.LabResults.Any(a => a.PatientId == p.Id) || _db.RadiologyResults.Any(a => a.PatientId == p.Id) || _db.Bills.Any(a => a.PatientId == p.Id) || _db.ClinicalOrders.Any(a => a.PatientId == p.Id)));

        /// <summary>A patient that may be given to an app, or null.</summary>
        public Task<Patient?> VisiblePatientAsync(int id) => Visible().FirstOrDefaultAsync(p => p.Id == id);

        /// <summary>For the page on which a person chooses the patient: name or number, at most 15.</summary>
        public async Task<List<Patient>> FindPatientsAsync(string? text)
        {
            text = text?.Trim() ?? "";
            return text.Length is < 2 or > 100 ? new() : await Visible().Where(p => p.PatientId == text || (p.FirstName + " " + p.LastName).Contains(text)).OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id).Take(15).ToListAsync();
        }

        // ── Read ─────────────────────────────────────────────────
        public async Task<(JsonObject Resource, int? PatientId)> ReadAsync(string type, string id)
        {
            if (Shared.Contains(type))
            {
                if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) throw FhirException.NotFound();
                var entry = type switch
                {
                    "Patient" => await Visible().FirstOrDefaultAsync(p => p.Id == number) is { } p ? (await PeopleAsync(new List<Patient> { p }))[0] : null,
                    "Practitioner" => await _db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.Id == number) is { } d ? (await PeopleAsync(new List<Doctor> { d }))[0] : null,
                    _ => await _db.Hospitals.AsNoTracking().FirstOrDefaultAsync(h => h.Id == number) is { } h ? (await PlacesAsync(new List<Hospital> { h }))[0] : null
                };
                return entry == null ? throw FhirException.NotFound() : (entry.Resource, type == "Patient" ? number : null);
            }
            // Not found and not allowed look the same, so that nobody can find out which records exist.
            var patientId = await OwnerAsync(type, id);
            if (patientId == null || !await Visible().AnyAsync(p => p.Id == patientId)) throw FhirException.NotFound();
            var found = (await LoadAsync(type, patientId.Value)).FirstOrDefault(e => e.Id == id) ?? throw FhirException.NotFound();
            return (found.Resource, patientId);
        }

        private async Task<int?> OwnerAsync(string type, string id)
        {
            var parts = id.Split('-');
            var prefix = parts.Length > 1 ? parts[0] : "";
            if (!int.TryParse(parts.Length > 1 ? parts[1] : parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return null;
            IQueryable<int>? owner = (type, prefix) switch
            {
                ("Encounter", "opd") => _db.OPDVisits.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Encounter", "ipd") => _db.IPDAdmissions.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Encounter", "ed") => _db.EmergencyVisits.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Appointment", "") => _db.Appointments.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Observation", "vital") => _db.VitalSigns.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Observation" or "DiagnosticReport", "lab") => _db.LabResults.Where(x => x.Id == n).Select(x => x.PatientId),
                ("DiagnosticReport", "imaging") => _db.RadiologyResults.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Condition", "") => _db.PatientProblems.Where(x => x.Id == n).Select(x => x.PatientId),
                ("AllergyIntolerance", "") => _db.PatientAllergies.Where(x => x.Id == n).Select(x => x.PatientId),
                ("AllergyIntolerance", "text") => _db.Patients.Where(x => x.Id == n).Select(x => x.Id),
                ("MedicationRequest", "") => _db.MedicationOrders.Where(x => x.Id == n).Select(x => x.PatientId),
                ("MedicationAdministration", "") => _db.MedicationAdministrations.Where(x => x.Id == n).Select(x => x.MedicationOrder.PatientId),
                ("ServiceRequest", "") => _db.ClinicalOrders.Where(x => x.Id == n).Select(x => x.PatientId),
                ("Procedure", "") => _db.OTSchedules.Where(x => x.Id == n).Select(x => x.PatientId),
                ("DocumentReference", "") => _db.DischargeSummaries.Where(x => x.Id == n).Select(x => x.PatientId),
                _ => null
            };
            var found = owner == null ? new List<int>() : await owner.Take(1).ToListAsync();
            return found.Count == 0 ? null : found[0];
        }

        /// <summary>All resources of a type for one patient. Drafts of results and entries made in error are left out.</summary>
        private async Task<List<FhirEntry>> LoadAsync(string type, int patientId)
        {
            switch (type)
            {
                case "Encounter":
                    return (await _db.OPDVisits.AsNoTracking().Include(x => x.Doctor).Where(x => x.PatientId == patientId).ToListAsync()).Select(FhirMapper.Encounter)
                        .Concat((await _db.IPDAdmissions.AsNoTracking().Include(x => x.Doctor).Where(x => x.PatientId == patientId).ToListAsync()).Select(FhirMapper.Encounter))
                        .Concat((await _db.EmergencyVisits.AsNoTracking().Include(x => x.Doctor).Where(x => x.PatientId == patientId).ToListAsync()).Select(FhirMapper.Encounter)).ToList();
                case "Appointment":
                    var slots = await _db.DoctorShifts.AsNoTracking().Where(s => s.IsActive && _db.Appointments.Any(a => a.PatientId == patientId && a.DoctorId == s.DoctorId)).ToListAsync();
                    return (await _db.Appointments.AsNoTracking().Include(x => x.Doctor).Where(x => x.PatientId == patientId).ToListAsync()).Select(a => FhirMapper.Appointment(a, slots.FirstOrDefault(s => s.DoctorId == a.DoctorId && s.DayOfWeek == (int)a.AppointmentDate.DayOfWeek && s.StartTime <= a.AppointmentTime && s.EndTime > a.AppointmentTime)?.SlotDurationMinutes)).ToList();
                case "Observation":
                    return (await _db.VitalSigns.AsNoTracking().Where(x => x.PatientId == patientId && !x.IsStruckOut).ToListAsync()).SelectMany(v => FhirMapper.Observations(v, Snomed))
                        .Concat((await LabAsync(patientId)).Select(FhirMapper.Observation)).ToList();
                case "DiagnosticReport":
                    var studies = await _db.ImagingStudies.AsNoTracking().Include(s => s.RadiologyResult).ThenInclude(r => r.RadiologyTest).Where(s => s.RadiologyResult.PatientId == patientId && s.AuthorisedAt != null).ToListAsync();
                    return (await LabAsync(patientId)).Select(FhirMapper.Report).Concat(studies.Select(s => FhirMapper.Report(s.RadiologyResult, s))).ToList();
                case "Condition":
                    return (await _db.PatientProblems.AsNoTracking().Where(x => x.PatientId == patientId && x.Status != "Entered in error").ToListAsync()).Select(FhirMapper.Condition).ToList();
                case "AllergyIntolerance":
                    var reviews = await _db.PatientAllergyReviews.AsNoTracking().Where(r => r.PatientId == patientId).ToDictionaryAsync(r => r.PatientAllergyId);
                    var listed = await _db.PatientAllergies.AsNoTracking().Where(x => x.PatientId == patientId && x.Status != "Entered in error").ToListAsync();
                    var patient = await _db.Patients.AsNoTracking().FirstAsync(p => p.Id == patientId);
                    var keys = listed.Select(a => ChartService.SubstanceKey(a.Substance)).ToHashSet();
                    return listed.Select(a => FhirMapper.Allergy(a, reviews.GetValueOrDefault(a.Id)))
                        .Concat(DecisionSupportService.LegacyAllergies(patient.Allergies).Where(t => !keys.Contains(ChartService.SubstanceKey(t))).Select((t, i) => FhirMapper.AllergyText(patient, t, i + 1))).ToList();
                case "MedicationRequest":
                case "MedicationAdministration":
                    var orders = await _db.MedicationOrders.AsNoTracking().Include(o => o.Administrations).Where(o => o.PatientId == patientId).ToListAsync();
                    var ids = orders.Select(o => o.MedicineId).ToList();
                    var links = await _db.MedicineLinks.IgnoreQueryFilters().AsNoTracking().Where(l => ids.Contains(l.MedicineId)).ToDictionaryAsync(l => l.MedicineId);
                    MedicineLink? Link(MedicationOrder o) => o.MedicineId is { } m ? links.GetValueOrDefault(m) : null;
                    return type == "MedicationRequest" ? orders.Select(o => FhirMapper.MedicationRequest(o, Link(o))).ToList()
                        : orders.SelectMany(o => o.Administrations.Select(a => FhirMapper.Administration(a, o, Link(o)))).ToList();
                case "ServiceRequest":
                    return (await _db.ClinicalOrders.AsNoTracking().Where(o => o.PatientId == patientId && o.OrderType != ClinicalOrder.Medication).ToListAsync()).Select(FhirMapper.ServiceRequest).ToList();
                case "Procedure":
                    return (await _db.OTSchedules.AsNoTracking().Where(s => s.PatientId == patientId).ToListAsync()).Select(FhirMapper.Procedure).ToList();
                case "DocumentReference":
                    return (await _db.DischargeSummaries.AsNoTracking().Where(d => d.PatientId == patientId && d.Status == DischargeSummary.StatusCompleted).ToListAsync()).Select(FhirMapper.Document).ToList();
                default: throw new FhirException(404, "not-supported", "This resource type is not supported.");
            }
        }

        private Task<List<LabResult>> LabAsync(int patientId) =>
            _db.LabResults.AsNoTracking().Include(r => r.LabTest).Where(r => r.PatientId == patientId && r.Status == "Completed").ToListAsync();

        // ── Search ───────────────────────────────────────────────
        public async Task<(FhirPage Page, int? PatientId)> SearchAsync(string type, IReadOnlyDictionary<string, string> query)
        {
            string? Get(string key) => query.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
            var allowed = Supported[type];
            // A parameter that is ignored would give a wider answer than the one asked for, so it is refused.
            if (query.Keys.FirstOrDefault(k => !allowed.Contains(k) && k is not ("_count" or "_offset" or "_format")) is { } unknown) throw FhirException.Invalid($"The search parameter \"{Clean(unknown)}\" is not supported for {type}.");
            var count = Whole(Get("_count"), "_count", DefaultCount);
            var offset = Whole(Get("_offset"), "_offset", 0);
            count = Math.Min(count, MaxCount);

            if (Shared.Contains(type))
            {
                var ids = Get("_id")?.Split(',').Select(i => int.TryParse(i, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1).ToList();
                var name = Get("name");
                if (type == "Practitioner")
                {
                    var (register, number) = IdentifierOf(Get("identifier"), FhirMapper.HpiISystem);
                    return (await PageAsync(_db.Doctors.AsNoTracking().Where(d => (ids == null || ids.Contains(d.Id)) && (name == null || (d.FirstName + " " + d.LastName).Contains(name)) && (number == null || (register == null ? d.LicenseNumber == number : _db.DoctorNationalNumbers.Any(n => n.DoctorId == d.Id && n.HpiI == number && n.HpiI != "")))).OrderBy(d => d.Id), PeopleAsync, offset, count), null);
                }
                if (type == "Organization")
                {
                    var (register, number) = IdentifierOf(Get("identifier"), FhirMapper.HpiOSystem, FhirMapper.AbnSystem);
                    return (await PageAsync(_db.Hospitals.AsNoTracking().Where(h => (ids == null || ids.Contains(h.Id)) && (name == null || h.Name.Contains(name)) && (number == null || (register == null ? h.Code == number
                        : _db.HospitalNationalNumbers.Any(n => n.HospitalId == h.Id && number != "" && (register == FhirMapper.AbnSystem ? n.Abn : n.HpiO) == number)))).OrderBy(h => h.Id), PlacesAsync, offset, count), null);
                }
                var (system, wantedNumber) = IdentifierOf(Get("identifier"), FhirMapper.IhiSystem, FhirMapper.MedicareSystem, FhirMapper.DvaSystem);
                string? family = Get("family"), given = Get("given"), gender = Get("gender");
                if (ids == null && name == null && wantedNumber == null && family == null && given == null && Get("birthdate") == null) throw FhirException.Invalid("Search patients by _id, identifier, name, family, given or birthdate.");
                if (new[] { name, family, given }.Any(t => t is { Length: < 2 })) throw FhirException.Invalid("Enter at least two letters of a name.");
                if (gender != null && gender is not ("male" or "female" or "other" or "unknown")) throw FhirException.Invalid("gender must be male, female, other or unknown.");
                var patients = Visible();
                if (ids != null) patients = patients.Where(p => ids.Contains(p.Id));
                if (wantedNumber != null) patients = system switch
                {
                    null => patients.Where(p => p.PatientId == wantedNumber),
                    _ when wantedNumber == "" => patients.Where(p => false),
                    FhirMapper.IhiSystem => patients.Where(p => _db.PatientNationalDetails.Any(d => d.PatientId == p.Id && d.Ihi == wantedNumber)),
                    FhirMapper.MedicareSystem => patients.Where(p => _db.PatientNationalDetails.Any(d => d.PatientId == p.Id && d.MedicareNumber == wantedNumber)),
                    _ => patients.Where(p => _db.PatientNationalDetails.Any(d => d.PatientId == p.Id && d.DvaNumber == wantedNumber))
                };
                if (name != null) patients = patients.Where(p => (p.FirstName + " " + p.LastName).Contains(name));
                if (family != null) patients = patients.Where(p => p.LastName.StartsWith(family));
                if (given != null) patients = patients.Where(p => p.FirstName.StartsWith(given));
                var stored = gender == null ? null : char.ToUpperInvariant(gender[0]) + gender[1..];
                if (gender != null) patients = gender == "unknown" ? patients.Where(p => p.Gender != "Male" && p.Gender != "Female" && p.Gender != "Other") : patients.Where(p => p.Gender == stored);
                if (Get("birthdate") is { } born)
                {
                    var (from, to) = Range(born, "birthdate");
                    patients = patients.Where(p => p.DateOfBirth >= from && p.DateOfBirth < to);
                }
                return (await PageAsync(patients.OrderBy(p => p.Id), PeopleAsync, offset, count), null);
            }

            // Clinical data is given for one patient at a time, never for all.
            var wanted = Get("patient");
            var id = Get("_id");
            if (wanted == null && id == null) throw FhirException.Invalid($"The search parameter \"patient\" is needed for {type}.");
            if (wanted == null)
            {
                try
                {
                    var (one, owner) = await ReadAsync(type, id!);
                    return (new FhirPage(new[] { one }, 1, 0, count), owner);
                }
                catch (FhirException ex) when (ex.Status == 404) { return (new FhirPage(Array.Empty<JsonObject>(), 0, 0, count), null); }
            }
            if (wanted.StartsWith("Patient/")) wanted = wanted[8..];
            if (!int.TryParse(wanted, NumberStyles.None, CultureInfo.InvariantCulture, out var patientId)) throw FhirException.Invalid("patient must be the id of a Patient resource.");
            if (!await Visible().AnyAsync(p => p.Id == patientId)) return (new FhirPage(Array.Empty<JsonObject>(), 0, 0, count), null);
            IEnumerable<FhirEntry> entries = await LoadAsync(type, patientId);
            if (id != null) entries = entries.Where(e => id.Split(',').Contains(e.Id));
            if ((Get("status") ?? Get("clinical-status")) is { } status) { var any = status.Split(',').Select(s => s.Split('|').Last()).ToList(); entries = entries.Where(e => any.Contains(e.Status)); }
            if (Get("category") is { } category) { var any = category.Split(',').Select(s => s.Split('|').Last()).ToList(); entries = entries.Where(e => any.Contains(e.Category)); }
            if (Get("date") is { } dates)
                foreach (var part in dates.Split('&'))
                {
                    var (from, to) = Range(part, "date");
                    entries = entries.Where(e => e.Date >= from && e.Date < to);
                }
            var all = entries.OrderByDescending(e => e.Date).ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
            return (new FhirPage(all.Skip(offset).Take(count).Select(e => e.Resource).ToList(), all.Count, offset, count), patientId);
        }

        private static async Task<FhirPage> PageAsync<T>(IQueryable<T> query, Func<List<T>, Task<List<FhirEntry>>> map, int offset, int count) =>
            new((await map(await query.Skip(offset).Take(count).ToListAsync())).Select(x => x.Resource).ToList(), await query.CountAsync(), offset, count);

        private static int Whole(string? text, string name, int fallback) => text == null ? fallback
            : int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : throw FhirException.Invalid($"{name} must be a whole number.");

        private static string Clean(string text) => new(text.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ':').Take(40).ToArray());

        /// <summary>FHIR dates: a year, month, day or moment, optionally with eq, ge, gt, le or lt in front.</summary>
        public static (DateTime From, DateTime To) Range(string text, string name)
        {
            var prefix = text.Length > 2 && char.IsLetter(text[0]) ? text[..2] : "eq";
            var value = prefix == "eq" && !text.StartsWith("eq") ? text : text[2..];
            DateTime from, to;
            if (DateTime.TryParseExact(value, "yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out from)) to = from.AddYears(1);
            else if (DateTime.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out from)) to = from.AddMonths(1);
            else if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out from)) to = from.AddDays(1);
            else if (value.Contains('T') && DateTimeOffset.TryParse(value.Replace(' ', '+'), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var moment)) { from = moment.LocalDateTime; to = from.AddSeconds(1); }
            else throw FhirException.Invalid($"{name} is not a valid date.");
            return prefix switch
            {
                "eq" => (from, to), "ge" => (from, DateTime.MaxValue), "gt" => (to, DateTime.MaxValue), "le" => (DateTime.MinValue, to), "lt" => (DateTime.MinValue, from),
                _ => throw FhirException.Invalid($"{name} has an unknown prefix. Use eq, ge, gt, le or lt.")
            };
        }
    }

    /// <summary>Clients of the interface: their secrets and short-lived access tokens.</summary>
    public class FhirAccess
    {
        public static readonly TimeSpan TokenLife = TimeSpan.FromMinutes(15);
        private readonly ApplicationDbContext _db;
        private readonly ITimeLimitedDataProtector _tokens;

        public FhirAccess(ApplicationDbContext db, IDataProtectionProvider protection)
        {
            _db = db;
            _tokens = protection.CreateProtector("MedyxHMS.FhirAccessToken").ToTimeLimitedDataProtector();
        }

        public static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

        public static (string ClientId, string Secret) NewCredentials() =>
            ("medyx-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant(), Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant());

        private static bool IsUsable(FhirClient? c) => c is { IsActive: true } && c.ExpiresAt > DateTime.Now && c.Hospital.IsActive;

        /// <summary>An access token for the right credentials, or null.</summary>
        public async Task<(string Token, FhirClient Client)?> SignInAsync(string? clientId, string? secret)
        {
            var client = string.IsNullOrEmpty(clientId) ? null : await _db.FhirClients.Include(c => c.Hospital).FirstOrDefaultAsync(c => c.ClientId == clientId);
            // The comparison takes the same time for unknown clients and wrong secrets.
            var right = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(client?.SecretHash is { Length: 64 } h ? h : new string('0', 64)), Encoding.ASCII.GetBytes(Hash(secret ?? "")));
            if (!right || !IsUsable(client)) return null;
            // An app in which people sign in never gets the data of a whole hospital.
            if (await _db.FhirApps.AnyAsync(a => a.FhirClientId == client!.Id)) return null;
            client!.LastUsedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return (_tokens.Protect($"{client.Id}|{client.SecretHash[..16]}", TokenLife), client);
        }

        /// <summary>The client of a token. It is looked up on every request, so switching a client off works at once.</summary>
        public async Task<FhirClient?> ClientOfAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 2000) return null;
            string[] parts;
            try { parts = _tokens.Unprotect(token).Split('|'); }
            catch (Exception ex) when (ex is CryptographicException or FormatException) { return null; }
            if (parts.Length != 2 || !int.TryParse(parts[0], out var id)) return null;
            var client = await _db.FhirClients.AsNoTracking().Include(c => c.Hospital).FirstOrDefaultAsync(c => c.Id == id);
            return IsUsable(client) && client!.SecretHash.StartsWith(parts[1], StringComparison.Ordinal) ? client : null;
        }
    }
}
