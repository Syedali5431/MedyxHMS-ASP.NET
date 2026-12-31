using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

// Purpose: One person, one record. Finds records that may belong to the same person, puts two records together and takes a
// wrong merge back. The program only points out similar records; a person decides.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>What is compared of a patient.</summary>
    public sealed record PatientKey(int Id, string Number, string FirstName, string LastName, DateTime Born, string Gender, string Phone, string Email, string Ihi = "", string Medicare = "");

    public sealed record PossibleMatch(PatientKey Patient, string Why, int Strength);

    public sealed record PossiblePair(PatientKey First, PatientKey Second, string Why, int Strength);

    /// <summary>The comparison itself, without a database.</summary>
    public static class PatientMatch
    {
        public const int Strong = 3, Likely = 2, Possible = 1;

        public static string Letters(string? text) => new((text ?? "").Normalize(NormalizationForm.FormD)
            .Where(c => char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(char.ToLowerInvariant).ToArray());

        /// <summary>Which letters occur, one bit each (all letters outside a to z share one): a quick look before the exact comparison.</summary>
        public static uint LetterSet(string text) => Letters(text).Aggregate(0u, (set, c) => set | 1u << (c is >= 'a' and <= 'z' ? c - 'a' : 26));

        /// <summary>The last nine digits, so that +61 412 345 678 and 0412 345 678 are the same. Too short or 000000000 is no number.</summary>
        public static string Phone(string? text)
        {
            var digits = new string((text ?? "").Where(char.IsAsciiDigit).ToArray());
            if (digits.Length > 9) digits = digits[^9..];
            return digits.Length < 6 || digits.Distinct().Count() == 1 ? "" : digits;
        }

        public static string Email(string? text) => (text ?? "").Trim().ToLowerInvariant();

        public static bool SameName(string firstA, string lastA, string firstB, string lastB)
        {
            string a = Letters(firstA), b = Letters(lastA), c = Letters(firstB), d = Letters(lastB);
            return a + b != "" && (a + b == c + d || a + b == d + c);
        }

        /// <summary>A typing error, or a short form of the first name with the same last name.</summary>
        public static bool SimilarName(string firstA, string lastA, string firstB, string lastB)
        {
            string a = Letters(firstA), b = Letters(lastA), c = Letters(firstB), d = Letters(lastB);
            if (a == "" || c == "") return false;
            if (b == d && (a.StartsWith(c) || c.StartsWith(a))) return true;
            var longest = Math.Max(a.Length + b.Length, c.Length + d.Length);
            var allowed = longest >= 10 ? 2 : longest >= 5 ? 1 : 0;
            return allowed > 0 && Distance(a + b, c + d, allowed) <= allowed;
        }

        private static int Distance(string a, string b, int limit)
        {
            if (Math.Abs(a.Length - b.Length) > limit) return limit + 1;
            var row = Enumerable.Range(0, b.Length + 1).ToArray();
            for (var i = 1; i <= a.Length; i++)
            {
                var before = row[0];
                row[0] = i;
                var best = i;
                for (var j = 1; j <= b.Length; j++)
                {
                    var old = row[j];
                    row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), before + (a[i - 1] == b[j - 1] ? 0 : 1));
                    before = old;
                    best = Math.Min(best, row[j]);
                }
                if (best > limit) return limit + 1;
            }
            return row[b.Length];
        }

        /// <summary>The person with this name among people who share a phone or an e-mail address; null when none of them is meant.</summary>
        public static Patient? Named(IReadOnlyCollection<Patient> reachable, string first, string last) =>
            reachable.FirstOrDefault(p => SameName(first, last, p.FirstName, p.LastName)) ?? reachable.FirstOrDefault(p => SimilarName(first, last, p.FirstName, p.LastName));

        /// <summary>One wrong digit, or day and month exchanged.</summary>
        public static bool NearDate(DateTime a, DateTime b)
        {
            if (a.Date == b.Date) return false;
            if (a.Year == b.Year && a.Day == b.Month && a.Month == b.Day) return true;
            return a.ToString("yyyyMMdd").Zip(b.ToString("yyyyMMdd")).Count(d => d.First != d.Second) == 1;
        }

        /// <summary>Why the two may be the same person, or null.</summary>
        public static (string Why, int Strength)? Compare(PatientKey a, PatientKey b)
        {
            if (a.Ihi != "" && a.Ihi == b.Ihi) return ("Same healthcare identifier", Strong);
            var born = a.Born.Date == b.Born.Date;
            var phone = Phone(a.Phone) is { Length: > 0 } p && p == Phone(b.Phone);
            var email = Email(a.Email) is { Length: > 0 } e && e == Email(b.Email);
            var contact = phone && email ? "phone and e-mail" : phone ? "phone" : email ? "e-mail" : "";
            if (SameName(a.FirstName, a.LastName, b.FirstName, b.LastName))
            {
                if (born) return ("Same name and birth date" + (contact == "" ? "" : ", same " + contact), Strong);
                if (contact != "") return ($"Same name and {contact}, other birth date", Likely);
                if (a.Medicare != "" && a.Medicare == b.Medicare) return ("Same name and Medicare number", Strong);
                return NearDate(a.Born, b.Born) ? ("Same name, one digit of the birth date differs or day and month are exchanged", Possible) : null;
            }
            if (SimilarName(a.FirstName, a.LastName, b.FirstName, b.LastName))
            {
                if (born) return ("Similar name, same birth date" + (contact == "" ? "" : ", same " + contact), contact == "" ? Likely : Strong);
                return contact == "" ? null : ($"Similar name, same {contact}", Possible);
            }
            // Twins, or a person whose name has changed.
            return born && contact != "" ? ($"Same birth date and {contact}, other name", Possible) : null;
        }
    }

    public sealed class MergePreview
    {
        public Patient Kept { get; init; } = null!;
        public Patient Removed { get; init; } = null!;
        public PatientNationalDetail? KeptNational { get; init; }
        public PatientNationalDetail? RemovedNational { get; init; }
        public string KeptLogin { get; init; } = "";
        public string RemovedLogin { get; init; } = "";
        public string Why { get; init; } = "";
        /// <summary>Kind of record, number at the kept and at the closed record.</summary>
        public List<(string Title, int Kept, int Removed)> Counts { get; } = new();
        /// <summary>The two cannot be put together as long as this is so.</summary>
        public List<string> Blocks { get; } = new();
        public List<string> Warnings { get; } = new();
    }

    public class PatientIdentityService
    {
        public sealed record FieldChange(string Field, string? Before, string? After);
        private sealed record Link(IEntityType Entity, IProperty Column);

        private const string EarlierMerges = "PatientMerge.KeptPatientId";

        private readonly ClinicalStore _store;
        private readonly DecisionSupportService _support;
        private readonly ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public PatientIdentityService(ClinicalStore store, DecisionSupportService support)
        {
            _store = store;
            _support = support;
            _db = store.Db;
        }

        private void RequireManager()
        {
            if (!User.IsManager) throw new ClinicalException("Only an administrator can do this.");
        }

        // ── Finding ──────────────────────────────────────────────
        private static IQueryable<PatientKey> Keys(ApplicationDbContext db, IQueryable<Patient> patients) =>
            from p in patients
            join n in db.PatientNationalDetails on p.Id equals n.PatientId into details
            from n in details.DefaultIfEmpty()
            select new PatientKey(p.Id, p.PatientId, p.FirstName, p.LastName, p.DateOfBirth, p.Gender, p.Phone, p.Email, n == null ? "" : n.Ihi, n == null ? "" : n.MedicareNumber);

        /// <summary>Records that may already belong to the person who is being registered, the most likely first.</summary>
        public async Task<List<PossibleMatch>> FindAsync(string? first, string? last, DateTime born, string? phone, string? email)
        {
            string f = first?.Trim() ?? "", l = last?.Trim() ?? "", e = PatientMatch.Email(email), tail = PatientMatch.Phone(phone);
            var day = born.Date;
            var next = day < DateTime.MaxValue.Date ? day.AddDays(1) : day;
            var found = await Keys(_db, _db.Patients.AsNoTracking().Where(p => p.IsActive && (
                    (p.DateOfBirth >= day && p.DateOfBirth < next) || (p.FirstName == f && p.LastName == l) || (p.FirstName == l && p.LastName == f)
                    || (e != "" && p.Email == e)
                    || (tail != "" && p.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").EndsWith(tail)))))
                .ToListAsync();
            var asked = new PatientKey(0, "", f, l, day, "", phone ?? "", e);
            return found.Select(k => (Key: k, Match: PatientMatch.Compare(asked, k))).Where(x => x.Match != null)
                .Select(x => new PossibleMatch(x.Key, x.Match!.Value.Why, x.Match.Value.Strength)).OrderByDescending(m => m.Strength).ThenBy(m => m.Patient.Id).Take(10).ToList();
        }

        /// <summary>The list shows this many pairs. When there are more, the next ones follow as soon as these are decided.</summary>
        public const int MostPairs = 500;
        private const int MostComparisons = 1_000_000;

        /// <summary>Pairs of active records that may belong to one person and were not marked as different people, the clearest first.</summary>
        public async Task<List<PossiblePair>> PairsAsync()
        {
            var all = await Keys(_db, _db.Patients.AsNoTracking().Where(p => p.IsActive)).ToListAsync();
            var different = (await _db.NotSamePatients.AsNoTracking().Select(n => new { n.FirstPatientId, n.SecondPatientId }).ToListAsync()).Select(n => (n.FirstPatientId, n.SecondPatientId)).ToHashSet();
            var pairs = new Dictionary<(int, int), PossiblePair>();
            var letters = all.ToDictionary(k => k.Id, k => PatientMatch.LetterSet(k.FirstName + k.LastName));
            var left = MostComparisons; // data full of equal birth dates or names must not keep the server busy for minutes
            void Look(Func<PatientKey, string> by, bool namesDecide = false)
            {
                foreach (var group in all.GroupBy(by).Where(g => g.Key != "" && g.Skip(1).Any()))
                {
                    var rows = group.OrderBy(k => k.Id).ToList();
                    var sets = rows.Select(k => letters[k.Id]).ToArray();
                    for (var i = 0; i < rows.Count; i++)
                        for (var j = i + 1; j < rows.Count; j++)
                        {
                            // Many people may have the same (estimated) birth date: two typing errors change at most four letters of the set.
                            if (namesDecide && System.Numerics.BitOperations.PopCount(sets[i] ^ sets[j]) > 4) continue;
                            var key = (rows[i].Id, rows[j].Id);
                            if (pairs.Count >= MostPairs || left-- <= 0) return;
                            if (pairs.ContainsKey(key) || different.Contains(key) || PatientMatch.Compare(rows[i], rows[j]) is not { } match) continue;
                            pairs[key] = new PossiblePair(rows[i], rows[j], match.Why, match.Strength);
                        }
                }
            }
            string FullName(PatientKey k) => string.Concat(new[] { PatientMatch.Letters(k.FirstName), PatientMatch.Letters(k.LastName) }.Order(StringComparer.Ordinal));
            Look(k => k.Ihi);
            Look(k => FullName(k) + k.Born.ToString("yyyyMMdd"));
            Look(k => PatientMatch.Phone(k.Phone));
            Look(k => PatientMatch.Email(k.Email));
            Look(k => PatientMatch.Letters(k.LastName) + k.Born.ToString("yyyyMMdd")); // short forms of a first name
            Look(k => k.Born.ToString("yyyyMMdd"), namesDecide: true);
            Look(FullName);
            return pairs.Values.OrderByDescending(p => p.Strength).ThenByDescending(p => p.Second.Id).ToList();
        }

        public async Task NotSameAsync(int a, int b, string? reason)
        {
            RequireManager();
            if (a == b) throw new ClinicalException("Choose two different records.");
            var (first, second) = a < b ? (a, b) : (b, a);
            if (await _db.Patients.CountAsync(p => p.Id == first || p.Id == second) != 2) throw new ClinicalException("The patient was not found.");
            var text = ClinicalStore.Required(reason, "A reason", 500);
            if (await _db.NotSamePatients.AnyAsync(n => n.FirstPatientId == first && n.SecondPatientId == second)) return;
            _db.NotSamePatients.Add(new NotSamePatient { FirstPatientId = first, SecondPatientId = second, Reason = text, DecidedBy = User.Name });
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { _db.ChangeTracker.Clear(); return; } // Two people pressed at the same moment: once is enough.
            await _store.AuditAsync("NOT_SAME_PERSON", "Patient", first, $"Record {first} and record {second} belong to different people: {text}");
        }

        /// <summary>The record that is used now for a closed one, or null when the record was not merged.</summary>
        public static Task<int?> KeptIdAsync(ApplicationDbContext db, int patientId) =>
            db.PatientMerges.AsNoTracking().Where(m => m.RemovedPatientId == patientId && m.UndoneAt == null).Select(m => (int?)m.KeptPatientId).FirstOrDefaultAsync();

        // ── What belongs to a patient ────────────────────────────
        /// <summary>Not moved: the merge itself, decisions about pairs, the details with one row per patient, and access given to an app for one record.</summary>
        public static readonly Type[] TreatedApart = { typeof(PatientMerge), typeof(NotSamePatient), typeof(PatientNationalDetail), typeof(FhirAppSession) };

        private List<Link> Links() => LinksOf(_db.Model).Select(l => new Link(l.Entity, l.Column)).ToList();

        /// <summary>Every column of the data model that names a patient. New modules are included without a change here.</summary>
        public static IEnumerable<(IEntityType Entity, IProperty Column)> LinksOf(IModel model) =>
            from entity in model.GetEntityTypes()
            where entity.ClrType != typeof(Patient) && !TreatedApart.Contains(entity.ClrType) && entity.GetViewName() == null && entity.FindPrimaryKey() != null
            from column in entity.GetProperties()
            where column.PropertyInfo != null && (column.ClrType == typeof(int) || column.ClrType == typeof(int?))
                && (column.Name.EndsWith("PatientId", StringComparison.Ordinal) || column.GetContainingForeignKeys().Any(k => k.PrincipalEntityType.ClrType == typeof(Patient)))
            select (entity, column);

        private static string Title(Link link)
        {
            var words = Regex.Replace(link.Entity.ClrType.Name, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
            words = words.Replace("opdvisit", "outpatient visit").Replace("ipdadmission", "hospital stay").Replace("otschedule", "operation").Replace("tpa claim", "insurance claim");
            var title = char.ToUpperInvariant(words[0]) + words[1..];
            return link.Column.Name == "PatientId" ? title : $"{title} ({Regex.Replace(link.Column.Name[..^9], "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant().Trim()})";
        }

        private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private Task<T> CallAsync<T>(string method, Link link, params object[] args) =>
            (Task<T>)GetType().GetMethod(method, Hidden)!.MakeGenericMethod(link.Entity.ClrType).Invoke(this, args.Prepend(link).ToArray())!;

        private static Expression<Func<T, bool>> Of<T>(Link link, int patientId)
        {
            var row = Expression.Parameter(typeof(T), "row");
            return Expression.Lambda<Func<T, bool>>(Expression.Equal(Expression.Property(row, link.Column.PropertyInfo!), Expression.Constant(patientId, link.Column.ClrType)), row);
        }

        private Task<int> CountAsync<T>(Link link, int patientId) where T : class => _db.Set<T>().IgnoreQueryFilters().CountAsync(Of<T>(link, patientId));

        /// <summary>Gives the records of one patient to another one and returns their ids.</summary>
        private async Task<List<long>> MoveAsync<T>(Link link, int from, int to, List<long>? only) where T : class
        {
            var key = link.Entity.FindPrimaryKey()!.Properties[0].PropertyInfo!;
            var moved = new List<long>();
            foreach (var row in await _db.Set<T>().IgnoreQueryFilters().Where(Of<T>(link, from)).ToListAsync())
            {
                var id = Convert.ToInt64(key.GetValue(row));
                if (only != null && !only.Contains(id)) continue;
                link.Column.PropertyInfo!.SetValue(row, to);
                moved.Add(id);
            }
            return moved;
        }

        // ── Preview ──────────────────────────────────────────────
        public async Task<MergePreview> PreviewAsync(int keptId, int removedId)
        {
            RequireManager();
            if (keptId == removedId) throw new ClinicalException("Choose two different records.");
            var both = await _db.Patients.AsNoTracking().Include(p => p.User).Where(p => p.Id == keptId || p.Id == removedId).ToListAsync();
            if (both.Count != 2) throw new ClinicalException("The patient was not found.");
            Patient kept = both.Single(p => p.Id == keptId), removed = both.Single(p => p.Id == removedId);
            var national = await _db.PatientNationalDetails.AsNoTracking().Where(n => n.PatientId == keptId || n.PatientId == removedId).ToListAsync();
            PatientNationalDetail? a = national.FirstOrDefault(n => n.PatientId == keptId), b = national.FirstOrDefault(n => n.PatientId == removedId);
            PatientKey Key(Patient p, PatientNationalDetail? n) => new(p.Id, p.PatientId, p.FirstName, p.LastName, p.DateOfBirth, p.Gender, p.Phone, p.Email, n?.Ihi ?? "", n?.MedicareNumber ?? "");
            var match = PatientMatch.Compare(Key(kept, a), Key(removed, b));
            var view = new MergePreview
            {
                Kept = kept, Removed = removed, KeptNational = a, RemovedNational = b, KeptLogin = kept.User?.UserName ?? "", RemovedLogin = removed.User?.UserName ?? "", Why = match?.Why ?? ""
            };
            foreach (var link in Links())
            {
                int mine = await CallAsync<int>(nameof(CountAsync), link, keptId), other = await CallAsync<int>(nameof(CountAsync), link, removedId);
                if (mine + other > 0) view.Counts.Add((Title(link), mine, other));
            }
            view.Counts.Sort((x, y) => string.Compare(x.Title, y.Title, StringComparison.Ordinal));

            // ── What forbids it ──
            foreach (var p in both.Where(p => !p.IsActive)) view.Blocks.Add($"Record {p.PatientId} is not active.");
            if (a is { Ihi: not "" } && b is { Ihi: not "" } && a.Ihi != b.Ihi) view.Blocks.Add("The two records have different healthcare identifiers (IHI). One of them is wrong, or these are two people.");
            var groups = await _db.BloodGroupTests.AsNoTracking().Where(t => (t.PatientId == keptId || t.PatientId == removedId) && t.Status == BloodGroupTest.Confirmed).Select(t => new { t.PatientId, t.BloodGroup, t.ConfirmedAt }).ToListAsync();
            var tested = groups.GroupBy(g => g.PatientId).Select(g => g.OrderByDescending(t => t.ConfirmedAt).First().BloodGroup).Distinct().ToList();
            if (tested.Count > 1) view.Blocks.Add("The laboratory has confirmed different blood groups for the two records. These may be two people. A pathologist must clear this first.");
            if (await _db.IPDAdmissions.IgnoreQueryFilters().Where(i => (i.PatientId == keptId || i.PatientId == removedId) && i.Status == "Admitted").Select(i => i.PatientId).Distinct().CountAsync() > 1)
                view.Blocks.Add("Both records have an open hospital stay. Close the wrong one first.");
            if (await _db.EmergencyVisits.IgnoreQueryFilters().CountAsync(v => (v.PatientId == keptId || v.PatientId == removedId) && v.DispositionAt == null) > 1)
                view.Blocks.Add("Both records have an open emergency visit. Close the wrong one first.");
            if (await _db.BloodTransfusions.IgnoreQueryFilters().AnyAsync(t => t.PatientId == removedId && (t.Status == BloodTransfusion.Issued || t.Status == BloodTransfusion.Running)))
                view.Blocks.Add($"A bag of blood is issued for {removed.PatientId}. Finish the transfusion or take the bag back first: the number on the bag must stay right.");

            // ── What a person must look at ──
            if (match == null) view.Warnings.Add("The two records are not similar. Make sure that you have chosen the right ones.");
            if (kept.DateOfBirth.Date != removed.DateOfBirth.Date) view.Warnings.Add("The birth dates differ. The one of the kept record stays.");
            if (!string.Equals(kept.Gender, removed.Gender, StringComparison.OrdinalIgnoreCase)) view.Warnings.Add("The gender differs. The one of the kept record stays.");
            if (a is { MedicareNumber: not "" } && b is { MedicareNumber: not "" } && a.MedicareNumber != b.MedicareNumber) view.Warnings.Add("The Medicare numbers differ. The one of the kept record stays.");
            if (kept.BloodGroup != "" && removed.BloodGroup != "" && kept.BloodGroup != removed.BloodGroup) view.Warnings.Add("The blood groups given at registration differ.");
            if (await _db.DeathRecords.IgnoreQueryFilters().AnyAsync(d => d.PatientId == keptId || d.PatientId == removedId)) view.Warnings.Add("There is a death record. Make sure that it belongs to this person.");
            var active = await _db.MedicationOrders.IgnoreQueryFilters().Where(o => (o.PatientId == keptId || o.PatientId == removedId) && o.Status == MedicationOrder.Active).Select(o => o.PatientId).Distinct().CountAsync();
            if (active > 1) view.Warnings.Add("Both records have active medicine orders. After the merge a doctor must check them for double medicines.");
            if (await _db.IPDAdmissions.IgnoreQueryFilters().AnyAsync(i => i.PatientId == removedId && i.Status == "Admitted") || await _db.EmergencyVisits.IgnoreQueryFilters().AnyAsync(v => v.PatientId == removedId && v.DispositionAt == null))
                view.Warnings.Add($"The patient is in the hospital with the number {removed.PatientId}. Print a new wristband with {kept.PatientId} right after the merge.");
            if (await _db.PatientRestrictions.AnyAsync(r => (r.PatientId == keptId || r.PatientId == removedId) && r.IsActive)) view.Warnings.Add("One of the charts is confidential. The whole record will be confidential.");
            if (view.KeptLogin != "" && view.RemovedLogin != "") view.Warnings.Add($"Both records have a portal account. {view.KeptLogin} stays, {view.RemovedLogin} is switched off. Tell the patient.");
            else if (view.RemovedLogin != "") view.Warnings.Add($"The portal account {view.RemovedLogin} will show the kept record.");
            return view;
        }

        // ── Merge ────────────────────────────────────────────────
        public async Task<PatientMerge> MergeAsync(int keptId, int removedId, string? reason, bool compared)
        {
            RequireManager();
            if (!compared) throw new ClinicalException("Confirm that you have compared both records and that they belong to the same person.");
            var why = ClinicalStore.Required(reason, "A reason", 500);
            PatientMerge? merge = null;
            await SafelyAsync(async () =>
            {
                await LockAsync(keptId, removedId);
                var view = await PreviewAsync(keptId, removedId);
                if (view.Blocks.Count > 0) throw new ClinicalException(view.Blocks[0]);
                var kept = await _db.Patients.FirstAsync(p => p.Id == keptId);
                var removed = await _db.Patients.FirstAsync(p => p.Id == removedId);
                merge = new PatientMerge { KeptPatientId = keptId, RemovedPatientId = removedId, RemovedNumber = removed.PatientId, Reason = why, MergedBy = User.Name };

                // One active entry per substance is allowed; the second one is kept under a name of its own.
                var mine = await _db.PatientAllergyReviews.Where(r => r.PatientId == keptId && r.IsActive).Select(r => r.SubstanceKey).ToListAsync();
                foreach (var review in await _db.PatientAllergyReviews.Where(r => r.PatientId == removedId && r.IsActive).ToListAsync())
                    if (mine.Contains(review.SubstanceKey, StringComparer.OrdinalIgnoreCase)) review.SubstanceKey = ClinicalStore.Cut(review.SubstanceKey, 195) + " #" + review.PatientAllergyId;

                var moved = await MoveAllAsync(removedId, keptId, null);
                merge.MovedCount = moved.Values.Sum(v => v.Count);
                // Earlier merges into the closed record now lead to the kept one, so an old number is found in one step.
                var earlier = await _db.PatientMerges.Where(m => m.KeptPatientId == removedId && m.UndoneAt == null).ToListAsync();
                foreach (var m in earlier) m.KeptPatientId = keptId;
                if (earlier.Count > 0) moved[EarlierMerges] = earlier.Select(m => (long)m.Id).ToList();
                merge.MovedJson = JsonSerializer.Serialize(moved);

                // Nobody reads the kept record through an access that was given for the other one.
                foreach (var session in await _db.FhirAppSessions.Where(s => s.PatientId == removedId && s.EndedAt == null).ToListAsync())
                {
                    session.EndedAt = DateTime.Now;
                    session.EndReason = "Patient records were merged";
                }

                var changes = new List<FieldChange>();
                await MergeNationalAsync(keptId, removedId, changes);
                MergeFields(kept, removed, changes);
                if (!string.IsNullOrEmpty(removed.UserId))
                {
                    if (string.IsNullOrEmpty(kept.UserId))
                    {
                        changes.Add(new FieldChange("UserId", null, removed.UserId));
                        kept.UserId = removed.UserId;
                        removed.UserId = null;
                    }
                    else if (await _db.Users.FirstOrDefaultAsync(u => u.Id == removed.UserId) is { IsActive: true } account)
                    {
                        account.IsActive = false;
                        account.SecurityStamp = Guid.NewGuid().ToString("N"); // ends running sessions
                        merge.ClosedUserId = account.Id;
                    }
                }
                merge.ChangedJson = JsonSerializer.Serialize(changes);
                removed.IsActive = false;
                _db.PatientMerges.Add(merge);
                await _db.SaveChangesAsync();
                await _store.AuditAsync("MERGE", "Patient", keptId, $"{removed.PatientId} (record {removedId}) was merged into {kept.PatientId}: {merge.MovedCount} records moved. Reason: {why}");
                // Allergies of the one record may concern medicines of the other one.
                await _support.RecheckActiveMedicinesAsync(keptId);
                if (await _db.IPDAdmissions.IgnoreQueryFilters().AnyAsync(i => i.PatientId == keptId && i.Status == "Admitted") || await _db.EmergencyVisits.IgnoreQueryFilters().AnyAsync(v => v.PatientId == keptId && v.DispositionAt == null))
                    await _store.NotifyCareTeamAsync(keptId, "Patient records merged", $"{removed.PatientId} is now part of {kept.PatientId}. Check allergies, medicines and the wristband.", "Warning", "Patient", keptId);
            });
            return merge!;
        }

        /// <summary>Everything or nothing, and a message instead of an error when somebody changed the same records at that moment.</summary>
        private async Task SafelyAsync(Func<Task> work)
        {
            try { await _store.InTransactionAsync(work); }
            catch (Exception ex) when (ex is DbUpdateException or Microsoft.Data.SqlClient.SqlException)
            {
                _db.ChangeTracker.Clear();
                throw new ClinicalException("Nothing was changed, because somebody worked on these records at the same moment. Look at them again and repeat it.");
            }
            catch { _db.ChangeTracker.Clear(); throw; }
        }

        private async Task LockAsync(int a, int b)
        {
            // Both rows are locked in one statement, so that two merges of the same people cannot run side by side.
            if (_db.Database.IsRelational())
                await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Patients SET IsActive = IsActive WHERE Id IN ({a}, {b})");
        }

        private async Task<Dictionary<string, List<long>>> MoveAllAsync(int from, int to, Dictionary<string, List<long>>? only)
        {
            var moved = new Dictionary<string, List<long>>();
            foreach (var link in Links())
            {
                var name = link.Entity.ClrType.Name + "." + link.Column.Name;
                if (only != null && !only.ContainsKey(name)) continue;
                var ids = await CallAsync<List<long>>(nameof(MoveAsync), link, from, to, only?[name]!);
                if (ids.Count > 0) moved[name] = ids;
            }
            await _db.SaveChangesAsync();
            return moved;
        }

        public static Dictionary<string, List<long>> Read(PatientMerge merge) => JsonSerializer.Deserialize<Dictionary<string, List<long>>>(merge.MovedJson) ?? new();
        public static List<FieldChange> Changes(PatientMerge merge) => JsonSerializer.Deserialize<List<FieldChange>>(merge.ChangedJson) ?? new();

        // Fields that belong together are taken together: a street of one address with the town of another is no address.
        private static readonly string[][] Together =
        {
            new[] { "Address", "City", "State", "Country", "PostalCode" }, new[] { "EmergencyContactName", "EmergencyContactPhone", "EmergencyContactRelation" }, new[] { "GuardianName", "GuardianPhone" },
            new[] { "Phone" }, new[] { "Email" }, new[] { "Gender" }, new[] { "BloodGroup" }, new[] { "MaritalStatus" }, new[] { "Occupation" }, new[] { "ProfileImagePath" }
        };

        private static string? Get(object row, string field) => (string?)row.GetType().GetProperty(field)!.GetValue(row);

        private static void Set(object row, string prefix, string field, string? value, List<FieldChange> changes)
        {
            var property = row.GetType().GetProperty(field)!;
            changes.Add(new FieldChange(prefix + field, (string?)property.GetValue(row), value));
            property.SetValue(row, value);
        }

        private static void MergeFields(Patient kept, Patient removed, List<FieldChange> changes)
        {
            foreach (var group in Together.Where(g => g.All(f => string.IsNullOrWhiteSpace(Get(kept, f)))))
                foreach (var field in group.Where(f => !string.IsNullOrWhiteSpace(Get(removed, f)))) Set(kept, "", field, Get(removed, field), changes);
            void Join(string field, string between)
            {
                string mine = Get(kept, field)?.Trim() ?? "", other = Get(removed, field)?.Trim() ?? "";
                if (other == "" || mine.Contains(other, StringComparison.OrdinalIgnoreCase)) return;
                Set(kept, "", field, mine == "" ? other : mine + between + other, changes);
            }
            Join("MedicalHistory", "\n");
            // "None" of one record must not stand beside an allergy of the other one.
            if (DecisionSupportService.LegacyAllergies(removed.Allergies).Any())
            {
                if (!DecisionSupportService.LegacyAllergies(kept.Allergies).Any()) Set(kept, "", "Allergies", removed.Allergies.Trim(), changes);
                else Join("Allergies", ", ");
            }
            if (removed.LastVisitDate > (kept.LastVisitDate ?? DateTime.MinValue)) kept.LastVisitDate = removed.LastVisitDate;
            kept.HasInsurance |= removed.HasInsurance;
        }

        private async Task MergeNationalAsync(int keptId, int removedId, List<FieldChange> changes)
        {
            var other = await _db.PatientNationalDetails.FirstOrDefaultAsync(n => n.PatientId == removedId);
            if (other == null) return;
            var mine = await _db.PatientNationalDetails.FirstOrDefaultAsync(n => n.PatientId == keptId);
            if (mine == null) _db.PatientNationalDetails.Add(mine = new PatientNationalDetail { PatientId = keptId, UpdatedBy = User.Name });
            if (mine.MedicareNumber == "") mine.MedicareValidTo = other.MedicareValidTo;
            foreach (var field in new[] { "MedicareNumber", "DvaNumber", "DvaCard", "IndigenousStatus", "SexAtBirth", "GenderIdentity", "GenderIdentityText", "Pronouns", "PronounsText" })
                if (string.IsNullOrEmpty(Get(mine, field)) && !string.IsNullOrEmpty(Get(other, field))) Set(mine, "National.", field, Get(other, field), changes);
            if (mine.Ihi == "" && other.Ihi != "")
            {
                // An identifier may be in the database once.
                var ihi = other.Ihi;
                other.Ihi = "";
                await _db.SaveChangesAsync();
                Set(mine, "National.", "Ihi", ihi, changes);
            }
        }

        // ── Records written to the closed one later ──────────────
        /// <summary>Records somebody saved for the closed record at the moment of the merge or from a page that was still open.</summary>
        public async Task<int> LateCountAsync(int removedId)
        {
            var late = 0;
            foreach (var link in Links()) late += await CallAsync<int>(nameof(CountAsync), link, removedId);
            return late;
        }

        public async Task<int> MoveLateAsync(int mergeId)
        {
            RequireManager();
            var count = 0;
            await SafelyAsync(async () =>
            {
                var merge = await OpenMergeAsync(mergeId);
                var moved = await MoveAllAsync(merge.RemovedPatientId, merge.KeptPatientId, null);
                count = moved.Values.Sum(v => v.Count);
                var all = Read(merge);
                foreach (var (name, ids) in moved) all[name] = all.GetValueOrDefault(name, new()).Union(ids).ToList();
                merge.MovedJson = JsonSerializer.Serialize(all);
                merge.MovedCount += count;
                await _db.SaveChangesAsync();
                if (count > 0) await _store.AuditAsync("MERGE", "Patient", merge.KeptPatientId, $"{count} later records of {merge.RemovedNumber} moved");
                await _support.RecheckActiveMedicinesAsync(merge.KeptPatientId);
            });
            return count;
        }

        private async Task<PatientMerge> OpenMergeAsync(int id)
        {
            var merge = await _db.PatientMerges.FirstOrDefaultAsync(m => m.Id == id) ?? throw new ClinicalException("The merge was not found.");
            return merge.UndoneAt == null ? merge : throw new ClinicalException("This merge was taken back already.");
        }

        // ── Taking a merge back ──────────────────────────────────
        /// <summary>Returns what was moved. Records written after the merge stay at the kept patient: a person must look through them.</summary>
        public async Task UndoAsync(int mergeId, string? reason)
        {
            RequireManager();
            var why = ClinicalStore.Required(reason, "A reason", 500);
            await SafelyAsync(async () =>
            {
                var merge = await OpenMergeAsync(mergeId);
                if (await _db.PatientMerges.AnyAsync(m => m.UndoneAt == null && m.Id > mergeId && m.KeptPatientId == merge.KeptPatientId))
                    throw new ClinicalException("Another record was merged into this patient later. Take that merge back first.");
                await LockAsync(merge.KeptPatientId, merge.RemovedPatientId);
                var kept = await _db.Patients.FirstAsync(p => p.Id == merge.KeptPatientId);
                var removed = await _db.Patients.FirstAsync(p => p.Id == merge.RemovedPatientId);
                if (await _db.BloodTransfusions.IgnoreQueryFilters().AnyAsync(t => t.PatientId == kept.Id && (t.Status == BloodTransfusion.Issued || t.Status == BloodTransfusion.Running)))
                    throw new ClinicalException("A bag of blood is issued for this patient. Finish the transfusion or take the bag back first.");
                await MoveAllAsync(kept.Id, removed.Id, Read(merge));

                // Earlier merges into the record that opens again belong to it again.
                var ids = Read(merge).GetValueOrDefault(EarlierMerges, new());
                foreach (var earlier in await _db.PatientMerges.Where(m => ids.Contains(m.Id)).ToListAsync()) earlier.KeptPatientId = removed.Id;

                var mine = await _db.PatientNationalDetails.FirstOrDefaultAsync(n => n.PatientId == kept.Id);
                var other = await _db.PatientNationalDetails.FirstOrDefaultAsync(n => n.PatientId == removed.Id);
                foreach (var change in Changes(merge))
                {
                    var isNational = change.Field.StartsWith("National.");
                    object? row = isNational ? mine : kept;
                    var field = isNational ? change.Field[9..] : change.Field;
                    if (row == null || (Get(row, field) ?? "") != (change.After ?? "")) continue; // changed by hand since then: stays
                    row.GetType().GetProperty(field)!.SetValue(row, field == "UserId" ? null : change.Before ?? "");
                    if (field == "UserId") removed.UserId = change.After;
                    if (field == "Ihi" && other != null)
                    {
                        await _db.SaveChangesAsync();
                        other.Ihi = change.After ?? "";
                    }
                }
                if (mine is { MedicareNumber: "" }) mine.MedicareValidTo = null;
                if (merge.ClosedUserId != "" && await _db.Users.FirstOrDefaultAsync(u => u.Id == merge.ClosedUserId) is { } account) account.IsActive = true;
                foreach (var session in await _db.FhirAppSessions.Where(s => s.PatientId == kept.Id && s.EndedAt == null).ToListAsync())
                {
                    session.EndedAt = DateTime.Now;
                    session.EndReason = "Patient records were separated";
                }
                removed.IsActive = true;
                merge.UndoneAt = DateTime.Now;
                merge.UndoneBy = User.Name;
                merge.UndoReason = why;
                // The two are different people: they are not suggested again.
                var (first, second) = kept.Id < removed.Id ? (kept.Id, removed.Id) : (removed.Id, kept.Id);
                if (!await _db.NotSamePatients.AnyAsync(n => n.FirstPatientId == first && n.SecondPatientId == second))
                    _db.NotSamePatients.Add(new NotSamePatient { FirstPatientId = first, SecondPatientId = second, Reason = ClinicalStore.Cut("Merge taken back: " + why, 500), DecidedBy = User.Name });
                await _db.SaveChangesAsync();
                await _store.AuditAsync("MERGE_UNDONE", "Patient", kept.Id, $"{merge.RemovedNumber} (record {removed.Id}) was separated from {kept.PatientId} again. Reason: {why}");
                await _support.RecheckActiveMedicinesAsync(kept.Id);
                await _support.RecheckActiveMedicinesAsync(removed.Id);
            });
        }
    }
}
