using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: The list of medicines a patient takes at home, and the comparison of it with the hospital orders at admission,
// at a move to another ward and at discharge. A doctor decides about every single medicine. The program only shows, checks
// that nothing was left out, and reminds. It never orders a medicine by itself.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>One line of the comparison: a medicine of the home list, a hospital order, or both when it is the same medicine.</summary>
    public sealed record MedicineRow(string Key, HomeMedicine? Home, MedicationOrder? Order, MedicineDecision? Earlier, List<CheckFinding> Findings)
    {
        public string Name => Home?.MedicineName ?? Order!.MedicineName;
        public bool NeedsReason => Findings.Any(f => f.NeedsOverride);
    }

    public sealed class MedicineComparison
    {
        public IPDAdmission Stay { get; init; } = null!;
        public string Stage { get; init; } = "";
        public List<MedicineRow> Rows { get; init; } = new();
        /// <summary>What the page was built from. When it is different at saving, somebody changed something in between.</summary>
        public string Basis { get; init; } = "";
        public int LastVersion { get; init; }
    }

    public sealed class DecisionInput
    {
        public string? Key { get; set; }
        public string? Decision { get; set; }
        public string? Dose { get; set; }
        public string? Route { get; set; }
        public string? Frequency { get; set; }
        public string? Reason { get; set; }
    }

    public sealed class ComparisonInput
    {
        public int AdmissionId { get; set; }
        public string? Stage { get; set; }
        public string? Basis { get; set; }
        public bool NoHomeMedicines { get; set; }
        public string? CheckedWith { get; set; }
        public string? Notes { get; set; }
        public List<DecisionInput> Decisions { get; set; } = new();
    }

    /// <summary>What is still to do for one open stay.</summary>
    public sealed record StayMedicines(IPDAdmission Stay, int HomeCount, MedicineReconciliation? Last, MedicineReconciliation? ForDischarge, bool AdmissionDue, bool TransferDue, bool NewEntries, bool DischargeReady)
    {
        public string? NextStage => AdmissionDue ? MedicineReconciliation.Admission : TransferDue || NewEntries ? MedicineReconciliation.Transfer : null;
        public string Text => AdmissionDue ? "Not compared since the admission" : TransferDue ? "Moved to another ward since the last comparison" : NewEntries ? "New medicines since the last comparison" : "Compared";
    }

    public class MedicineReconciliationService
    {
        public const string Readers = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist";
        public const string Recorders = "Doctor,Nurse,Pharmacist";
        public const string AlertSource = "MedicineReconciliation";

        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly ApplicationDbContext _db;

        public MedicineReconciliationService(ClinicalStore store, ChartService chart, DecisionSupportService support)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _db = store.Db;
        }

        // ── Same medicine? ───────────────────────────────────────
        private static readonly Regex Amount = new(@"^\d+([.,]\d+)?(mg|mcg|µg|ug|g|ml|l|iu|units?|%)?$", RegexOptions.Compiled);
        private static readonly HashSet<string> Forms = new() { "mg", "mcg", "µg", "ug", "g", "ml", "l", "iu", "unit", "units", "tablet", "tablets", "tab", "tabs", "capsule", "capsules", "cap", "caps" };

        /// <summary>The name without strength and tablet: "Metformin 500 mg tablets" becomes "metformin". Empty when nothing is left.</summary>
        public static string NameKey(string? name) => string.Join(" ", Regex.Split((name ?? "").ToLowerInvariant(), @"[^\p{L}\p{N}.,%]+")
            .Select(w => w.Trim('.', ',')).Where(w => w.Length > 0 && !Amount.IsMatch(w) && !Forms.Contains(w)));

        /// <summary>The whole name or the substance is equal. A combination is not the same as one of its parts, so both get a line.</summary>
        public static bool SameMedicine(int? idA, string? nameA, string? genericA, int? idB, string? nameB, string? genericB)
        {
            if (idA != null && idA == idB) return true;
            return new[] { NameKey(nameA), NameKey(genericA) }.Any(a => new[] { NameKey(nameB), NameKey(genericB) }.Any(b => SameKey(a, b)));
        }

        // "Metformin" and "Metformin HCl" are one medicine. Two different salts are not: tartrate and succinate of metoprolol act for a different time.
        // For minerals the salt is the medicine itself, so these names must be equal.
        private static readonly HashSet<string> Salts = new() { "hcl", "hydrochloride", "hydrobromide", "sodium", "potassium", "calcium", "magnesium", "sulfate", "sulphate", "maleate", "mesylate", "besylate", "besilate", "tartrate", "succinate", "fumarate" };
        private static readonly HashSet<string> Minerals = new() { "sodium", "potassium", "calcium", "magnesium", "iron", "ferrous", "ferric", "zinc", "lithium", "aluminium" };

        private static bool SameKey(string a, string b)
        {
            if (a == "" || b == "") return false;
            if (a == b) return true;
            var (x, y) = (a.Split(' '), b.Split(' '));
            if (Minerals.Contains(x[0]) || x.Length == y.Length) return false;
            var (longer, shorter) = x.Length > y.Length ? (x, y) : (y, x);
            return longer.Take(shorter.Length).SequenceEqual(shorter) && longer.Skip(shorter.Length).All(Salts.Contains) && !shorter.Skip(1).Any(Salts.Contains);
        }

        private static bool Same(HomeMedicine h, MedicationOrder o) => SameMedicine(h.MedicineId, h.MedicineName, h.GenericName, o.MedicineId, o.MedicineName, o.GenericName);
        private static string How(string dose, string route, string frequency) => ClinicalStore.Cut(string.Join(", ", new[] { dose, route.ToLowerInvariant(), frequency }.Where(t => t != "")), 200);
        public static string How(HomeMedicine h) => How(h.Dose, h.Route, h.Frequency);
        public static string How(MedicationOrder o) => How(o.Dose, o.Route, o.Frequency);
        public static string How(MedicineDecision d) => How(d.Dose, d.Route, d.Frequency);
        private static string Plain(string? text) => Regex.Replace((text ?? "").ToLowerInvariant(), @"\s+", "");

        // ── Home medicines ───────────────────────────────────────
        private void RequireRecorder()
        {
            if (!Recorders.Split(',').Any(_store.User.IsInRole)) throw new ClinicalException("Only a doctor, a nurse or a pharmacist can do this.");
        }

        public async Task<List<HomeMedicine>> HomeAsync(int patientId)
        {
            await _chart.RequireAccessAsync(patientId);
            return await _db.HomeMedicines.AsNoTracking().Where(h => h.PatientId == patientId)
                .OrderBy(h => h.Status == HomeMedicine.Taken ? 0 : h.Status == HomeMedicine.Paused ? 1 : 2).ThenBy(h => h.MedicineName).ThenByDescending(h => h.Id).ToListAsync();
        }

        /// <summary>Medicines given out by the pharmacy in the last half year that are not on the home list yet.</summary>
        public async Task<List<Prescription>> DispensedAsync(int patientId, IEnumerable<HomeMedicine> home)
        {
            var since = DateTime.Today.AddDays(-180);
            var given = await _db.Prescriptions.AsNoTracking().Include(p => p.Medicine).Include(p => p.PharmacyBill)
                .Where(p => p.PharmacyBill.PatientId == patientId && p.PharmacyBill.BillDate >= since).OrderByDescending(p => p.PharmacyBill.BillDate).Take(100).ToListAsync();
            var known = home.Where(h => h.IsCurrent).ToList();
            return given.Where(p => p.Medicine != null && !known.Any(h => SameMedicine(h.MedicineId, h.MedicineName, h.GenericName, p.MedicineId, p.Medicine.Name, p.Medicine.GenericName)))
                .DistinctBy(p => p.MedicineId).Take(10).ToList();
        }

        /// <summary>Adds a medicine to the home list. Returns what the checks found, for the page.</summary>
        public async Task<List<CheckFinding>> AddHomeAsync(int patientId, string? name, string? dose, string? route, string? frequency, string? reason, string? lastTaken, string? source)
        {
            RequireRecorder();
            await _chart.RequireAccessAsync(patientId);
            var text = ClinicalStore.Required(name, "The name of the medicine", 250);
            var known = await FromPharmacyAsync(text);
            var item = new HomeMedicine
            {
                PatientId = patientId, MedicineId = known?.Id, MedicineName = text, GenericName = ClinicalStore.Cut(known?.GenericName, 250),
                Dose = ClinicalStore.Cut(dose, 100), Route = ClinicalStore.OneOf(string.IsNullOrWhiteSpace(route) ? "Oral" : route, "Route", MedicationOrder.Routes), Frequency = ClinicalStore.Cut(frequency, 60),
                Reason = ClinicalStore.Cut(reason, 200), LastTaken = ClinicalStore.Cut(lastTaken, 100), Source = ClinicalStore.OneOf(source, "Source", HomeMedicine.Sources), RecordedBy = _store.User.Name
            };
            var twin = (await _db.HomeMedicines.AsNoTracking().Where(h => h.PatientId == patientId && (h.Status == HomeMedicine.Taken || h.Status == HomeMedicine.Paused)).ToListAsync())
                .FirstOrDefault(h => SameMedicine(h.MedicineId, h.MedicineName, h.GenericName, item.MedicineId, item.MedicineName, item.GenericName) && h.Route == item.Route);
            if (twin != null) throw new ClinicalException($"{twin.MedicineName} is on the list already ({How(twin)}). Change that entry.");
            _db.HomeMedicines.Add(item);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "HomeMedicine", item.Id, $"Patient {patientId}: {item.MedicineName} {How(item)}. Source: {item.Source}");
            return await FindingsAsync(patientId, item, null);
        }

        private async Task<Medicine?> FromPharmacyAsync(string text)
        {
            var all = await _db.Medicines.AsNoTracking().Where(m => m.IsActive).ToListAsync();
            return all.FirstOrDefault(m => Plain($"{m.Name} {m.Strength}") == Plain(text)) ?? all.FirstOrDefault(m => Plain(m.Name) == Plain(text));
        }

        private async Task<HomeMedicine> FindHomeAsync(int id)
        {
            RequireRecorder();
            var item = await _db.HomeMedicines.FirstOrDefaultAsync(h => h.Id == id) ?? throw new ClinicalException("The medicine was not found.");
            await _chart.RequireAccessAsync(item.PatientId);
            if (!item.IsCurrent) throw new ClinicalException("This entry is closed already.");
            return item;
        }

        public async Task UpdateHomeAsync(int id, string? dose, string? route, string? frequency, string? lastTaken, string? reason)
        {
            var item = await FindHomeAsync(id);
            var why = ClinicalStore.Required(reason, "The reason for the change", 500);
            var before = How(item);
            item.Dose = ClinicalStore.Cut(dose, 100);
            item.Route = ClinicalStore.OneOf(route, "Route", MedicationOrder.Routes);
            item.Frequency = ClinicalStore.Cut(frequency, 60);
            item.LastTaken = ClinicalStore.Cut(lastTaken, 100);
            item.StatusReason = why;
            Touch(item);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "HomeMedicine", id, $"{item.MedicineName}: {before} -> {How(item)}. {why}");
        }

        public async Task EndHomeAsync(int id, bool inError, string? reason)
        {
            var item = await FindHomeAsync(id);
            item.StatusReason = ClinicalStore.Required(reason, "A reason", 500);
            item.Status = inError ? HomeMedicine.InError : HomeMedicine.Stopped;
            Touch(item);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(inError ? "ENTERED_IN_ERROR" : "STOP", "HomeMedicine", id, $"{item.MedicineName}: {item.StatusReason}");
        }

        private void Touch(HomeMedicine item)
        {
            item.ChangedBy = _store.User.Name;
            item.ChangedAt = DateTime.Now;
        }

        // ── Comparison ───────────────────────────────────────────
        private async Task<IPDAdmission> StayAsync(int admissionId)
        {
            var stay = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward).FirstOrDefaultAsync(a => a.Id == admissionId)
                ?? throw new ClinicalException("The hospital stay was not found.");
            await _chart.RequireAccessAsync(stay.PatientId);
            return stay;
        }

        /// <summary>Allergies and interactions. The order of the same medicine is no finding here: it stands beside it.</summary>
        private async Task<List<CheckFinding>> FindingsAsync(int patientId, HomeMedicine? home, MedicationOrder? order)
        {
            var found = await _support.CheckMedicineAsync(patientId, home?.MedicineName ?? order!.MedicineName, home?.GenericName ?? order!.GenericName, order?.Id, home?.MedicineId ?? order?.MedicineId);
            if (order != null) found.AddRange(await _support.CheckDoseAsync(patientId, order));
            return found.Where(f => f.AlertType != "Duplicate medicine").ToList();
        }

        private static List<(HomeMedicine? Home, MedicationOrder? Order)> Pair(IEnumerable<HomeMedicine> home, IEnumerable<MedicationOrder> orders)
        {
            var left = orders.ToList();
            var rows = new List<(HomeMedicine?, MedicationOrder?)>();
            foreach (var h in home)
            {
                var o = left.FirstOrDefault(x => Same(h, x) && x.Route == h.Route) ?? left.FirstOrDefault(x => Same(h, x));
                if (o != null) left.Remove(o);
                rows.Add((h, o));
            }
            rows.AddRange(left.Select(o => ((HomeMedicine?)null, (MedicationOrder?)o)));
            return rows;
        }

        private Task<List<HomeMedicine>> CurrentHomeAsync(int patientId) => _db.HomeMedicines.AsNoTracking()
            .Where(h => h.PatientId == patientId && (h.Status == HomeMedicine.Taken || h.Status == HomeMedicine.Paused)).OrderBy(h => h.MedicineName).ThenBy(h => h.Id).ToListAsync();

        private Task<List<MedicationOrder>> OpenOrdersAsync(int patientId) => _db.MedicationOrders.AsNoTracking()
            .Where(o => o.PatientId == patientId && (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending)).OrderBy(o => o.MedicineName).ThenBy(o => o.Id).ToListAsync();

        public async Task<MedicineComparison> CompareAsync(int admissionId, string? stage)
        {
            var step = ClinicalStore.OneOf(stage, "Step", MedicineReconciliation.Stages);
            var stay = await StayAsync(admissionId);
            if (stay.Status != "Admitted") throw new ClinicalException("The patient is not in the hospital any more. The comparison belongs to an open stay.");
            var past = await _db.MedicineReconciliations.AsNoTracking().Include(r => r.Decisions).Where(r => r.IPDAdmissionId == admissionId).OrderByDescending(r => r.Id).ToListAsync();
            var rows = new List<MedicineRow>();
            foreach (var (home, order) in Pair(await CurrentHomeAsync(stay.PatientId), await OpenOrdersAsync(stay.PatientId)))
            {
                var earlier = past.SelectMany(r => r.Decisions).FirstOrDefault(d => (home != null && d.HomeMedicineId == home.Id) || (order != null && d.MedicationOrderId == order.Id));
                if (earlier != null) earlier.MedicineReconciliation = past.First(r => r.Id == earlier.MedicineReconciliationId);
                rows.Add(new MedicineRow($"h{home?.Id ?? 0}o{order?.Id ?? 0}", home, order, earlier, await FindingsAsync(stay.PatientId, home, order)));
            }
            var version = past.Where(r => r.Stage == step).Select(r => r.Version).DefaultIfEmpty(0).Max();
            var basis = $"{version}|" + string.Join("|", rows.Select(r => $"{r.Key}:{(r.Home == null ? "" : How(r.Home))}:{(r.Order == null ? "" : How(r.Order))}"));
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(basis)))[..32];
            return new MedicineComparison { Stay = stay, Stage = step, Rows = rows, Basis = hash, LastVersion = version };
        }

        public async Task<MedicineReconciliation> CompleteAsync(ComparisonInput input)
        {
            _store.User.RequireDoctor("decide about the medicines");
            var now = await CompareAsync(input.AdmissionId, input.Stage);
            if (now.Basis != input.Basis) throw new ClinicalException("The medicines were changed by somebody else in the meantime. Look at the list again before you decide.");
            var hasHome = now.Rows.Any(r => r.Home != null);
            var first = now.Stage == MedicineReconciliation.Admission;
            if (hasHome && input.NoHomeMedicines) throw new ClinicalException("There are medicines on the home list. Remove the tick, or end the entries first.");
            if (first && !hasHome && !input.NoHomeMedicines) throw new ClinicalException("The home list is empty. Add the medicines, or confirm that the patient takes none.");
            var record = new MedicineReconciliation
            {
                HospitalId = now.Stay.HospitalId, PatientId = now.Stay.PatientId, IPDAdmissionId = now.Stay.Id, Stage = now.Stage, Version = now.LastVersion + 1,
                WardId = now.Stay.Bed?.WardId, WardName = ClinicalStore.Cut(now.Stay.Bed?.Ward?.Name, 150), NoHomeMedicines = !hasHome && input.NoHomeMedicines,
                CheckedWith = first ? ClinicalStore.OneOf(input.CheckedWith, "Checked with", HomeMedicine.Sources) : "", Notes = ClinicalStore.Cut(input.Notes, 1000),
                CompletedByUserId = _store.User.Id, CompletedBy = _store.User.Name
            };
            foreach (var row in now.Rows)
                record.Decisions.Add(Decide(row, now.Stage, input.Decisions.FirstOrDefault(d => d.Key == row.Key)));

            try
            {
                await _store.InTransactionAsync(async () =>
                {
                    _db.MedicineReconciliations.Add(record);
                    if (now.Stage != MedicineReconciliation.Discharge) // the orders of a patient who goes home end with the discharge
                        foreach (var d in record.Decisions.Where(d => !d.GoesOn && d.MedicationOrderId != null))
                            await EndOrderAsync(_db, await _db.MedicationOrders.FirstAsync(o => o.Id == d.MedicationOrderId), _store.User.Name, $"{(d.Decision == MedicineDecision.Pause ? "Paused" : "Stopped")} when the medicines were compared: {d.Reason}");
                    foreach (var alert in await _db.ClinicalAlerts.Where(a => a.SourceType == AlertSource && a.SourceId == record.IPDAdmissionId && a.Status == ClinicalAlert.Open).ToListAsync())
                    {
                        alert.Status = ClinicalAlert.Acknowledged; alert.AnsweredBy = _store.User.Name; alert.AnsweredAt = DateTime.Now; alert.AnswerNote = "The medicines were compared.";
                    }
                    await _db.SaveChangesAsync();
                });
            }
            catch (DbUpdateException)
            {
                throw new ClinicalException("Somebody else finished this comparison at the same moment. Open the page again.");
            }
            await _store.AuditAsync("RECONCILE", "MedicineReconciliation", record.Id, ClinicalStore.Cut($"{record.Stage}, stay {record.IPDAdmissionId}, version {record.Version}: " + (record.Decisions.Count == 0 ? "no medicines" : string.Join("; ", record.Decisions.Select(d => $"{d.MedicineName}: {d.Decision}"))), 1500));
            return record;
        }

        private static MedicineDecision Decide(MedicineRow row, string stage, DecisionInput? input)
        {
            if (string.IsNullOrWhiteSpace(input?.Decision)) throw new ClinicalException($"Decide about {row.Name}.");
            var choice = ClinicalStore.OneOf(input.Decision, $"Decision about {row.Name}", MedicineDecision.Continue, MedicineDecision.Change, MedicineDecision.Pause, MedicineDecision.Stop);
            if (choice == MedicineDecision.Pause && row.Home == null) throw new ClinicalException($"{row.Name} is not a home medicine. Continue or stop it.");
            var d = new MedicineDecision
            {
                HomeMedicineId = row.Home?.Id, MedicationOrderId = row.Order?.Id, MedicineName = row.Name, AtHome = row.Home == null ? "" : How(row.Home), InHospital = row.Order == null ? "" : How(row.Order),
                Decision = choice, Reason = ClinicalStore.Cut(input.Reason, 500)
            };
            if (choice == MedicineDecision.Change)
            {
                d.Dose = ClinicalStore.Required(input.Dose, $"The new dose of {row.Name}", 100);
                d.Route = ClinicalStore.OneOf(input.Route, $"Route of {row.Name}", MedicationOrder.Routes);
                d.Frequency = ClinicalStore.Required(input.Frequency, $"How often {row.Name} is taken", 60);
            }
            else if (choice == MedicineDecision.Continue)
            {
                // On the ward the hospital order counts, at admission and for home what the patient takes there.
                var order = row.Home == null || (stage == MedicineReconciliation.Transfer && row.Order != null);
                (d.Dose, d.Route, d.Frequency) = order ? (row.Order!.Dose, row.Order.Route, row.Order.Frequency) : (row.Home!.Dose, row.Home.Route, row.Home.Frequency);
            }
            if (d.Reason == "" && stage == MedicineReconciliation.Discharge && row.Home == null && choice == MedicineDecision.Stop) d.Reason = "Only needed in the hospital";
            if (d.Reason == "" && choice != MedicineDecision.Continue) throw new ClinicalException($"Enter a reason for the decision about {row.Name}.");
            if (d.Reason == "" && row.NeedsReason) throw new ClinicalException($"{row.Name}: {row.Findings.First(f => f.NeedsOverride).Message} Enter a reason when it is to be taken all the same.");
            return d;
        }

        /// <summary>Ends a hospital order and the request it came from. The caller saves.</summary>
        internal static async Task EndOrderAsync(ApplicationDbContext db, MedicationOrder order, string userName, string reason)
        {
            var waiting = order.Status == MedicationOrder.Pending;
            reason = ClinicalStore.Cut(reason, 500);
            order.Status = MedicationOrder.Stopped;
            order.StoppedAt = DateTime.Now;
            order.StoppedBy = userName;
            order.StopReason = reason;
            var parent = await db.ClinicalOrders.IgnoreQueryFilters().Include(o => o.Events).FirstOrDefaultAsync(o => o.MedicationOrderId == order.Id);
            if (parent is not { IsOpen: true }) return;
            parent.Status = waiting ? ClinicalOrder.Cancelled : ClinicalOrder.Completed;
            if (waiting) parent.CancelReason = reason; else { parent.CompletedAt = DateTime.Now; parent.Outcome = "Stopped: " + reason; }
            parent.Events.Add(new ClinicalOrderEvent { Status = "Stopped", Details = reason, UserName = userName });
        }

        // ── What is open ─────────────────────────────────────────
        public async Task<List<StayMedicines>> OpenStaysAsync(int? patientId = null)
        {
            var stays = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward)
                .Where(a => a.Status == "Admitted" && (patientId == null || a.PatientId == patientId)).OrderBy(a => a.AdmissionDate).ToListAsync();
            var open = _db.IPDAdmissions.Where(a => a.Status == "Admitted" && (patientId == null || a.PatientId == patientId));
            var home = (await _db.HomeMedicines.AsNoTracking().Where(h => (h.Status == HomeMedicine.Taken || h.Status == HomeMedicine.Paused) && open.Any(a => a.PatientId == h.PatientId)).ToListAsync()).ToLookup(h => h.PatientId);
            var orders = (await _db.MedicationOrders.AsNoTracking().Where(o => (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending) && open.Any(a => a.PatientId == o.PatientId)).ToListAsync()).ToLookup(o => o.PatientId);
            var done = (await _db.MedicineReconciliations.AsNoTracking().Include(r => r.Decisions).Where(r => open.Any(a => a.Id == r.IPDAdmissionId)).ToListAsync()).ToLookup(r => r.IPDAdmissionId);
            return stays.Select(s =>
            {
                var past = done[s.Id].OrderByDescending(r => r.Id).ToList();
                var last = past.FirstOrDefault();
                var leaving = past.FirstOrDefault(r => r.Stage == MedicineReconciliation.Discharge);
                var never = !past.Any(r => r.Stage == MedicineReconciliation.Admission);
                var decided = past.SelectMany(r => r.Decisions).Where(d => d.HomeMedicineId != null).Select(d => d.HomeMedicineId!.Value).ToHashSet();
                var moved = last != null && s.Bed != null && last.WardId != s.Bed.WardId;
                var ready = leaving != null && home[s.PatientId].All(h => leaving.Decisions.Any(d => d.HomeMedicineId == h.Id && d.AtHome == How(h)))
                    && orders[s.PatientId].All(o => leaving.Decisions.Any(d => d.MedicationOrderId == o.Id));
                return new StayMedicines(s, home[s.PatientId].Count(), last, leaving, never, !never && moved, !never && home[s.PatientId].Any(h => !decided.Contains(h.Id)), ready);
            }).ToList();
        }

        /// <summary>For each medicine that goes on: is it ordered, and as decided? For the others: is an order still open?</summary>
        public async Task<Dictionary<int, string>> OrderStateAsync(MedicineReconciliation record)
        {
            var orders = await OpenOrdersAsync(record.PatientId);
            var state = new Dictionary<int, string>();
            foreach (var d in record.Decisions)
            {
                var home = d.HomeMedicine;
                var order = orders.FirstOrDefault(o => o.Id == d.MedicationOrderId) ?? orders.FirstOrDefault(o => SameMedicine(home?.MedicineId, d.MedicineName, home?.GenericName, o.MedicineId, o.MedicineName, o.GenericName));
                state[d.Id] = d.GoesOn
                    ? order == null ? "Not ordered" : Plain(order.Dose) == Plain(d.Dose) && Plain(order.Frequency) == Plain(d.Frequency) && order.Route == d.Route ? "Ordered" : "Ordered differently: " + How(order)
                    : order == null ? "" : "Still ordered: " + How(order);
            }
            return state;
        }

        /// <summary>Raises one alert for each stay without a comparison after the set number of hours. 0 hours switch it off.</summary>
        public async Task<int> RemindAsync()
        {
            var hours = await _store.IntSettingAsync("Clinical:ReconciliationHours", 24);
            if (hours == 0) return 0;
            var now = DateTime.Now;
            var due = await _db.IPDAdmissions.IgnoreQueryFilters().AsNoTracking()
                // Older stays are in the list of the page. After an update nobody gets a flood of alerts.
                .Where(a => a.Status == "Admitted" && a.AdmissionDate <= now.AddHours(-hours) && a.AdmissionDate > now.AddHours(-hours).AddDays(-3)
                    && !_db.MedicineReconciliations.IgnoreQueryFilters().Any(r => r.IPDAdmissionId == a.Id)
                    && !_db.ClinicalAlerts.IgnoreQueryFilters().Any(x => x.SourceType == AlertSource && x.SourceId == a.Id))
                .Select(a => new { a.Id, a.PatientId, a.HospitalId }).Take(50).ToListAsync();
            foreach (var a in due)
                await _support.RaiseAsync(a.PatientId, a.HospitalId, new("Medicines not compared", "Warning", $"The home medicines have not been compared with the hospital orders {hours} hours after the admission."), AlertSource, a.Id);
            return due.Count;
        }

        // ── Discharge ────────────────────────────────────────────
        /// <summary>
        /// The patient leaves: open hospital orders end, and the home list becomes what the doctor decided for home.
        /// Called while the discharge is saved; the caller saves.
        /// </summary>
        public static async Task OnDischargeAsync(ApplicationDbContext db, IPDAdmission stay)
        {
            var by = ClinicalStore.Cut(db.ActingUserName, 256);
            var orders = await db.MedicationOrders.IgnoreQueryFilters().Where(o => o.PatientId == stay.PatientId && o.HospitalId == stay.HospitalId
                && (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending)).ToListAsync();
            foreach (var o in orders) await EndOrderAsync(db, o, by, "Discharged from the hospital");

            var record = await db.MedicineReconciliations.IgnoreQueryFilters().Include(r => r.Decisions).Where(r => r.IPDAdmissionId == stay.Id && r.Stage == MedicineReconciliation.Discharge)
                .OrderByDescending(r => r.Version).FirstOrDefaultAsync();
            if (record == null) return;
            var home = await db.HomeMedicines.Where(h => h.PatientId == stay.PatientId).ToListAsync();
            foreach (var d in record.Decisions)
            {
                var item = home.FirstOrDefault(h => h.Id == d.HomeMedicineId);
                if (d.HomeMedicineId != null && item is not { IsCurrent: true }) continue; // ended by somebody after the comparison
                if (item != null && d.Decision != MedicineDecision.Continue || item is { Status: HomeMedicine.Paused })
                {
                    item!.Status = d.Decision switch { MedicineDecision.Continue => HomeMedicine.Taken, MedicineDecision.Pause => HomeMedicine.Paused, _ => HomeMedicine.Stopped };
                    item.StatusReason = ClinicalStore.Cut(d.Decision == MedicineDecision.Change ? $"Changed at discharge to {How(d)}. {d.Reason}" : d.Reason, 500);
                    item.ChangedAt = DateTime.Now;
                    item.ChangedBy = record.CompletedBy;
                }
                if (!(d.Decision == MedicineDecision.Change || (item == null && d.Decision == MedicineDecision.Continue))) continue;
                var order = d.MedicationOrderId == null ? null : await db.MedicationOrders.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(o => o.Id == d.MedicationOrderId);
                db.HomeMedicines.Add(new HomeMedicine
                {
                    PatientId = stay.PatientId, MedicineId = item?.MedicineId ?? order?.MedicineId, MedicineName = d.MedicineName, GenericName = item?.GenericName ?? order?.GenericName ?? "",
                    Dose = d.Dose, Route = d.Route, Frequency = d.Frequency, Reason = item?.Reason ?? "", Source = "Discharge", RecordedBy = record.CompletedBy
                });
            }
        }

        /// <summary>The lines for the discharge report: first what is taken at home, then what was stopped.</summary>
        public static List<(string Name, string How, string Status, string Note)> ForReport(MedicineReconciliation record) => record.Decisions
            .Where(d => d.HomeMedicineId != null || d.GoesOn).Select(d => (d.MedicineName, d.GoesOn ? How(d) : "–",
                d.Decision switch { MedicineDecision.Stop => "STOPPED", MedicineDecision.Pause => "PAUSED", _ => d.HomeMedicineId == null ? "NEW" : d.Decision == MedicineDecision.Change ? "CHANGED" : "Unchanged" },
                string.Join(". ", new[] { d.HomeMedicineId != null && d.Decision != MedicineDecision.Continue && d.AtHome != "" ? "Before: " + d.AtHome : "", d.Reason }.Where(t => t != ""))))
            .OrderBy(r => r.Item3 == "STOPPED" ? 2 : r.Item3 == "PAUSED" ? 1 : 0).ThenBy(r => r.MedicineName).ToList();
    }
}
