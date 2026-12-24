using System.Security.Cryptography;
using System.Text.Json;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Imports medicine reference data that the hospital has obtained (docs/clinical/MEDICATION_SAFETY_DESIGN.md
// describes the file), keeps every edition with its licence and approval, and links the hospital's medicines to it.
// Nothing in the file is corrected or completed: a file with a mistake is refused as a whole.
namespace MedyxHMS.Services.Clinical
{
    public sealed class ReferenceFile
    {
        public string? Name { get; set; }
        public string? Publisher { get; set; }
        public string? Version { get; set; }
        public DateTime? ReleasedOn { get; set; }
        public string? Region { get; set; }
        public string? Licence { get; set; }
        public List<Item>? Items { get; set; }
        public List<Fact>? Facts { get; set; }
        public sealed class Item
        {
            public string? CodeSystem { get; set; }
            public string? Code { get; set; }
            public string? Name { get; set; }
            public List<string>? Ingredients { get; set; }
            public List<string>? Classes { get; set; }
            public string? DuplicateGroup { get; set; }
        }
        public sealed class Fact
        {
            public string? Type { get; set; }
            public string? SubjectA { get; set; }
            public string? SubjectB { get; set; }
            public string? Severity { get; set; }
            public string? Message { get; set; }
            public string? Source { get; set; }
        }
    }

    public class MedicineReferenceService
    {
        public const long MaxBytes = 30 * 1024 * 1024;
        private const int MaxRows = 200_000;
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public MedicineReferenceService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        private void RequireExpert(string what)
        {
            if (!User.IsDoctor && !User.IsInRole("Pharmacist")) throw new ClinicalException($"Only a doctor or a pharmacist can {what}.");
        }

        public async Task<MedicineReferenceSet> ImportAsync(Stream stream, bool licenceConfirmed)
        {
            if (!User.IsManager && !User.IsInRole("Pharmacist")) throw new ClinicalException("Only an administrator or a pharmacist can import reference data.");
            if (!licenceConfirmed) throw new ClinicalException("Confirm that the hospital's licence allows this use of the data.");
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            if (memory.Length == 0 || memory.Length > MaxBytes) throw new ClinicalException("The file is empty or larger than 30 MB.");
            var bytes = memory.ToArray();
            ReferenceFile file;
            try
            {
                file = JsonSerializer.Deserialize<ReferenceFile>(bytes, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, MaxDepth = 8 }) ?? throw new JsonException();
            }
            catch (JsonException ex) { throw new ClinicalException($"The file is not valid JSON of the described form (line {(ex.LineNumber ?? 0) + 1})."); }

            var set = new MedicineReferenceSet
            {
                Name = ClinicalStore.Required(file.Name, "Name of the reference", 150),
                Publisher = ClinicalStore.Required(file.Publisher, "Publisher", 200),
                Version = ClinicalStore.Required(file.Version, "Version", 60),
                Region = ClinicalStore.Required(file.Region, "Region", 100),
                Licence = ClinicalStore.Required(file.Licence, "Licence", 500),
                ReleasedOn = file.ReleasedOn,
                FileHash = Convert.ToHexString(SHA256.HashData(bytes)),
                ImportedBy = User.Name
            };
            if (await _db.MedicineReferenceSets.AnyAsync(s => s.Name == set.Name && s.Version == set.Version)) throw new ClinicalException($"Version {set.Version} of {set.Name} has already been imported.");
            var (items, facts) = Check(file);
            set.ItemCount = items.Count;
            set.FactCount = facts.Count;
            await _store.InTransactionAsync(async () =>
            {
                _db.MedicineReferenceSets.Add(set);
                await _db.SaveChangesAsync();
                foreach (var item in items) item.MedicineReferenceSetId = set.Id;
                foreach (var fact in facts) fact.MedicineReferenceSetId = set.Id;
                _db.MedicineReferenceItems.AddRange(items);
                _db.MedicineReferenceFacts.AddRange(facts);
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("IMPORT", "MedicineReferenceSet", set.Id, $"{set.Name} {set.Version}: {set.ItemCount} medicines, {set.FactCount} statements. Licence: {set.Licence}");
            return set;
        }

        private static (List<MedicineReferenceItem>, List<MedicineReferenceFact>) Check(ReferenceFile file)
        {
            var problems = new List<string>();
            var items = new List<MedicineReferenceItem>();
            var facts = new List<MedicineReferenceFact>();
            if (file.Items is not { Count: > 0 }) throw new ClinicalException("The file contains no medicines.");
            if (file.Items.Count + (file.Facts?.Count ?? 0) > MaxRows) throw new ClinicalException($"The file has more than {MaxRows:N0} entries.");
            string Text(string? value, string what, int row, int max, bool needed = true)
            {
                var text = value?.Trim() ?? "";
                if ((needed && text.Length == 0) || text.Length > max) problems.Add($"{what} of {row} is {(text.Length == 0 ? "missing" : "too long")}");
                return text.Length > max ? text[..max] : text;
            }
            string Joined(List<string>? values, string what, int row)
            {
                var parts = (values ?? new()).Select(v => (v ?? "").Trim().ToLowerInvariant()).Where(v => v.Length > 0).Distinct().ToList();
                if (parts.Any(p => p.Length > 200 || p.Contains('|'))) problems.Add($"{what} of medicine {row} has a name that is too long or contains \"|\"");
                return Text(string.Join('|', parts), what, row, 1000, false);
            }
            var known = new HashSet<string>();
            var codes = new HashSet<string>();
            for (var i = 0; i < file.Items.Count && problems.Count < 10; i++)
            {
                var x = file.Items[i];
                var item = new MedicineReferenceItem
                {
                    CodeSystem = Text(x.CodeSystem, "code system", i + 1, 30), Code = Text(x.Code, "code", i + 1, 60), Name = Text(x.Name, "name", i + 1, 300),
                    Ingredients = Joined(x.Ingredients, "ingredients", i + 1), Classes = Joined(x.Classes, "classes", i + 1), DuplicateGroup = Text(x.DuplicateGroup, "group", i + 1, 200, false).ToLowerInvariant()
                };
                if (item.Ingredients.Length == 0) problems.Add($"medicine {i + 1} has no active ingredient");
                if (!codes.Add($"{item.CodeSystem}|{item.Code}".ToLowerInvariant())) problems.Add($"code {item.Code} is there twice");
                foreach (var term in item.Terms) known.Add(term);
                items.Add(item);
            }
            for (var i = 0; i < (file.Facts?.Count ?? 0) && problems.Count < 10; i++)
            {
                var x = file.Facts![i];
                var type = MedicineReferenceFact.Types.FirstOrDefault(t => t.Equals(x.Type?.Trim(), StringComparison.OrdinalIgnoreCase));
                var severity = new[] { "Information", "Warning", "Critical" }.FirstOrDefault(s => s.Equals(x.Severity?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (type == null) problems.Add($"statement {i + 1} has an unknown type");
                if (severity == null) problems.Add($"statement {i + 1} has an unknown severity");
                var fact = new MedicineReferenceFact
                {
                    FactType = type ?? "", Severity = severity ?? "", SubjectA = Text(x.SubjectA, "subject A of statement", i + 1, 200).ToLowerInvariant(),
                    SubjectB = Text(x.SubjectB, "subject B of statement", i + 1, 200, type != MedicineReferenceFact.Warning).ToLowerInvariant(),
                    Message = Text(x.Message, "message of statement", i + 1, 1000), Source = Text(x.Source, "source of statement", i + 1, 500)
                };
                // A statement about something the file does not know could never raise an alert: that is a mistake in the file.
                if (fact.SubjectA.Length > 0 && !known.Contains(fact.SubjectA)) problems.Add($"statement {i + 1} speaks of \"{fact.SubjectA}\", which no medicine of the file contains");
                if (type == MedicineReferenceFact.Interaction && fact.SubjectB.Length > 0 && !known.Contains(fact.SubjectB)) problems.Add($"statement {i + 1} speaks of \"{fact.SubjectB}\", which no medicine of the file contains");
                if (type == MedicineReferenceFact.Contraindication && !fact.SubjectB.Contains(':')) problems.Add($"statement {i + 1} needs the condition as \"system:code\"");
                facts.Add(fact);
            }
            if (problems.Count > 0) throw new ClinicalException(ClinicalStore.Cut("Nothing was imported. " + string.Join("; ", problems) + ".", 1500));
            return (items, facts);
        }

        private async Task<MedicineReferenceSet> FindAsync(int id) => await _db.MedicineReferenceSets.FindAsync(id) ?? throw new ClinicalException("The reference was not found.");

        public async Task ApproveAsync(int id, string? authority, DateTime? reviewOn, string? note)
        {
            RequireExpert("approve reference data");
            var set = await FindAsync(id);
            if (set.Status != MedicineReferenceSet.Imported) throw new ClinicalException("This edition has already been approved.");
            if (set.ImportedBy == User.Name) throw new ClinicalException("A different person must approve the data you imported.");
            if (reviewOn == null || reviewOn <= DateTime.Today || reviewOn > DateTime.Today.AddYears(2)) throw new ClinicalException("Enter the date of the next review, within two years.");
            set.ApprovingAuthority = ClinicalStore.Required(authority, "The approving authority", 300);
            set.ApprovalNote = ClinicalStore.Required(note, "What was checked", 1000);
            set.ReviewOn = reviewOn.Value.Date;
            set.ApprovedBy = User.Name;
            set.ApprovedAt = DateTime.Now;
            set.Status = MedicineReferenceSet.Approved;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("APPROVE", "MedicineReferenceSet", id, $"{set.Name} {set.Version}. {set.ApprovingAuthority}. {set.ApprovalNote}");
        }

        /// <summary>Puts an approved (or a retired, so earlier) edition in use. The edition used until now is retired in the same step.</summary>
        public async Task ActivateAsync(int id)
        {
            RequireExpert("put reference data in use");
            var set = await FindAsync(id);
            if (set.ApprovedAt == null) throw new ClinicalException("This edition has not been approved.");
            if (set.Status == MedicineReferenceSet.Active) throw new ClinicalException("This edition is already in use.");
            await _store.InTransactionAsync(async () =>
            {
                foreach (var old in await _db.MedicineReferenceSets.Where(s => s.Name == set.Name && s.Status == MedicineReferenceSet.Active).ToListAsync()) Retire(old);
                await _db.SaveChangesAsync();
                set.Status = MedicineReferenceSet.Active;
                set.ActivatedBy = User.Name;
                set.ActivatedAt = DateTime.Now;
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("ACTIVATE", "MedicineReferenceSet", id, $"{set.Name} {set.Version}");
        }

        private void Retire(MedicineReferenceSet set)
        {
            set.Status = MedicineReferenceSet.Retired;
            set.RetiredBy = User.Name;
            set.RetiredAt = DateTime.Now;
        }

        public async Task RetireAsync(int id, string? reason)
        {
            RequireExpert("take reference data out of use");
            var set = await FindAsync(id);
            if (set.Status != MedicineReferenceSet.Active) throw new ClinicalException("This edition is not in use.");
            var why = ClinicalStore.Required(reason, "A reason", 500);
            Retire(set);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("RETIRE", "MedicineReferenceSet", id, $"{set.Name} {set.Version}. {why}");
        }

        // ── Links ────────────────────────────────────────────────
        public async Task LinkAsync(int medicineId, string? codeSystem, string? code)
        {
            if (!User.IsInRole("Pharmacist")) throw new ClinicalException("Only a pharmacist can confirm which reference entry a medicine is.");
            var medicine = await _db.Medicines.FindAsync(medicineId) ?? throw new ClinicalException("The medicine was not found.");
            var system = ClinicalStore.Required(codeSystem, "Code system", 30);
            var value = ClinicalStore.Required(code, "Code", 60);
            var item = await _db.MedicineReferenceItems.AsNoTracking().Where(i => i.CodeSystem == system && i.Code == value && i.MedicineReferenceSet.Status == MedicineReferenceSet.Active).FirstOrDefaultAsync()
                ?? throw new ClinicalException($"No reference in use contains the code {value} ({system}).");
            var link = await _db.MedicineLinks.FirstOrDefaultAsync(l => l.MedicineId == medicineId);
            if (link == null) _db.MedicineLinks.Add(link = new MedicineLink { MedicineId = medicineId });
            link.CodeSystem = item.CodeSystem;
            link.Code = item.Code;
            link.ConfirmedBy = User.Name;
            link.ConfirmedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("LINK", "Medicine", medicineId, $"{medicine.Name} = {item.Name} ({item.CodeSystem} {item.Code})");
        }

        public async Task UnlinkAsync(int medicineId)
        {
            if (!User.IsInRole("Pharmacist")) throw new ClinicalException("Only a pharmacist can remove a link.");
            var link = await _db.MedicineLinks.FirstOrDefaultAsync(l => l.MedicineId == medicineId) ?? throw new ClinicalException("This medicine has no link.");
            _db.MedicineLinks.Remove(link);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UNLINK", "Medicine", medicineId, $"{link.CodeSystem} {link.Code}");
        }

        public Task<List<MedicineReferenceItem>> SearchAsync(string term) =>
            _db.MedicineReferenceItems.AsNoTracking().Where(i => i.MedicineReferenceSet.Status == MedicineReferenceSet.Active && (i.Name.Contains(term) || i.Code == term || i.Ingredients.Contains(term)))
                .OrderBy(i => i.Name).Take(20).ToListAsync();
    }
}
