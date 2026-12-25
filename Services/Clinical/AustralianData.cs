using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Australian healthcare identifiers and background details: the rules of the numbers, the official codes, saving.
// Sources: HL7 AU Base 6.0.0 and AU Core 2.0.0 and the value sets they name (docs/integrations/AU_CORE_DATA.md).
namespace MedyxHMS.Services.Clinical
{
    /// <summary>The form of the numbers. A correct form does not prove that a number was issued or belongs to the person.</summary>
    public static class AustralianNumbers
    {
        public static string Digits(string? text) => Regex.Replace(text ?? "", @"[\s-]", "");

        public static bool Luhn(string digits)
        {
            var sum = 0;
            for (var i = 0; i < digits.Length; i++)
            {
                var d = digits[digits.Length - 1 - i] - '0';
                if (i % 2 == 1 && (d *= 2) > 9) d -= 9;
                sum += d;
            }
            return sum % 10 == 0;
        }

        private static bool Only(string text, int length) => text.Length == length && text.All(char.IsAsciiDigit);
        private static bool Health(string text, string prefix) => Only(text, 16) && text.StartsWith(prefix, StringComparison.Ordinal) && Luhn(text);
        public static bool IsIhi(string text) => Health(text, "800360");
        public static bool IsHpiI(string text) => Health(text, "800361");
        public static bool IsHpiO(string text) => Health(text, "800362");

        /// <summary>Ten digits (the ninth is the check digit, the tenth the issue), optionally followed by the number of the person on the card.</summary>
        public static bool IsMedicare(string text)
        {
            if (!(Only(text, 10) || Only(text, 11)) || text[0] is < '2' or > '6' || text[9] == '0' || (text.Length == 11 && text[10] == '0')) return false;
            int[] weights = { 1, 3, 7, 9, 1, 3, 7, 9 };
            return weights.Select((w, i) => w * (text[i] - '0')).Sum() % 10 == text[8] - '0';
        }

        /// <summary>State letter, war code of up to three letters, number, and a letter for a dependant. At most nine characters.</summary>
        public static bool IsDva(string text) => text.Length <= 9 && Regex.IsMatch(text, @"^[NVQSWT][A-Z]{0,3}[0-9]{1,6}[A-Z]?\z");

        public static bool IsAbn(string text)
        {
            if (!Only(text, 11) || text[0] == '0') return false;
            int[] weights = { 10, 1, 3, 5, 7, 9, 11, 13, 15, 17, 19 };
            return weights.Select((w, i) => w * (text[i] - '0' - (i == 0 ? 1 : 0))).Sum() % 89 == 0;
        }

        /// <summary>For pages that only need to show that a number is there.</summary>
        public static string Masked(string number) => number.Length <= 4 ? number : "•••• " + number[^4..];
    }

    /// <summary>A choice on the page with its official code. System is empty when only the text is sent.</summary>
    public sealed record NationalCode(string Key, string Text, string System = "", string Code = "", string Display = "");

    public static class AustralianCodes
    {
        private const string Snomed = "http://snomed.info/sct", Loinc = "http://loinc.org", Absent = "http://terminology.hl7.org/CodeSystem/data-absent-reason";
        private const string Status = "https://healthterminologies.gov.au/fhir/CodeSystem/australian-indigenous-status-1", Dva = "http://terminology.hl7.org.au/CodeSystem/v2-0203";
        public const string Other = "other";

        private static NationalCode Same(string key, string system, string text) => new(key, text, system, key, text);
        public static readonly IReadOnlyList<NationalCode> IndigenousStatus = new[]
        {
            Same("1", Status, "Aboriginal but not Torres Strait Islander origin"), Same("2", Status, "Torres Strait Islander but not Aboriginal origin"),
            Same("3", Status, "Both Aboriginal and Torres Strait Islander origin"), Same("4", Status, "Neither Aboriginal nor Torres Strait Islander origin"),
            Same("9", Status, "Not stated/inadequately described")
        };
        public static readonly IReadOnlyList<NationalCode> DvaCards = new[]
        {
            Same("DVG", Dva, "DVA Number (Gold Card)"), Same("DVW", Dva, "DVA Number (White Card)"), Same("DVO", Dva, "DVA Number (Orange Card)"),
            Same("DVL", Dva, "DVA Number (Lilac Card)"), Same("DVAU", Dva, "DVA Number")
        };
        private static readonly NationalCode Declined = new("declined", "Asked, but prefers not to say", Absent, "asked-declined", "Asked But Declined");
        public static readonly IReadOnlyList<NationalCode> SexAtBirth = new[]
        {
            new NationalCode("male", "Male", Snomed, "248153007", "Male"), new("female", "Female", Snomed, "248152002", "Female"), new("another", "Another term"), Declined
        };
        public static readonly IReadOnlyList<NationalCode> GenderIdentity = new[]
        {
            new NationalCode("male", "Man or male", Snomed, "446151000124109", "Identifies as male gender"), new("female", "Woman or female", Snomed, "446141000124107", "Identifies as female gender"),
            new("nonbinary", "Non-binary", Snomed, "33791000087105", "Identifies as nonbinary gender"), new(Other, "Uses a different term"), Declined
        };
        public static readonly IReadOnlyList<NationalCode> Pronouns = new[]
        {
            new NationalCode("he", "he/him", Loinc, "LA29518-0", "he/him/his/his/himself"), new("she", "she/her", Loinc, "LA29519-8", "she/her/her/hers/herself"),
            new("they", "they/them", Loinc, "LA29520-6", "they/them/their/theirs/themselves"), new(Other, "Uses different pronouns"), Declined
        };

        public static NationalCode? Find(IReadOnlyList<NationalCode> list, string? key) => list.FirstOrDefault(c => c.Key == key);
        /// <summary>What a page shows: the person's own words when there are any.</summary>
        public static string Show(IReadOnlyList<NationalCode> list, string key, string own = "") => key == Other && own.Length > 0 ? own : Find(list, key)?.Text ?? "Not recorded";
    }

    public class NationalDataService
    {
        private readonly ClinicalStore _store;
        private ApplicationDbContext Db => _store.Db;
        public NationalDataService(ClinicalStore store) => _store = store;

        /// <summary>The problems by field; empty when everything may be saved. Spaces and hyphens in numbers are removed first.</summary>
        public static Dictionary<string, string> Check(PatientNationalDetail d)
        {
            d.Ihi = AustralianNumbers.Digits(d.Ihi);
            d.MedicareNumber = AustralianNumbers.Digits(d.MedicareNumber);
            d.DvaNumber = AustralianNumbers.Digits(d.DvaNumber).ToUpperInvariant();
            var bad = new Dictionary<string, string>();
            if (d.Ihi != "" && !AustralianNumbers.IsIhi(d.Ihi)) bad[nameof(d.Ihi)] = "This is not a valid IHI. It has 16 digits, starts with 800360 and ends with a check digit.";
            if (d.MedicareNumber != "" && !AustralianNumbers.IsMedicare(d.MedicareNumber)) bad[nameof(d.MedicareNumber)] = "This is not a valid Medicare number. Enter the 10 digits of the card and, if known, the number in front of the name.";
            if (d.MedicareNumber == "") d.MedicareValidTo = null;
            else if (d.MedicareValidTo is { } until)
            {
                if (until.Year is < 1984 or > 2100) bad[nameof(d.MedicareValidTo)] = "Enter the month and year printed on the card.";
                else d.MedicareValidTo = new DateTime(until.Year, until.Month, 1);
            }
            if (d.DvaNumber == "") d.DvaCard = "";
            else
            {
                if (!AustralianNumbers.IsDva(d.DvaNumber)) bad[nameof(d.DvaNumber)] = "This is not a valid DVA number. It starts with the letter of the state (N, V, Q, S, W or T) and has at most 9 characters.";
                if (string.IsNullOrEmpty(d.DvaCard)) d.DvaCard = "DVAU";
            }
            d.GenderIdentityText = d.GenderIdentity == AustralianCodes.Other ? (d.GenderIdentityText ?? "").Trim() : "";
            d.PronounsText = d.Pronouns == AustralianCodes.Other ? (d.PronounsText ?? "").Trim() : "";
            foreach (var (name, list, value) in new[]
            {
                (nameof(d.DvaCard), AustralianCodes.DvaCards, d.DvaCard = d.DvaCard ?? ""), (nameof(d.IndigenousStatus), AustralianCodes.IndigenousStatus, d.IndigenousStatus = d.IndigenousStatus ?? ""),
                (nameof(d.SexAtBirth), AustralianCodes.SexAtBirth, d.SexAtBirth = d.SexAtBirth ?? ""), (nameof(d.GenderIdentity), AustralianCodes.GenderIdentity, d.GenderIdentity = d.GenderIdentity ?? ""),
                (nameof(d.Pronouns), AustralianCodes.Pronouns, d.Pronouns = d.Pronouns ?? "")
            })
                if (value != "" && AustralianCodes.Find(list, value) == null) bad[name] = "Choose one of the listed answers.";
            if (d.GenderIdentityText.Length > 100) bad[nameof(d.GenderIdentityText)] = "Use at most 100 characters.";
            if (d.PronounsText.Length > 100) bad[nameof(d.PronounsText)] = "Use at most 100 characters.";
            return bad;
        }

        public async Task<Dictionary<string, string>> SavePatientAsync(int patientId, PatientNationalDetail posted, bool unreadableMonth = false)
        {
            var bad = Check(posted);
            if (unreadableMonth) bad.TryAdd(nameof(posted.MedicareValidTo), "Enter the month and year printed on the card.");
            if (bad.Count > 0) return bad;
            const string taken = "Another patient already has this IHI. Check both records: one person may be registered twice.";
            if (posted.Ihi != "" && await Db.PatientNationalDetails.AnyAsync(d => d.Ihi == posted.Ihi && d.PatientId != patientId)) return new() { [nameof(posted.Ihi)] = taken };

            var row = await Db.PatientNationalDetails.FirstOrDefaultAsync(d => d.PatientId == patientId);
            if (row == null) Db.PatientNationalDetails.Add(row = new PatientNationalDetail { PatientId = patientId });
            // The audit log names the changed fields. The numbers and answers themselves do not belong there.
            var changed = new List<string>();
            foreach (var name in new[] { nameof(row.Ihi), nameof(row.MedicareNumber), nameof(row.MedicareValidTo), nameof(row.DvaNumber), nameof(row.DvaCard), nameof(row.IndigenousStatus),
                nameof(row.SexAtBirth), nameof(row.GenderIdentity), nameof(row.GenderIdentityText), nameof(row.Pronouns), nameof(row.PronounsText) })
            {
                var property = typeof(PatientNationalDetail).GetProperty(name)!;
                var value = property.GetValue(posted);
                if (Equals(value, property.GetValue(row))) continue;
                property.SetValue(row, value);
                changed.Add(name);
            }
            if (changed.Count == 0) { Db.ChangeTracker.Clear(); return bad; }
            (row.UpdatedBy, row.UpdatedAt) = (_store.User.Name, DateTime.Now);
            if (!await SavedAsync()) return new() { [nameof(posted.Ihi)] = "The details were not saved, because somebody changed them at the same moment. Open the page again." };
            await _store.AuditAsync("UPDATE", "PatientNationalDetail", patientId, "Changed: " + string.Join(", ", changed));
            return bad;
        }

        public async Task SaveDoctorAsync(int doctorId, string? hpiI)
        {
            var number = AustralianNumbers.Digits(hpiI);
            if (number != "" && !AustralianNumbers.IsHpiI(number)) throw new ClinicalException("This is not a valid HPI-I. It has 16 digits, starts with 800361 and ends with a check digit.");
            if (!await Db.Doctors.AnyAsync(d => d.Id == doctorId)) throw new ClinicalException("The doctor was not found.");
            if (number != "" && await Db.DoctorNationalNumbers.AnyAsync(d => d.HpiI == number && d.DoctorId != doctorId)) throw new ClinicalException("Another doctor already has this HPI-I.");
            var row = await Db.DoctorNationalNumbers.FirstOrDefaultAsync(d => d.DoctorId == doctorId);
            if (row == null) Db.DoctorNationalNumbers.Add(row = new DoctorNationalNumber { DoctorId = doctorId });
            (row.HpiI, row.UpdatedBy, row.UpdatedAt) = (number, _store.User.Name, DateTime.Now);
            if (!await SavedAsync()) throw new ClinicalException("The number was not saved, because somebody changed it at the same moment. Try again.");
            await _store.AuditAsync("UPDATE", "DoctorNationalNumber", doctorId, number == "" ? "HPI-I removed" : "HPI-I saved");
        }

        public async Task SaveHospitalAsync(int hospitalId, string? hpiO, string? abn)
        {
            string organisation = AustralianNumbers.Digits(hpiO), business = AustralianNumbers.Digits(abn);
            if (organisation != "" && !AustralianNumbers.IsHpiO(organisation)) throw new ClinicalException("This is not a valid HPI-O. It has 16 digits, starts with 800362 and ends with a check digit.");
            if (business != "" && !AustralianNumbers.IsAbn(business)) throw new ClinicalException("This is not a valid ABN. It has 11 digits, two of them check digits.");
            var row = await Db.HospitalNationalNumbers.FirstOrDefaultAsync(h => h.HospitalId == hospitalId);
            if (row == null) Db.HospitalNationalNumbers.Add(row = new HospitalNationalNumber { HospitalId = hospitalId });
            (row.HpiO, row.Abn, row.UpdatedBy, row.UpdatedAt) = (organisation, business, _store.User.Name, DateTime.Now);
            if (!await SavedAsync()) throw new ClinicalException("The numbers were not saved, because somebody changed them at the same moment. Try again.");
            await _store.AuditAsync("UPDATE", "HospitalNationalNumber", hospitalId, "HPI-O and ABN saved");
        }

        /// <summary>False when a unique index of the database refused a second row or the same number, saved by somebody else in between.</summary>
        private async Task<bool> SavedAsync()
        {
            try { await Db.SaveChangesAsync(); return true; }
            catch (DbUpdateException) { Db.ChangeTracker.Clear(); return false; }
        }
    }
}
