using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Order sets. A doctor writes a set, another doctor approves it. Placing a set makes ordinary orders through
// OrderService: each line can be left out, each line goes through the same checks as a single order, all or nothing is saved.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>One line on the page where a set is placed: what the clinician typed, and what the checks found.</summary>
    public sealed class SetLineInput
    {
        public int LineId { get; set; }
        public bool Take { get; set; }
        public string? Priority { get; set; }
        public string? Dose { get; set; }
        public string? Frequency { get; set; }
        public string? ScheduleTimes { get; set; }
        public string? OverrideReason { get; set; }
        /// <summary>Keys of the findings that were on the page when it was sent.</summary>
        public string? Seen { get; set; }
    }

    public sealed class SetPlacement
    {
        public int VersionId { get; set; }
        public int PatientId { get; set; }
        public string? EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        public string? ClinicalReason { get; set; }
        public DateTime? StartAt { get; set; }
        public Guid FormKey { get; set; }
        public List<SetLineInput> Lines { get; set; } = new();
    }

    /// <summary>What the page has to show at one line.</summary>
    public sealed class LineState
    {
        public List<CheckFinding> Findings { get; set; } = new();
        /// <summary>Has to be corrected before the set can be placed.</summary>
        public string Problem { get; set; } = "";
        /// <summary>The line cannot be ordered at the moment, for example a medicine that was taken off the list.</summary>
        public string Blocked { get; set; } = "";
        public bool NeedsReason => Findings.Any(f => f.NeedsOverride);
        public string Seen => string.Join(",", Findings.Select(Key));
        public static string Key(CheckFinding f) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(f.Severity + f.Message)))[..12];
    }

    /// <summary>Nothing was ordered. The reasons are listed for each line.</summary>
    public sealed class SetNotPlacedException : ClinicalException
    {
        public IReadOnlyDictionary<int, LineState> Lines { get; }
        public SetNotPlacedException(string message, IReadOnlyDictionary<int, LineState> lines) : base(message) => Lines = lines;
    }

    public class OrderSetService
    {
        public const string Readers = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist";
        public const int MostLines = 60;
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly OrderService _orders;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public OrderSetService(ClinicalStore store, ChartService chart, DecisionSupportService support, OrderService orders)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _orders = orders;
            _db = store.Db;
        }

        // ── Reading ──────────────────────────────────────────────
        private IQueryable<OrderSetVersion> Full() => _db.OrderSetVersions.Include(v => v.OrderSet)
            .Include(v => v.Lines).ThenInclude(l => l.LabTest).Include(v => v.Lines).ThenInclude(l => l.RadiologyTest).Include(v => v.Lines).ThenInclude(l => l.Medicine);

        public async Task<OrderSetVersion> VersionAsync(int id) => await Full().FirstOrDefaultAsync(v => v.Id == id) ?? throw new ClinicalException("The order set was not found.");

        /// <summary>The approved versions of the sets that are switched on.</summary>
        public Task<List<OrderSetVersion>> InUseAsync() =>
            Full().AsNoTracking().Where(v => v.Status == OrderSetVersion.Approved && v.OrderSet.IsActive).OrderBy(v => v.Name).ToListAsync();

        public static string NameOf(OrderSetLine l) => l.OrderType switch
        {
            ClinicalOrder.Laboratory => l.LabTest?.TestName ?? "",
            ClinicalOrder.Imaging => l.RadiologyTest?.TestName ?? "",
            ClinicalOrder.Medication => l.Medicine == null ? "" : $"{l.Medicine.Name} {l.Medicine.Strength}".Trim(),
            _ => l.Description
        };

        public static string DetailsOf(OrderSetLine l)
        {
            if (l.OrderType != ClinicalOrder.Medication) return "";
            var parts = new List<string> { l.Dose == "" ? "dose to be decided for each patient" : l.Dose, l.Route.ToLowerInvariant(), l.Frequency };
            if (l.ScheduleTimes != "") parts.Add(l.ScheduleTimes.Replace(",", ", "));
            if (l.DurationDays != null) parts.Add(l.DurationDays == 1 ? "for 1 day" : $"for {l.DurationDays} days");
            if (l.Instructions != "") parts.Add(l.Instructions);
            return string.Join(", ", parts.Where(p => p != ""));
        }

        /// <summary>Why this line cannot be ordered now. Empty: it can.</summary>
        public static string BlockedBecause(OrderSetLine l) => l.OrderType switch
        {
            ClinicalOrder.Laboratory when l.LabTest is not { IsActive: true } => "The laboratory does not offer this test any more.",
            ClinicalOrder.Imaging when l.RadiologyTest is not { IsActive: true } => "Radiology does not offer this examination any more.",
            ClinicalOrder.Medication when l.Medicine is not { IsActive: true } => "The pharmacy does not list this medicine any more.",
            _ => ""
        };

        public bool Wrote(OrderSetVersion v) => v.WriterIds.Contains($";{User.Id};", StringComparison.Ordinal);

        // ── Writing ──────────────────────────────────────────────
        private void Head(OrderSetVersion v, string? name, string? purpose, string? source)
        {
            v.Name = ClinicalStore.Required(name, "The name", 150);
            v.Purpose = ClinicalStore.Required(purpose, "For which patients the set is meant", 1000);
            v.SourceReference = ClinicalStore.Required(source, "The clinical source", 500);
        }

        private async Task RequireFreeNameAsync(string name, int setId)
        {
            if (await _db.OrderSetVersions.AnyAsync(v => v.OrderSetId != setId && v.Name == name && (v.Status == OrderSetVersion.Draft || v.Status == OrderSetVersion.Waiting || v.Status == OrderSetVersion.Approved)))
                throw new ClinicalException("There is already an order set with this name.");
        }

        private void AddWriter(OrderSetVersion v)
        {
            if (Wrote(v)) return;
            if (v.WriterIds.Length + User.Id.Length + 1 > 4000) throw new ClinicalException("Too many people have written on this draft. Withdraw it and start a new version.");
            v.WriterIds += User.Id + ";";
        }

        public async Task<OrderSetVersion> CreateAsync(string? name, string? purpose, string? source)
        {
            User.RequireDoctor("write an order set");
            var version = new OrderSetVersion { VersionNumber = 1, CreatedBy = User.Name };
            Head(version, name, purpose, source);
            AddWriter(version);
            await RequireFreeNameAsync(version.Name, 0);
            version.OrderSet = new OrderSet { Name = version.Name, CreatedBy = User.Name };
            _db.OrderSetVersions.Add(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "OrderSet", version.OrderSetId, version.Name);
            return version;
        }

        /// <summary>A copy of the version in use (or of the newest one) to be changed. The version in use stays in use until the copy is approved.</summary>
        public async Task<OrderSetVersion> NewVersionAsync(int setId, string? reason)
        {
            User.RequireDoctor("change an order set");
            var why = ClinicalStore.Required(reason, "The reason for the change", 500);
            var versions = await Full().Where(v => v.OrderSetId == setId).ToListAsync();
            if (versions.Count == 0) throw new ClinicalException("The order set was not found.");
            if (versions.Any(v => v.Status is OrderSetVersion.Draft or OrderSetVersion.Waiting)) throw new ClinicalException("There is already a version that is not approved yet. Finish or withdraw it first.");
            var from = versions.FirstOrDefault(v => v.Status == OrderSetVersion.Approved) ?? versions.OrderByDescending(v => v.VersionNumber).First();
            var copy = new OrderSetVersion
            {
                OrderSetId = setId, VersionNumber = versions.Max(v => v.VersionNumber) + 1, Name = from.Name, Purpose = from.Purpose, SourceReference = from.SourceReference, ChangeReason = why, CreatedBy = User.Name,
                Lines = from.Lines.OrderBy(l => l.Position).Select(l => new OrderSetLine
                {
                    Position = l.Position, OrderType = l.OrderType, Priority = l.Priority, IsPreselected = l.IsPreselected, Advice = l.Advice, LabTestId = l.LabTestId, RadiologyTestId = l.RadiologyTestId, Description = l.Description,
                    MedicineId = l.MedicineId, Dose = l.Dose, Route = l.Route, Frequency = l.Frequency, ScheduleTimes = l.ScheduleTimes, IsPrn = l.IsPrn, DurationDays = l.DurationDays, Instructions = l.Instructions
                }).ToList()
            };
            AddWriter(copy);
            _db.OrderSetVersions.Add(copy);
            await SaveOnceAsync();
            await _store.AuditAsync("UPDATE", "OrderSet", setId, $"Version {copy.VersionNumber} started: {why}");
            return copy;
        }

        private async Task<OrderSetVersion> DraftAsync(int versionId)
        {
            User.RequireDoctor("change an order set");
            var version = await VersionAsync(versionId);
            if (version.Status != OrderSetVersion.Draft) throw new ClinicalException("Only a draft can be changed.");
            return version;
        }

        public async Task SaveHeadAsync(int versionId, string? name, string? purpose, string? source)
        {
            var version = await DraftAsync(versionId);
            Head(version, name, purpose, source);
            await RequireFreeNameAsync(version.Name, version.OrderSetId);
            AddWriter(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}: name, purpose and source");
        }

        /// <summary>Adds a line, or changes the line with this id.</summary>
        public async Task SaveLineAsync(int versionId, OrderSetLine input)
        {
            var version = await DraftAsync(versionId);
            var line = input.Id == 0 ? new OrderSetLine { Position = version.Lines.Select(l => l.Position).DefaultIfEmpty().Max() + 1 } : version.Lines.FirstOrDefault(l => l.Id == input.Id) ?? throw new ClinicalException("The line was not found.");
            if (input.Id == 0 && version.Lines.Count >= MostLines) throw new ClinicalException($"A set can have {MostLines} lines at most.");
            var type = ClinicalStore.OneOf(input.OrderType, "Order type", ClinicalOrder.Types);
            line.LabTestId = line.RadiologyTestId = line.MedicineId = line.DurationDays = null;
            line.LabTest = null; line.RadiologyTest = null; line.Medicine = null;
            line.Description = line.Dose = line.Route = line.Frequency = line.ScheduleTimes = line.Instructions = "";
            line.IsPrn = false;
            line.OrderType = type;
            line.Priority = ClinicalStore.OneOf(input.Priority, "Priority", "Routine", "Urgent", "STAT");
            line.IsPreselected = input.IsPreselected;
            line.Advice = ClinicalStore.Optional(input.Advice, "The advice", 500);
            var others = version.Lines.Where(l => l != line).ToList();
            switch (type)
            {
                case ClinicalOrder.Laboratory:
                    line.LabTest = await _db.LabTests.FirstOrDefaultAsync(t => t.Id == input.LabTestId && t.IsActive) ?? throw new ClinicalException("Choose a laboratory test.");
                    line.LabTestId = line.LabTest.Id;
                    if (others.Any(l => l.LabTestId == line.LabTestId)) throw new ClinicalException($"{line.LabTest.TestName} is already in this set.");
                    break;
                case ClinicalOrder.Imaging:
                    line.RadiologyTest = await _db.RadiologyTests.FirstOrDefaultAsync(t => t.Id == input.RadiologyTestId && t.IsActive) ?? throw new ClinicalException("Choose an imaging examination.");
                    line.RadiologyTestId = line.RadiologyTest.Id;
                    if (others.Any(l => l.RadiologyTestId == line.RadiologyTestId)) throw new ClinicalException($"{line.RadiologyTest.TestName} is already in this set.");
                    break;
                case ClinicalOrder.Procedure:
                    line.Description = ClinicalStore.Required(input.Description, "The procedure", 300);
                    break;
                default:
                    var hospital = version.OrderSet.HospitalId;
                    line.Medicine = await _db.Medicines.FirstOrDefaultAsync(m => m.Id == input.MedicineId && m.IsActive && (hospital == null || m.HospitalId == null || m.HospitalId == hospital)) ?? throw new ClinicalException("Choose a medicine from the pharmacy list.");
                    line.MedicineId = line.Medicine.Id;
                    line.Dose = ClinicalStore.Optional(input.Dose, "The dose", 100);
                    line.Route = ClinicalStore.OneOf(input.Route, "Route", MedicationOrder.Routes);
                    line.IsPrn = input.IsPrn;
                    line.Frequency = ClinicalStore.Required(input.IsPrn && string.IsNullOrWhiteSpace(input.Frequency) ? "As needed" : input.Frequency, "How often it is given", 60);
                    line.ScheduleTimes = input.IsPrn ? "" : OrderService.NormaliseTimes(input.ScheduleTimes);
                    if (!input.IsPrn && line.ScheduleTimes == "") throw new ClinicalException("Enter the times the medicine is given, or tick \"As needed\".");
                    if (input.DurationDays is < 1 or > 365) throw new ClinicalException("The number of days must be between 1 and 365, or empty.");
                    line.DurationDays = input.DurationDays;
                    line.Instructions = ClinicalStore.Optional(input.Instructions, "The instructions", 500);
                    break;
            }
            if (input.Id == 0) version.Lines.Add(line);
            AddWriter(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}, line {(input.Id == 0 ? "added" : "changed")}: {NameOf(line)} {DetailsOf(line)}".Trim());
        }

        public async Task RemoveLineAsync(int versionId, int lineId)
        {
            var version = await DraftAsync(versionId);
            var line = version.Lines.FirstOrDefault(l => l.Id == lineId) ?? throw new ClinicalException("The line was not found.");
            _db.OrderSetLines.Remove(line);
            AddWriter(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}, line removed: {NameOf(line)}");
        }

        public async Task MoveUpAsync(int versionId, int lineId)
        {
            var version = await DraftAsync(versionId);
            var lines = version.Lines.OrderBy(l => l.Position).ToList();
            var at = lines.FindIndex(l => l.Id == lineId);
            if (at < 0) throw new ClinicalException("The line was not found.");
            if (at == 0) return;
            (lines[at].Position, lines[at - 1].Position) = (lines[at - 1].Position, lines[at].Position);
            AddWriter(version);
            await _db.SaveChangesAsync();
        }

        // ── Approval ─────────────────────────────────────────────
        private static void RequireComplete(OrderSetVersion v)
        {
            if (v.Lines.Count == 0) throw new ClinicalException("The set has no lines.");
            if (v.Lines.FirstOrDefault(l => BlockedBecause(l) != "") is { } gone) throw new ClinicalException($"{NameOf(gone)}: {BlockedBecause(gone)} Change or remove the line.");
        }

        public async Task SubmitAsync(int versionId)
        {
            var version = await DraftAsync(versionId);
            RequireComplete(version);
            AddWriter(version);
            version.Status = OrderSetVersion.Waiting;
            version.SubmittedBy = User.Name;
            version.SubmittedAt = DateTime.Now;
            version.DecisionNote = "";
            await _db.SaveChangesAsync();
            await _store.AuditAsync("SUBMIT", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}: {version.Name}");
            await _store.NotifyRolesAsync("Order set awaiting approval", $"The order set \"{version.Name}\" needs the approval of a doctor who did not write it.", "Clinical", "OrderSet", version.OrderSetId, ClinicalRoles.Doctor);
        }

        /// <param name="seen">When the version the doctor read was sent for approval; it may have been changed since.</param>
        public async Task ApproveAsync(int versionId, long seen, DateTime? reviewOn, string? note)
        {
            User.RequireDoctor("approve an order set");
            var version = await VersionAsync(versionId);
            if (version.Status != OrderSetVersion.Waiting) throw new ClinicalException("This version is not waiting for an approval.");
            if (Wrote(version)) throw new ClinicalException("A doctor who did not write on this version must approve it.");
            if (version.SubmittedAt?.Ticks != seen) throw new ClinicalException("The set was changed while you were reading. Read it again.");
            RequireComplete(version);
            if (reviewOn == null || reviewOn <= DateTime.Today || reviewOn > DateTime.Today.AddYears(3)) throw new ClinicalException("Enter the date of the next review, within three years.");
            await RequireFreeNameAsync(version.Name, version.OrderSetId);
            version.DecisionNote = ClinicalStore.Required(note, "What you checked", 1000);
            await _store.InTransactionAsync(async () =>
            {
                // The earlier version leaves first: the database allows one approved version of a set.
                foreach (var old in await _db.OrderSetVersions.Where(v => v.OrderSetId == version.OrderSetId && v.Status == OrderSetVersion.Approved).ToListAsync()) old.Status = OrderSetVersion.Replaced;
                await _db.SaveChangesAsync();
                version.Status = OrderSetVersion.Approved;
                version.ReviewOn = reviewOn.Value.Date;
                Decided(version);
                version.OrderSet.Name = version.Name;
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("APPROVE", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}: {version.Name}. {version.DecisionNote}. Review {version.ReviewOn:dd-MMM-yyyy}");
            await TellWritersAsync(version, "Order set approved", $"The order set \"{version.Name}\" was approved and can be used.");
        }

        private void Decided(OrderSetVersion v)
        {
            v.DecidedBy = User.Name;
            v.DecidedByUserId = User.Id;
            v.DecidedAt = DateTime.Now;
        }

        private async Task TellWritersAsync(OrderSetVersion v, string title, string text)
        {
            foreach (var id in v.WriterIds.Split(';', StringSplitOptions.RemoveEmptyEntries).Where(id => id != User.Id))
                await _store.NotifyUserAsync(id, title, text, "Clinical", "OrderSet", v.OrderSetId);
        }

        /// <summary>Back to a draft: by the approving doctor with a reason, or by a writer who wants to change something.</summary>
        public async Task SendBackAsync(int versionId, string? note)
        {
            User.RequireDoctor("send an order set back");
            var version = await VersionAsync(versionId);
            if (version.Status != OrderSetVersion.Waiting) throw new ClinicalException("This version is not waiting for an approval.");
            version.DecisionNote = ClinicalStore.Required(note, "A reason", 1000);
            version.Status = OrderSetVersion.Draft;
            Decided(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("SEND BACK", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}: {version.DecisionNote}");
            await TellWritersAsync(version, "Order set sent back", $"The order set \"{version.Name}\" was sent back. Open it to read the reason.");
        }

        public async Task WithdrawAsync(int versionId, string? reason)
        {
            User.RequireDoctor("withdraw a draft");
            var version = await VersionAsync(versionId);
            if (version.Status is not (OrderSetVersion.Draft or OrderSetVersion.Waiting)) throw new ClinicalException("Only a version that is not approved can be withdrawn. Switch the set off instead.");
            version.DecisionNote = ClinicalStore.Required(reason, "A reason", 1000);
            version.Status = OrderSetVersion.Withdrawn;
            Decided(version);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("WITHDRAW", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber}: {version.DecisionNote}");
        }

        public async Task SwitchAsync(int setId, bool on, string? reason)
        {
            if (on) User.RequireDoctor("switch an order set on");
            else if (!User.IsDoctor && !User.IsManager) throw new ClinicalException("Only a doctor or an administrator can switch an order set off.");
            var set = await _db.OrderSets.FindAsync(setId) ?? throw new ClinicalException("The order set was not found.");
            if (set.IsActive == on) throw new ClinicalException(on ? "The set is already switched on." : "The set is already switched off.");
            set.SwitchReason = ClinicalStore.Required(reason, "A reason", 500);
            set.IsActive = on;
            set.SwitchedBy = User.Name;
            set.SwitchedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(on ? "SWITCH_ON" : "SWITCH_OFF", "OrderSet", setId, $"{set.Name}. {set.SwitchReason}");
        }

        /// <summary>Tells the authors and the approving doctor once that the review of a set in use is due.</summary>
        public async Task<int> RemindAsync()
        {
            var due = await _db.OrderSetVersions.IgnoreQueryFilters().Where(v => v.Status == OrderSetVersion.Approved && v.OrderSet.IsActive && v.ReviewOn < DateTime.Today && v.ReviewNoticeAt == null).Take(100).ToListAsync();
            foreach (var v in due)
            {
                v.ReviewNoticeAt = DateTime.Now;
                await _db.SaveChangesAsync();
                foreach (var id in (v.WriterIds + v.DecidedByUserId).Split(';', StringSplitOptions.RemoveEmptyEntries).Distinct())
                    await _store.NotifyUserAsync(id, "Review of an order set is due", $"The order set \"{v.Name}\" should have been reviewed by {v.ReviewOn:dd-MMM-yyyy}.", "Clinical", "OrderSet", v.OrderSetId);
            }
            return due.Count;
        }

        // ── Placing ──────────────────────────────────────────────
        private async Task<OrderSetVersion> UsableAsync(int versionId)
        {
            User.RequireClinician();
            var version = await VersionAsync(versionId);
            if (!version.OrderSet.IsActive) throw new ClinicalException("This order set is switched off.");
            if (version.Status == OrderSetVersion.Replaced) throw new ClinicalException("There is a newer version of this order set. Open the set again.");
            if (version.Status != OrderSetVersion.Approved) throw new ClinicalException("This order set is not approved.");
            return version;
        }

        private static OrderRequest Request(SetPlacement p, OrderSetLine l, SetLineInput input)
        {
            var start = p.StartAt ?? DateTime.Now;
            return new OrderRequest
            {
                PatientId = p.PatientId, EncounterType = p.EncounterType, EncounterId = p.EncounterId, OrderType = l.OrderType, Priority = input.Priority, ClinicalReason = p.ClinicalReason,
                LabTestId = l.LabTestId, RadiologyTestId = l.RadiologyTestId, Description = l.Description, MedicineId = l.MedicineId, Dose = input.Dose, Route = l.Route, Frequency = input.Frequency,
                ScheduleTimes = input.ScheduleTimes, IsPrn = l.IsPrn, StartAt = start, EndAt = l.DurationDays == null ? null : start.AddDays(l.DurationDays.Value), Instructions = l.Instructions
            };
        }

        /// <summary>The page for one patient: the lines of the set with what the checks say before anything is ordered. A line that
        /// is ordered already or needs a decision is not ticked.</summary>
        public async Task<(OrderSetVersion Version, SetPlacement Form, Dictionary<int, LineState> States)> OpenAsync(int versionId, int patientId, string? encounterType, int? encounterId)
        {
            var version = await UsableAsync(versionId);
            await _chart.RequireAccessAsync(patientId);
            encounterType = ClinicalStore.OneOf(encounterType, "Encounter", EncounterTypes.All);
            var form = new SetPlacement { VersionId = versionId, PatientId = patientId, EncounterType = encounterType, EncounterId = encounterId, StartAt = DateTime.Now, FormKey = Guid.NewGuid() };
            var states = new Dictionary<int, LineState>();
            var chosen = new List<MedicationOrder>();
            foreach (var l in version.Lines.OrderBy(l => l.Position))
            {
                var state = states[l.Id] = new LineState { Blocked = BlockedBecause(l) };
                if (state.Blocked == "" && l.OrderType is ClinicalOrder.Laboratory or ClinicalOrder.Imaging && await _orders.OpenTwinAsync(patientId, l.OrderType, l.LabTestId, l.RadiologyTestId) is { } twin)
                    state.Blocked = $"Already ordered and not finished (order {twin}).";
                MedicationOrder? medicine = null;
                if (state.Blocked == "" && l.Medicine != null)
                {
                    medicine = OrderService.Named(l.Medicine);
                    (medicine.Dose, medicine.Route, medicine.Frequency, medicine.ScheduleTimes, medicine.IsPrn) = (l.Dose, l.Route, l.Frequency, l.ScheduleTimes, l.IsPrn);
                    state.Findings = await _support.CheckMedicineAsync(patientId, medicine.MedicineName, medicine.GenericName, null, l.MedicineId, chosen);
                    state.Findings.AddRange(await _support.CheckDoseAsync(patientId, medicine, chosen));
                }
                var take = l.IsPreselected && state.Blocked == "" && !state.NeedsReason;
                if (take && medicine != null) chosen.Add(medicine);
                form.Lines.Add(new SetLineInput { LineId = l.Id, Take = take, Priority = l.Priority, Dose = l.Dose, Frequency = l.Frequency, ScheduleTimes = l.ScheduleTimes.Replace(",", ", ") });
            }
            return (version, form, states);
        }

        public async Task<OrderSetUse> PlaceAsync(SetPlacement form)
        {
            var version = await UsableAsync(form.VersionId);
            await _chart.RequireAccessAsync(form.PatientId);
            if (form.FormKey == Guid.Empty) throw new ClinicalException("Open the order set again.");
            if (await _db.OrderSetUses.FirstOrDefaultAsync(u => u.FormKey == form.FormKey) is { } done)
                return done.PatientId == form.PatientId && done.OrderSetVersionId == form.VersionId ? done : throw new ClinicalException("Open the order set again.");
            var encounterType = ClinicalStore.OneOf(form.EncounterType, "Encounter", EncounterTypes.All);
            var states = version.Lines.ToDictionary(l => l.Id, l => new LineState { Blocked = BlockedBecause(l) });
            if (string.IsNullOrWhiteSpace(form.ClinicalReason) || form.ClinicalReason.Trim().Length > 1000) throw new SetNotPlacedException("Enter the reason for the orders (at most 1000 characters).", states);
            if (form.StartAt > DateTime.Today.AddYears(1)) throw new SetNotPlacedException("The start must be within one year.", states);
            var inputs = (form.Lines ?? new()).Where(i => i != null && states.ContainsKey(i.LineId)).GroupBy(i => i.LineId).ToDictionary(g => g.Key, g => g.First());
            var ready = new List<(OrderSetLine Line, OrderService.Prepared Order, string Changes)>();
            var unseen = false;
            foreach (var l in version.Lines.OrderBy(l => l.Position))
            {
                if (!inputs.TryGetValue(l.Id, out var input) || !input.Take) continue;
                var state = states[l.Id];
                try
                {
                    if (state.Blocked != "") throw new ClinicalException(state.Blocked);
                    var order = await _orders.BuildAsync(Request(form, l, input));
                    await _orders.CheckAsync(order, ready.Where(r => r.Order.Medication != null).Select(r => r.Order.Medication!).ToList());
                    state.Findings = order.Findings;
                    var seen = (input.Seen ?? "").Split(',');
                    if (order.Findings.Any(f => !seen.Contains(LineState.Key(f)))) unseen = true;
                    ready.Add((l, order, Changes(l, order)));
                    if (state.NeedsReason && string.IsNullOrWhiteSpace(input.OverrideReason)) state.Problem = User.IsDoctor ? "An alert needs your decision: leave the line out, or enter a reason to continue." : "Only a doctor can continue in spite of this alert. Leave the line out.";
                    else _orders.Decide(order, input.OverrideReason);
                }
                catch (ClinicalException ex) when (ex is not ChartRestrictedException)
                {
                    state.Problem = ex.Message;
                }
            }
            if (states.Values.Any(s => s.Problem != "")) throw new SetNotPlacedException("Nothing was ordered yet. Correct the marked lines, or leave them out.", states);
            if (ready.Count == 0) throw new SetNotPlacedException("Choose at least one line.", states);
            if (unseen) throw new SetNotPlacedException("Nothing was ordered yet. There are notes about your choice that you have not seen. Read them and place the orders again.", states);

            var use = new OrderSetUse
            {
                OrderSetVersionId = version.Id, PatientId = form.PatientId, EncounterType = encounterType, EncounterId = form.EncounterId, ClinicalReason = form.ClinicalReason.Trim(),
                PlacedByUserId = User.Id, PlacedBy = User.Name, FormKey = form.FormKey
            };
            try
            {
                await _store.InTransactionAsync(async () =>
                {
                    foreach (var r in ready) await _orders.SaveAsync(r.Order);
                    foreach (var l in version.Lines.OrderBy(l => l.Position))
                    {
                        var r = ready.FirstOrDefault(x => x.Line == l);
                        use.Lines.Add(new OrderSetUseLine { OrderSetLineId = l.Id, ClinicalOrderId = r.Order?.Order.Id, Changes = r.Changes ?? "" });
                    }
                    _db.OrderSetUses.Add(use);
                    await _db.SaveChangesAsync();
                });
            }
            catch (DbUpdateException)
            {
                // The same page was sent twice at the same moment; everything of the second one was taken back.
                _db.ChangeTracker.Clear();
                return await _db.OrderSetUses.FirstOrDefaultAsync(u => u.FormKey == form.FormKey) ?? throw new ClinicalException("The orders could not be saved. Nothing was ordered. Open the set again.");
            }
            foreach (var r in ready) await _orders.AuditPlacedAsync(r.Order);
            var left = version.Lines.Where(l => ready.All(r => r.Line != l)).Select(NameOf).ToList();
            await _store.AuditAsync("PLACE", "OrderSet", version.OrderSetId, $"Version {version.VersionNumber} for patient {form.PatientId}: {ready.Count} orders{(left.Count == 0 ? "" : ", left out: " + string.Join(", ", left))}");
            if (!User.IsDoctor) await _store.NotifyCareTeamAsync(form.PatientId, "Orders awaiting authorisation", $"{ready.Count} orders of an order set need a doctor's authorisation.", "Clinical", "OrderSetUse", use.Id);
            return use;
        }

        private static string Changes(OrderSetLine l, OrderService.Prepared p)
        {
            var parts = new List<string>();
            void Compare(string what, string set, string now) { if (!set.Equals(now, StringComparison.OrdinalIgnoreCase)) parts.Add(set == "" ? $"{what}: {now}" : $"{what}: {now} instead of {set}"); }
            Compare("Priority", l.Priority, p.Order.Priority);
            if (p.Medication is { } m)
            {
                Compare("Dose", l.Dose, m.Dose);
                Compare("How often", l.Frequency, m.Frequency);
                Compare("Times", l.ScheduleTimes, m.ScheduleTimes);
            }
            return ClinicalStore.Cut(string.Join("; ", parts), 1000);
        }

        /// <summary>Authorises the waiting orders of one placement. Each order is checked again; what cannot be authorised is reported and stays waiting.</summary>
        public async Task<(int Done, List<string> Problems)> AuthoriseAsync(int useId)
        {
            User.RequireDoctor("authorise orders");
            var use = await _db.OrderSetUses.AsNoTracking().FirstOrDefaultAsync(u => u.Id == useId) ?? throw new ClinicalException("The orders were not found.");
            await _chart.RequireAccessAsync(use.PatientId);
            var waiting = await _db.OrderSetUseLines.AsNoTracking().Where(l => l.OrderSetUseId == useId && l.ClinicalOrder != null && l.ClinicalOrder.Status == ClinicalOrder.AwaitingAuthorisation)
                .OrderBy(l => l.OrderSetLine.Position).Select(l => new { l.ClinicalOrder!.Id, l.ClinicalOrder.Description }).ToListAsync();
            if (waiting.Count == 0) throw new ClinicalException("No order of this set is waiting for authorisation.");
            var problems = new List<string>();
            foreach (var order in waiting)
            {
                try { await _orders.AuthoriseAsync(order.Id, tell: false); }
                catch (ClinicalException ex)
                {
                    _db.ChangeTracker.Clear();
                    problems.Add($"{order.Description}: {ex.Message}");
                }
            }
            var done = waiting.Count - problems.Count;
            if (done > 0) await _store.NotifyUserAsync(use.PlacedByUserId, "Orders authorised", $"{done} orders of an order set were authorised.", "Clinical", "OrderSetUse", use.Id);
            return (done, problems);
        }

        private async Task SaveOnceAsync()
        {
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                throw new ClinicalException("Someone else has just changed this order set. Reload the page.");
            }
        }
    }
}
