using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Blood bank safety. A bag leaves the blood bank only when it fits the tested blood group of the patient, is not
// expired and, for red cells and whole blood, was cross-matched. The bedside check needs two people.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>ABO and Rh D compatibility. The strict form of the common rules; the hospital's transfusion lead approves their use.</summary>
    public static class BloodRules
    {
        public static readonly string[] Groups = { "O-", "O+", "A-", "A+", "B-", "B+", "AB-", "AB+" };

        /// <summary>May a patient with this group receive this bag? A patient without a tested group may only receive what suits everybody.</summary>
        public static bool Suits(string component, string bagGroup, string? patientGroup)
        {
            if (!Groups.Contains(bagGroup)) return false;
            if (string.IsNullOrEmpty(patientGroup)) return Groups.All(g => Suits(component, bagGroup, g));
            if (!Groups.Contains(patientGroup)) return false;
            bool Has(string group, char antigen) => group.Contains(antigen);
            // Cells: the bag brings no antigen that the patient lacks. Plasma: the patient has no antigen that the plasma acts against.
            var cells = "AB".All(x => !Has(bagGroup, x) || Has(patientGroup, x));
            var plasma = "AB".All(x => Has(bagGroup, x) || !Has(patientGroup, x));
            var rhesus = bagGroup.EndsWith('-') || patientGroup.EndsWith('+');
            return component switch
            {
                BloodUnit.RedCells => cells && rhesus,
                BloodUnit.WholeBlood => cells && plasma && rhesus,
                BloodUnit.Platelets => plasma && rhesus,
                BloodUnit.Plasma or BloodUnit.Cryoprecipitate => plasma,
                _ => false
            };
        }

        public static bool NeedsCrossMatch(string component) => component is BloodUnit.RedCells or BloodUnit.WholeBlood;
    }

    public class BloodSafetyService
    {
        /// <summary>People of the laboratory: blood groups and cross-matches.</summary>
        public const string Laboratory = "LabTechnician,Pathologist";
        /// <summary>People who keep the bags.</summary>
        public const string Keepers = "SuperAdmin,Admin,Staff,LabTechnician,Pathologist";
        public const string Everyone = "Admin,SuperAdmin,Staff,Doctor,Nurse,LabTechnician,Pathologist";
        private const decimal PricePerUnit = 1500m;

        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private ApplicationDbContext Db => _store.Db;
        private ClinicalUser User => _store.User;

        public BloodSafetyService(ClinicalStore store, ChartService chart) { _store = store; _chart = chart; }

        private void RequireLaboratory() { if (!Laboratory.Split(',').Any(User.IsInRole)) throw new ClinicalException("Only the laboratory can do this."); }
        private void RequireKeeper() { if (!Keepers.Split(',').Any(User.IsInRole)) throw new ClinicalException("Only the blood bank can do this."); }

        // ── Bags ──
        public async Task<BloodUnit> AddUnitAsync(BloodUnit input, bool alreadyCounted)
        {
            RequireKeeper();
            var number = ClinicalStore.Required(input.BagNumber, "Bag number", 50).ToUpperInvariant();
            var component = ClinicalStore.OneOf(input.Component, "Component", BloodUnit.Components);
            var group = ClinicalStore.OneOf(input.BloodGroup, "Blood group", BloodRules.Groups);
            if (input.ExpiresOn.Date < DateTime.Today) throw new ClinicalException("This bag has expired and cannot be added.");
            if (input.VolumeMl is <= 0 or > 1000) throw new ClinicalException("The volume must be between 1 and 1000 ml.");
            var hospitalId = await Db.HospitalForNewRecordsAsync();
            if (await Db.BloodUnits.IgnoreQueryFilters().AnyAsync(u => u.HospitalId == hospitalId && u.BagNumber == number && u.Component == component))
                throw new ClinicalException($"Bag {number} ({component}) is in the list already.");

            var stock = await StockAsync(hospitalId, group);
            if (alreadyCounted)
            {
                if (stock.UnitsAvailable <= await BagsOnHandAsync(hospitalId, group)) throw new ClinicalException($"Every counted unit of {group} has its bag already. Clear the tick to add this bag as a new unit.");
            }
            else stock.UnitsAvailable++;
            stock.LastUpdatedDate = DateTime.Now;
            var unit = new BloodUnit
            {
                HospitalId = hospitalId, BagNumber = number, Component = component, BloodGroup = group, VolumeMl = input.VolumeMl, ExpiresOn = input.ExpiresOn.Date,
                Source = ClinicalStore.Cut(input.Source, 200), ReceivedBy = User.Name
            };
            Db.BloodUnits.Add(unit);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "BloodUnit", unit.Id, $"Bag {number}, {component}, {group}, use by {unit.ExpiresOn:yyyy-MM-dd}");
            return unit;
        }

        public async Task DiscardUnitAsync(int id, string? reason)
        {
            RequireKeeper();
            var text = ClinicalStore.Required(reason, "Reason", 500);
            var unit = await UnitAsync(id);
            if (unit.Status is not (BloodUnit.Available or BloodUnit.Reserved)) throw new ClinicalException($"This bag is \"{unit.Status}\" and cannot be discarded here.");
            await _store.InTransactionAsync(async () =>
            {
                var stock = await StockAsync(unit.HospitalId, unit.BloodGroup);
                if (unit.Status == BloodUnit.Reserved) { stock.UnitsReserved = Math.Max(0, stock.UnitsReserved - 1); await EndCrossMatchesAsync(unit.Id); }
                stock.UnitsAvailable = Math.Max(0, stock.UnitsAvailable - 1);
                stock.LastUpdatedDate = DateTime.Now;
                Discard(unit, text);
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync("DISCARD", "BloodUnit", unit.Id, $"Bag {unit.BagNumber}: {text}");
        }

        private void Discard(BloodUnit unit, string reason)
        {
            unit.Status = BloodUnit.Discarded; unit.ReservedForPatientId = null;
            unit.DiscardReason = reason; unit.DiscardedBy = User.Name; unit.DiscardedAt = DateTime.Now;
        }

        // ── Blood group of the patient ──
        /// <summary>The group that counts: tested and confirmed, the latest one. Null when there is none.</summary>
        public Task<BloodGroupTest?> ConfirmedGroupAsync(int patientId) =>
            Db.BloodGroupTests.AsNoTracking().Where(t => t.PatientId == patientId && t.Status == BloodGroupTest.Confirmed).OrderByDescending(t => t.ConfirmedAt).FirstOrDefaultAsync();

        public async Task<BloodGroupTest> AddGroupTestAsync(int patientId, string? sampleNumber, string? group, string? antibodyScreen)
        {
            RequireLaboratory();
            await RequirePatientAsync(patientId);
            var test = new BloodGroupTest
            {
                PatientId = patientId, SampleNumber = ClinicalStore.Required(sampleNumber, "Sample number", 50), BloodGroup = ClinicalStore.OneOf(group, "Blood group", BloodRules.Groups),
                AntibodyScreen = ClinicalStore.OneOf(antibodyScreen, "Antibody screen", "Negative", "Positive", "Not tested"), TestedByUserId = User.Id, TestedBy = User.Name
            };
            Db.BloodGroupTests.Add(test);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "BloodGroupTest", test.Id, $"Patient {patientId}, sample {test.SampleNumber}, {test.BloodGroup}, awaiting confirmation");
            return test;
        }

        /// <summary>The second person enters what they found themselves. Returns false when the two results, or an earlier confirmed one, differ.</summary>
        public async Task<bool> ConfirmGroupTestAsync(int id, string? group)
        {
            RequireLaboratory();
            var own = ClinicalStore.OneOf(group, "Blood group", BloodRules.Groups);
            var test = await Db.BloodGroupTests.Include(t => t.Patient).FirstOrDefaultAsync(t => t.Id == id) ?? throw new ClinicalException("The test was not found.");
            if (test.Status != BloodGroupTest.Waiting) throw new ClinicalException($"This test is \"{test.Status}\" already.");
            if (test.TestedByUserId == User.Id) throw new ClinicalException("A second person must confirm the blood group.");
            var earlier = await ConfirmedGroupAsync(test.PatientId);
            var agrees = own == test.BloodGroup && (earlier == null || earlier.BloodGroup == own);
            test.SecondBloodGroup = own; test.ConfirmedBy = User.Name; test.ConfirmedAt = DateTime.Now;
            test.Status = agrees ? BloodGroupTest.Confirmed : BloodGroupTest.Different;
            var before = test.Patient.BloodGroup;
            if (agrees) test.Patient.BloodGroup = own;
            await Db.SaveChangesAsync();
            await _store.AuditAsync(agrees ? "CONFIRM" : "DIFFERENT", "BloodGroupTest", test.Id, agrees ? $"{own}; registered before: {(string.IsNullOrEmpty(before) ? "none" : before)}" : $"First {test.BloodGroup}, second {own}, earlier {earlier?.BloodGroup ?? "none"}");
            if (!agrees) await _store.NotifyRolesAsync("Blood group results differ", "Two blood group results of a patient do not agree. No blood may be given by group until this is settled.", "Clinical", "BloodGroupTest", test.Id, "Pathologist", "LabTechnician");
            return agrees;
        }

        public async Task WithdrawGroupTestAsync(int id, string? reason)
        {
            if (!User.IsInRole("Pathologist")) throw new ClinicalException("Only a pathologist can withdraw a blood group.");
            var text = ClinicalStore.Required(reason, "Reason", 500);
            var test = await Db.BloodGroupTests.FirstOrDefaultAsync(t => t.Id == id) ?? throw new ClinicalException("The test was not found.");
            if (test.Status == BloodGroupTest.Withdrawn) throw new ClinicalException("This test is withdrawn already.");
            var counted = test.Status == BloodGroupTest.Confirmed;
            test.Status = BloodGroupTest.Withdrawn; test.WithdrawnReason = text; test.WithdrawnBy = User.Name;
            await _store.InTransactionAsync(async () =>
            {
                await Db.SaveChangesAsync();
                // Bags were chosen for the group that no longer counts.
                if (counted) foreach (var unit in await Db.BloodUnits.IgnoreQueryFilters().Where(u => u.ReservedForPatientId == test.PatientId && u.Status == BloodUnit.Reserved).ToListAsync()) await ReleaseAsync(unit);
            });
            await _store.AuditAsync("WITHDRAW", "BloodGroupTest", test.Id, text);
        }

        /// <summary>Two results that differ and are not settled: the group cannot be trusted.</summary>
        private Task<bool> GroupInDoubtAsync(int patientId) => Db.BloodGroupTests.AnyAsync(t => t.PatientId == patientId && t.Status == BloodGroupTest.Different);

        // ── Cross-match ──
        public async Task<BloodCrossMatch> CrossMatchAsync(int patientId, int unitId, string? sampleNumber, DateTime sampleTakenAt, string? result)
        {
            RequireLaboratory();
            await RequirePatientAsync(patientId);
            var sample = ClinicalStore.Required(sampleNumber, "Sample number", 50);
            var outcome = ClinicalStore.OneOf(result, "Result", BloodCrossMatch.Compatible, BloodCrossMatch.Incompatible);
            if (sampleTakenAt > DateTime.Now.AddMinutes(5)) throw new ClinicalException("The sample cannot be from the future.");
            var validUntil = sampleTakenAt.AddHours(await _store.IntSettingAsync("BloodBank:CrossMatchHours", 72));
            if (validUntil <= DateTime.Now) throw new ClinicalException("This sample is too old for a cross-match. Take a new sample.");
            await ReleaseExpiredAsync();
            var unit = await UnitAsync(unitId);
            if (!BloodRules.NeedsCrossMatch(unit.Component)) throw new ClinicalException($"{unit.Component} does not need a cross-match.");
            if (unit.Status == BloodUnit.Reserved && unit.ReservedForPatientId != patientId) throw new ClinicalException("This bag is kept for another patient.");
            if (unit.Status is not (BloodUnit.Available or BloodUnit.Reserved)) throw new ClinicalException($"This bag is \"{unit.Status}\".");
            RequireNotExpired(unit);
            var group = await RequireGroupAsync(patientId);
            if (!BloodRules.Suits(unit.Component, unit.BloodGroup, group)) throw new ClinicalException($"A bag of group {unit.BloodGroup} ({unit.Component}) does not suit a patient of group {group}.");

            var match = new BloodCrossMatch
            {
                HospitalId = unit.HospitalId, PatientId = patientId, BloodUnitId = unit.Id, SampleNumber = sample, SampleTakenAt = sampleTakenAt,
                Result = outcome, TestedBy = User.Name, ValidUntil = validUntil
            };
            await _store.InTransactionAsync(async () =>
            {
                if (outcome == BloodCrossMatch.Incompatible && unit.Status == BloodUnit.Reserved) await ReleaseAsync(unit);
                if (outcome == BloodCrossMatch.Compatible && unit.Status == BloodUnit.Available)
                {
                    unit.Status = BloodUnit.Reserved; unit.ReservedForPatientId = patientId;
                    (await StockAsync(unit.HospitalId, unit.BloodGroup)).UnitsReserved++;
                }
                Db.BloodCrossMatches.Add(match);
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync("CREATE", "BloodCrossMatch", match.Id, $"Patient {patientId}, bag {unit.BagNumber}, {outcome}, valid until {validUntil:yyyy-MM-dd HH:mm}");
            return match;
        }

        public async Task ReleaseReservationAsync(int unitId)
        {
            RequireKeeper();
            var unit = await UnitAsync(unitId);
            if (unit.Status != BloodUnit.Reserved) throw new ClinicalException("This bag is not kept for a patient.");
            await _store.InTransactionAsync(() => ReleaseAsync(unit));
            await _store.AuditAsync("RELEASE", "BloodUnit", unit.Id, $"Bag {unit.BagNumber} is free again");
        }

        /// <summary>Bags whose cross-match has run out go back to the free stock.</summary>
        public async Task ReleaseExpiredAsync()
        {
            var now = DateTime.Now;
            var over = await Db.BloodUnits.Where(u => u.Status == BloodUnit.Reserved
                && !Db.BloodCrossMatches.Any(m => m.BloodUnitId == u.Id && m.PatientId == u.ReservedForPatientId && m.Result == BloodCrossMatch.Compatible && m.ReleasedAt == null && m.ValidUntil > now)).ToListAsync();
            if (over.Count > 0) await _store.InTransactionAsync(async () => { foreach (var unit in over) await ReleaseAsync(unit); });
        }

        private async Task ReleaseAsync(BloodUnit unit)
        {
            unit.Status = BloodUnit.Available; unit.ReservedForPatientId = null;
            var stock = await StockAsync(unit.HospitalId, unit.BloodGroup);
            stock.UnitsReserved = Math.Max(0, stock.UnitsReserved - 1);
            await EndCrossMatchesAsync(unit.Id);
            await Db.SaveChangesAsync();
        }

        private async Task EndCrossMatchesAsync(int unitId)
        {
            foreach (var m in await Db.BloodCrossMatches.IgnoreQueryFilters().Where(m => m.BloodUnitId == unitId && m.ReleasedAt == null).ToListAsync()) m.ReleasedAt = DateTime.Now;
        }

        // ── Issue ──
        /// <summary>Why this bag may not be given to this patient, or null when it may.</summary>
        public async Task<string?> RefusalAsync(BloodUnit unit, int patientId, bool emergency)
        {
            if (unit.Status == BloodUnit.Reserved && unit.ReservedForPatientId != patientId) return "is kept for another patient";
            if (unit.Status is not (BloodUnit.Available or BloodUnit.Reserved)) return $"is \"{unit.Status}\"";
            if (unit.ExpiresOn.Date < DateTime.Today) return $"has expired on {unit.ExpiresOn:dd-MMM-yyyy}";
            var doubt = await GroupInDoubtAsync(patientId);
            var group = doubt ? null : (await ConfirmedGroupAsync(patientId))?.BloodGroup;
            if (!emergency && doubt) return "cannot be given: the blood group results of the patient differ";
            if (!emergency && group == null) return "cannot be given: the blood group of the patient is not tested and confirmed";
            if (!BloodRules.Suits(unit.Component, unit.BloodGroup, group))
                return group == null ? $"has group {unit.BloodGroup}, which does not suit every patient, and the group of the patient is not confirmed" : $"has group {unit.BloodGroup}, which does not suit a patient of group {group}";
            var now = DateTime.Now;
            var last = await Db.BloodCrossMatches.AsNoTracking().Where(m => m.BloodUnitId == unit.Id && m.PatientId == patientId).OrderByDescending(m => m.Id).FirstOrDefaultAsync();
            if (last?.Result == BloodCrossMatch.Incompatible) return "was found incompatible with this patient";
            if (emergency) return null;
            if (BloodRules.NeedsCrossMatch(unit.Component) && (last == null || last.ReleasedAt != null || last.ValidUntil <= now)) return "has no valid cross-match with this patient";
            if (await Db.TransfusionReactions.IgnoreQueryFilters().AnyAsync(r => r.PatientId == patientId && r.Status == "Open")) return "cannot be given: a transfusion reaction of this patient is not investigated yet";
            return null;
        }

        /// <summary>Gives out bags and bills them. Everything or nothing.</summary>
        public async Task<List<BloodTransfusion>> IssueAsync(int patientId, IReadOnlyCollection<int> unitIds, string? requestedBy, string? notes, bool emergency, string? emergencyReason)
        {
            if (!Everyone.Split(',').Any(User.IsInRole)) throw new ClinicalException("You cannot issue blood.");
            await RequirePatientAsync(patientId);
            if (unitIds.Count == 0) throw new ClinicalException("Choose at least one bag.");
            var reason = "";
            if (emergency)
            {
                User.RequireDoctor("release blood in an emergency");
                reason = ClinicalStore.Required(emergencyReason, "Reason for the emergency release", 500);
            }
            await ReleaseExpiredAsync();
            var ids = unitIds.Distinct().ToList();
            var units = await Db.BloodUnits.Where(u => ids.Contains(u.Id)).ToListAsync();
            if (units.Count != ids.Count) throw new ClinicalException("A bag was not found. Open the page again.");
            foreach (var unit in units)
                if (await RefusalAsync(unit, patientId, emergency) is { } refusal) throw new ClinicalException($"Bag {unit.BagNumber} {refusal}.");
            if (units.Select(u => u.HospitalId).Distinct().Count() > 1) throw new ClinicalException("Choose bags of one hospital only.");

            var given = new List<BloodTransfusion>();
            await _store.InTransactionAsync(async () =>
            {
                var total = units.Count * PricePerUnit;
                var bill = new Bill
                {
                    BillNumber = await NextBillNumberAsync(), PatientId = patientId, BillDate = DateTime.Now, DueDate = DateTime.Now.AddDays(7), TotalAmount = total, PaidAmount = 0, PendingAmount = total,
                    Status = "Unpaid", BillType = "BloodBank", HospitalId = units[0].HospitalId, Notes = $"Blood issue: {units.Count} unit(s)."
                };
                Db.Bills.Add(bill);
                await Db.SaveChangesAsync();
                foreach (var part in units.GroupBy(u => u.BloodGroup))
                {
                    var bags = part.ToList();
                    Db.BillItems.Add(new BillItem
                    {
                        BillId = bill.Id, ItemName = $"Blood Issue - {part.Key}", ItemType = "BloodBank", Quantity = bags.Count, UnitPrice = PricePerUnit, TotalPrice = bags.Count * PricePerUnit,
                        Description = "Blood bank issue"
                    });
                    var issue = new BloodIssue
                    {
                        HospitalId = bags[0].HospitalId, PatientId = patientId, BloodGroup = part.Key, UnitsIssued = bags.Count, IssueDate = DateTime.Now, BillId = bill.Id,
                        RequestedBy = ClinicalStore.Cut(requestedBy, 200), Notes = ClinicalStore.Cut(notes, 1000),
                        CrossMatchStatus = emergency ? "Emergency release" : bags.Any(b => BloodRules.NeedsCrossMatch(b.Component)) ? BloodCrossMatch.Compatible : "Not Required"
                    };
                    Db.BloodIssues.Add(issue);
                    var stock = await StockAsync(bags[0].HospitalId, part.Key);
                    foreach (var bag in bags)
                    {
                        if (bag.Status == BloodUnit.Reserved) stock.UnitsReserved = Math.Max(0, stock.UnitsReserved - 1);
                        stock.UnitsAvailable = Math.Max(0, stock.UnitsAvailable - 1);
                        bag.Status = BloodUnit.Issued; bag.ReservedForPatientId = null;
                        given.Add(new BloodTransfusion { HospitalId = bag.HospitalId, PatientId = patientId, BloodUnitId = bag.Id, BloodIssue = issue, IssuedBy = User.Name, EmergencyRelease = emergency, EmergencyReason = reason });
                    }
                    stock.LastUpdatedDate = DateTime.Now;
                }
                Db.BloodTransfusions.AddRange(given);
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync(emergency ? "EMERGENCY RELEASE" : "CREATE", "BloodIssue", given[0].BloodIssueId ?? 0, $"Patient {patientId}, bags {string.Join(", ", units.Select(u => u.BagNumber))}{(emergency ? ": " + reason : "")}");
            if (emergency) await _store.NotifyRolesAsync("Blood released in an emergency", "A doctor released blood without the usual tests. The laboratory completes them now.", "Clinical", "BloodIssue", given[0].BloodIssueId ?? 0, "Pathologist", "LabTechnician");
            return given;
        }

        // ── Transfusion ──
        /// <summary>The bedside check: two people compare the bag and the patient, the numbers are read from both.</summary>
        public async Task StartAsync(int id, string? patientNumber, string? bagNumber, string? secondUserId)
        {
            User.RequireClinician();
            var t = await TransfusionAsync(id);
            await _chart.RequireAccessAsync(t.PatientId);
            if (t.Status != BloodTransfusion.Issued) throw new ClinicalException($"This transfusion is \"{t.Status}\" already.");
            if (!Same(patientNumber, t.Patient.PatientId)) throw new ClinicalException("STOP: the patient number does not belong to this bag. Do not give this blood.");
            if (!Same(bagNumber, t.BloodUnit.BagNumber)) throw new ClinicalException("STOP: the bag number is not the one issued for this patient. Do not give this blood.");
            RequireNotExpired(t.BloodUnit);
            var second = (await CheckersAsync()).FirstOrDefault(u => u.Id == secondUserId);
            if (second == null || second.Id == User.Id) throw new ClinicalException("Choose the second doctor or nurse who checked with you.");
            if (await Db.BloodTransfusions.IgnoreQueryFilters().AnyAsync(x => x.PatientId == t.PatientId && x.Id != t.Id && x.Status == BloodTransfusion.Running && x.BloodUnit.Component == t.BloodUnit.Component))
                throw new ClinicalException("Another bag of the same kind is running for this patient. End it first.");
            var open = await Db.TransfusionReactions.IgnoreQueryFilters().AnyAsync(r => r.PatientId == t.PatientId && r.Status == "Open");
            if (open && !User.IsDoctor) throw new ClinicalException("This patient had a transfusion reaction that is not investigated yet. Only a doctor can start another bag.");
            // Something may have changed since the bag was given out.
            if (!t.EmergencyRelease && (await GroupInDoubtAsync(t.PatientId) || !BloodRules.Suits(t.BloodUnit.Component, t.BloodUnit.BloodGroup, (await ConfirmedGroupAsync(t.PatientId))?.BloodGroup)))
                throw new ClinicalException("STOP: the blood group of the patient was changed or is in doubt since this bag was issued. Return the bag and ask the laboratory.");
            t.Status = BloodTransfusion.Running; t.StartedAt = DateTime.Now; t.StartedBy = User.Name; t.CheckedBy = second.UserName ?? second.Email ?? "";
            await Db.SaveChangesAsync();
            await _store.AuditAsync("START", "BloodTransfusion", t.Id, $"Bag {t.BloodUnit.BagNumber}, checked with {t.CheckedBy}");
        }

        public async Task EndAsync(int id, int? volumeMl, bool stopped, string? notes)
        {
            User.RequireClinician();
            var t = await TransfusionAsync(id);
            await _chart.RequireAccessAsync(t.PatientId);
            if (t.Status != BloodTransfusion.Running) throw new ClinicalException("This transfusion is not running.");
            if (volumeMl is null or < 0 or > 1000) throw new ClinicalException("Enter the volume given, between 0 and 1000 ml.");
            var text = stopped ? ClinicalStore.Required(notes, "Reason for stopping", 1000) : ClinicalStore.Cut(notes, 1000);
            Finish(t, stopped, volumeMl, text);
            await Db.SaveChangesAsync();
            await _store.AuditAsync(stopped ? "STOP" : "END", "BloodTransfusion", t.Id, $"{volumeMl} ml. {text}");
        }

        private void Finish(BloodTransfusion t, bool stopped, int? volumeMl, string notes)
        {
            t.Status = stopped ? BloodTransfusion.Stopped : BloodTransfusion.Completed;
            t.EndedAt = DateTime.Now; t.EndedBy = User.Name; t.VolumeGivenMl = volumeMl;
            if (notes.Length > 0) t.Notes = notes;
            t.BloodUnit.Status = BloodUnit.Transfused;
        }

        /// <summary>A bag comes back unused. It is used again only when it was kept cool the whole time.</summary>
        public async Task ReturnAsync(int id, bool keptCool, string? reason)
        {
            RequireKeeper();
            var text = ClinicalStore.Required(reason, "Reason", 500);
            var t = await TransfusionAsync(id);
            if (t.Status != BloodTransfusion.Issued) throw new ClinicalException("Only a bag that was not started can be returned.");
            var reuse = keptCool && t.BloodUnit.ExpiresOn.Date >= DateTime.Today;
            await _store.InTransactionAsync(async () =>
            {
                t.Status = BloodTransfusion.Returned; t.EndedAt = DateTime.Now; t.EndedBy = User.Name; t.Notes = text;
                await EndCrossMatchesAsync(t.BloodUnitId);
                if (reuse)
                {
                    t.BloodUnit.Status = BloodUnit.Available;
                    var stock = await StockAsync(t.BloodUnit.HospitalId, t.BloodUnit.BloodGroup);
                    stock.UnitsAvailable++; stock.LastUpdatedDate = DateTime.Now;
                }
                else Discard(t.BloodUnit, "Returned: " + ClinicalStore.Cut(text, 480));
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync("RETURN", "BloodTransfusion", t.Id, $"Bag {t.BloodUnit.BagNumber}, {(reuse ? "back in the stock" : "discarded")}: {text}");
        }

        // ── Reactions ──
        public async Task<TransfusionReaction> ReportReactionAsync(int transfusionId, string? severity, string? signs, string? action, DateTime noticedAt, int? volumeMl)
        {
            User.RequireClinician();
            var t = await TransfusionAsync(transfusionId);
            await _chart.RequireAccessAsync(t.PatientId);
            if (t.StartedAt == null) throw new ClinicalException("This transfusion was not started.");
            if (noticedAt > DateTime.Now.AddMinutes(5) || noticedAt < t.StartedAt.Value.AddMinutes(-1)) throw new ClinicalException("The time must be after the start of the transfusion and not in the future.");
            if (volumeMl is < 0 or > 1000) throw new ClinicalException("The volume must be between 0 and 1000 ml.");
            var reaction = new TransfusionReaction
            {
                HospitalId = t.HospitalId, PatientId = t.PatientId, BloodTransfusionId = t.Id, Severity = ClinicalStore.OneOf(severity, "Severity", TransfusionReaction.Severities),
                Signs = ClinicalStore.Required(signs, "Signs", 1000), ActionTaken = ClinicalStore.Required(action, "Action taken", 1000), NoticedAt = noticedAt, ReportedBy = User.Name
            };
            if (t.Status == BloodTransfusion.Running) Finish(t, true, volumeMl, "Stopped because of a reaction");
            Db.TransfusionReactions.Add(reaction);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "TransfusionReaction", reaction.Id, $"Bag {t.BloodUnit.BagNumber}, {reaction.Severity}");
            const string title = "Transfusion reaction", message = "A patient had a reaction to a transfusion. Open Blood Bank > Transfusions to read it.";
            await _store.NotifyCareTeamAsync(t.PatientId, title, message, "Clinical", "TransfusionReaction", reaction.Id);
            await _store.NotifyRolesAsync(title, message, "Clinical", "TransfusionReaction", reaction.Id, "Pathologist", "LabTechnician");
            return reaction;
        }

        public async Task CloseReactionAsync(int id, string? conclusion)
        {
            if (!User.IsDoctor && !User.IsInRole("Pathologist")) throw new ClinicalException("Only a doctor or a pathologist can close the investigation.");
            var text = ClinicalStore.Required(conclusion, "Conclusion", 2000);
            var reaction = await Db.TransfusionReactions.FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The reaction was not found.");
            if (reaction.Status != "Open") throw new ClinicalException("This investigation is closed already.");
            reaction.Status = "Closed"; reaction.Conclusion = text; reaction.ClosedBy = User.Name; reaction.ClosedAt = DateTime.Now;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CLOSE", "TransfusionReaction", reaction.Id, text);
        }

        // ── Shared ──
        /// <summary>Active doctors and nurses who can be the second person at the bedside.</summary>
        public Task<List<ApplicationUser>> CheckersAsync() =>
            Db.Users.AsNoTracking().Where(u => u.IsActive && Db.UserRoles.Any(r => r.UserId == u.Id && Db.Set<Microsoft.AspNetCore.Identity.IdentityRole>().Any(x => x.Id == r.RoleId && (x.Name == "Doctor" || x.Name == "Nurse"))))
                .OrderBy(u => u.UserName).ToListAsync();

        private static bool Same(string? typed, string wanted) => string.Equals(typed?.Trim(), wanted.Trim(), StringComparison.OrdinalIgnoreCase);
        private static void RequireNotExpired(BloodUnit unit) { if (unit.ExpiresOn.Date < DateTime.Today) throw new ClinicalException($"Bag {unit.BagNumber} has expired on {unit.ExpiresOn:dd-MMM-yyyy}."); }
        private async Task RequirePatientAsync(int id) { if (!await Db.Patients.AnyAsync(p => p.Id == id && p.IsActive)) throw new ClinicalException("Choose the patient."); }
        private async Task<string> RequireGroupAsync(int patientId)
        {
            if (await GroupInDoubtAsync(patientId)) throw new ClinicalException("The blood group results of this patient differ. A pathologist must settle this first.");
            return (await ConfirmedGroupAsync(patientId))?.BloodGroup ?? throw new ClinicalException("The blood group of this patient is not tested and confirmed yet.");
        }
        private async Task<BloodUnit> UnitAsync(int id) => await Db.BloodUnits.FirstOrDefaultAsync(u => u.Id == id) ?? throw new ClinicalException("The bag was not found.");
        private async Task<BloodTransfusion> TransfusionAsync(int id) =>
            await Db.BloodTransfusions.Include(t => t.Patient).Include(t => t.BloodUnit).FirstOrDefaultAsync(t => t.Id == id) ?? throw new ClinicalException("The transfusion was not found.");
        private Task<int> BagsOnHandAsync(int? hospitalId, string group) =>
            Db.BloodUnits.IgnoreQueryFilters().CountAsync(u => u.HospitalId == hospitalId && u.BloodGroup == group && (u.Status == BloodUnit.Available || u.Status == BloodUnit.Reserved));

        private async Task<BloodInventory> StockAsync(int? hospitalId, string group)
        {
            var stock = Db.BloodInventories.Local.FirstOrDefault(b => b.HospitalId == hospitalId && b.BloodGroup == group)
                ?? await Db.BloodInventories.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.HospitalId == hospitalId && b.BloodGroup == group);
            if (stock != null) return stock;
            stock = new BloodInventory { HospitalId = hospitalId, BloodGroup = group };
            Db.BloodInventories.Add(stock);
            return stock;
        }

        private async Task<string> NextBillNumberAsync()
        {
            var start = $"BBBILL{DateTime.Now:yyyyMMdd}";
            // Bill numbers are unique across all hospitals of the group.
            var last = await Db.Bills.IgnoreQueryFilters().Where(b => b.BillNumber.StartsWith(start)).OrderByDescending(b => b.Id).Select(b => b.BillNumber).FirstOrDefaultAsync();
            return $"{start}{(last != null && int.TryParse(last[start.Length..], out var n) ? n + 1 : 1):D4}";
        }
    }
}
