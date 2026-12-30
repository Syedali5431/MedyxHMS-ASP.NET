using System.Globalization;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Register of controlled medicines: every unit that comes in, is given or destroyed is one entry signed by two
// people, with the balance after it. At the change of shift two people count; a difference is reported and must be explained.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>One place of the overview. State: Counted, Due, Late, or empty when there is nothing to count.</summary>
    public sealed record PlaceState(ControlledPlace Place, int Medicines, int OpenDifferences, string State, DateTime PeriodStart);

    /// <summary>A register from which a dose of the medication chart can be taken.</summary>
    public sealed record DoseSource(int RegisterId, string Medicine, string Place, string Unit, decimal Balance, bool IsHere);

    /// <summary>A dose of the chart that was checked against the register and is ready to be written.</summary>
    public sealed record CheckedDose(ControlledRegister? Register, decimal Taken, decimal Discarded, Signature? Second, string NoSecondReason);

    public class ControlledMedicineService
    {
        /// <summary>Everyone who may read the registers.</summary>
        public const string Readers = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist";
        /// <summary>People who decide what is controlled and look into differences.</summary>
        public const string Supervisors = "SuperAdmin,Admin,Pharmacist";
        public const string PharmacyName = "Pharmacy";
        private const decimal Most = 100000;

        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly SecondPersonCheck _second;
        private readonly IPrescriptionService _pharmacy;
        private ApplicationDbContext Db => _store.Db;
        private ClinicalUser User => _store.User;

        public ControlledMedicineService(ClinicalStore store, ChartService chart, SecondPersonCheck second, IPrescriptionService pharmacy)
        {
            _store = store;
            _chart = chart;
            _second = second;
            _pharmacy = pharmacy;
        }

        public static string Number(decimal n) => n.ToString("0.##", CultureInfo.InvariantCulture);

        // ── Which medicines, which places ────────────────────────
        public async Task<ControlledMedicine> MarkAsync(int medicineId, string? unit, string? legalClass, decimal? counted, SecondPersonInput second)
        {
            RequireSupervisor();
            var medicine = await Db.Medicines.FirstOrDefaultAsync(m => m.Id == medicineId && m.IsActive) ?? throw new ClinicalException("Choose a medicine of the pharmacy.");
            if (await Db.ControlledMedicines.AnyAsync(c => c.MedicineId == medicineId && c.EndedAt == null)) throw new ClinicalException($"{medicine.Name} is a controlled medicine already.");
            var word = ClinicalStore.Required(unit, "The unit that is counted", 30);
            var stock = Amount(counted, "The counted stock", whole: true, zero: true);
            var hospitalId = medicine.HospitalId ?? await Db.HospitalForNewRecordsAsync();
            var signed = await SignAsync(second, hospitalId, pharmacist: true);
            var before = medicine.StockQuantity;
            var controlled = new ControlledMedicine { HospitalId = hospitalId, MedicineId = medicine.Id, Medicine = medicine, Unit = word, LegalClass = ClinicalStore.Cut(legalClass, 100), MarkedBy = User.Name };
            await _store.InTransactionAsync(async () =>
            {
                Db.ControlledMedicines.Add(controlled);
                var place = await Db.ControlledPlaces.FirstOrDefaultAsync(p => p.HospitalId == hospitalId && p.IsPharmacy);
                if (place == null)
                {
                    place = new ControlledPlace { HospitalId = hospitalId, Name = PharmacyName, IsPharmacy = true, CountEvery = ControlledPlace.EveryDay, CreatedBy = User.Name };
                    Db.ControlledPlaces.Add(place);
                }
                var register = new ControlledRegister { HospitalId = hospitalId, ControlledMedicine = controlled, ControlledPlace = place };
                Db.ControlledRegisters.Add(register);
                await Db.SaveChangesAsync();
                var note = stock == before ? "Agrees with the pharmacy stock." : $"The pharmacy stock said {before}.";
                await WriteAsync(register, new ControlledEntry { Kind = ControlledEntry.FirstCount, QuantityIn = stock, Details = note }, signed);
            });
            await _store.AuditAsync("CREATE", "ControlledMedicine", controlled.Id, $"{medicine.Name}, counted {Number(stock)} {word} (stock said {before}), with {signed.Name}");
            return controlled;
        }

        public async Task EndAsync(int id, string? reason, SecondPersonInput second)
        {
            RequireSupervisor();
            var controlled = await Db.ControlledMedicines.Include(c => c.Medicine).FirstOrDefaultAsync(c => c.Id == id && c.EndedAt == null) ?? throw new ClinicalException("This medicine is not controlled any more.");
            var text = ClinicalStore.Required(reason, "A reason", 500);
            var registers = await Db.ControlledRegisters.Include(r => r.ControlledPlace).Where(r => r.ControlledMedicineId == id).ToListAsync();
            if (registers.FirstOrDefault(r => !r.ControlledPlace.IsPharmacy && r.Balance > 0) is { } left) throw new ClinicalException($"{left.ControlledPlace.Name} still holds {Number(left.Balance)}. Send it back to the pharmacy first.");
            var ids = registers.Select(r => r.Id).ToList();
            if (await Db.ControlledCountLines.AnyAsync(l => ids.Contains(l.ControlledRegisterId) && l.Status == ControlledCountLine.Open)) throw new ClinicalException("A difference of this medicine is not settled yet.");
            var signed = await SignAsync(second, controlled.HospitalId, pharmacist: true);
            controlled.EndedAt = DateTime.Now; controlled.EndedBy = User.Name; controlled.EndReason = text;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("END", "ControlledMedicine", id, $"{controlled.Medicine.Name}: {text}, with {signed.Name}");
        }

        public async Task AddPlaceAsync(int? wardId, string? name, string? countEvery)
        {
            RequireSupervisor();
            var rhythm = ClinicalStore.OneOf(countEvery, "Count", ControlledPlace.Rhythms);
            var ward = wardId == null ? null : await Db.Wards.FirstOrDefaultAsync(w => w.Id == wardId && w.IsActive) ?? throw new ClinicalException("Choose a ward.");
            var title = ClinicalStore.Cut(ward?.Name ?? ClinicalStore.Required(name, "The ward or the name of the place", 150), 150);
            var hospitalId = ward?.HospitalId ?? await Db.HospitalForNewRecordsAsync();
            var same = await Db.ControlledPlaces.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.HospitalId == hospitalId && p.Name == title);
            if (title.Equals(PharmacyName, StringComparison.OrdinalIgnoreCase) || same != null) throw new ClinicalException($"There is a place \"{title}\" already.");
            var place = new ControlledPlace { HospitalId = hospitalId, WardId = ward?.Id, Name = title, CountEvery = rhythm, CreatedBy = User.Name };
            Db.ControlledPlaces.Add(place);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "ControlledPlace", place.Id, $"{title}, count: {rhythm}");
        }

        public async Task ChangePlaceAsync(int id, string? countEvery, bool active)
        {
            RequireSupervisor();
            var place = await Db.ControlledPlaces.FirstOrDefaultAsync(p => p.Id == id) ?? throw new ClinicalException("The place was not found.");
            var rhythm = ClinicalStore.OneOf(countEvery, "Count", ControlledPlace.Rhythms);
            if (!active)
            {
                if (place.IsPharmacy) throw new ClinicalException("The pharmacy cannot be closed.");
                if (await Db.ControlledRegisters.AnyAsync(r => r.ControlledPlaceId == id && r.Balance > 0)) throw new ClinicalException($"{place.Name} still holds controlled medicines. Send them back to the pharmacy first.");
                if (await Db.ControlledCountLines.AnyAsync(l => l.ControlledRegister.ControlledPlaceId == id && l.Status == ControlledCountLine.Open)) throw new ClinicalException("A difference in this place is not settled yet.");
            }
            place.CountEvery = rhythm; place.IsActive = active;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "ControlledPlace", id, $"{place.Name}, count: {rhythm}, {(active ? "in use" : "closed")}");
        }

        // ── Entries ──────────────────────────────────────────────
        public async Task ReceiveAsync(int registerId, decimal? quantity, string? supplier, string? document, SecondPersonInput second)
        {
            RequireKeeper();
            var register = await RegisterAsync(registerId);
            if (!register.ControlledPlace.IsPharmacy) throw new ClinicalException("Deliveries go to the pharmacy. A ward receives its medicines from there.");
            var amount = Amount(quantity, "The quantity", whole: true);
            var from = ClinicalStore.Required(supplier, "The supplier", 200);
            var paper = ClinicalStore.Required(document, "The number of the delivery note or invoice", 100);
            await EntryAsync(register, new ControlledEntry { Kind = ControlledEntry.Received, QuantityIn = amount, Details = $"From {from}, document {paper}" }, second);
        }

        /// <summary>From one place to another. One act, two people, an entry in both registers.</summary>
        public async Task MoveAsync(int registerId, int toPlaceId, decimal? quantity, string? note, SecondPersonInput second)
        {
            RequireKeeper();
            var from = await RegisterAsync(registerId);
            var place = await Db.ControlledPlaces.FirstOrDefaultAsync(p => p.Id == toPlaceId && p.IsActive && p.HospitalId == from.HospitalId) ?? throw new ClinicalException("Choose where the medicine goes.");
            if (place.Id == from.ControlledPlaceId) throw new ClinicalException("Choose another place.");
            var pharmacy = from.ControlledPlace.IsPharmacy || place.IsPharmacy;
            var amount = Amount(quantity, "The quantity", whole: pharmacy);
            var signed = await SignAsync(second, from.HospitalId, pharmacy);
            var text = ClinicalStore.Cut(note, 500);
            ControlledRegister? to = null;
            await _store.InTransactionAsync(async () =>
            {
                to = await Db.ControlledRegisters.Include(r => r.ControlledPlace).Include(r => r.ControlledMedicine).FirstOrDefaultAsync(r => r.ControlledMedicineId == from.ControlledMedicineId && r.ControlledPlaceId == place.Id);
                if (to == null)
                {
                    to = new ControlledRegister { HospitalId = from.HospitalId, ControlledMedicineId = from.ControlledMedicineId, ControlledPlace = place };
                    Db.ControlledRegisters.Add(to);
                    await Db.SaveChangesAsync();
                }
                // Always in the same order, so that two movements in opposite directions never wait for each other.
                foreach (var r in new[] { from, to }.OrderBy(r => r.Id)) await LockAsync(r);
                await WriteAsync(from, new ControlledEntry { Kind = ControlledEntry.Sent, QuantityOut = amount, Details = Join($"To {place.Name}", text) }, signed);
                await WriteAsync(to, new ControlledEntry { Kind = ControlledEntry.Received, QuantityIn = amount, Details = Join($"From {from.ControlledPlace.Name}, entry {from.LastEntry}", text) }, signed);
            });
            await _store.AuditAsync("MOVE", "ControlledRegister", from.Id, $"{from.ControlledMedicine.Medicine.Name}: {Number(amount)} from {from.ControlledPlace.Name} to {place.Name}, with {signed.Name}");
        }

        /// <summary>A dose that is not on the medication chart, for example in theatre.</summary>
        public async Task GiveAsync(int registerId, int patientId, decimal? taken, decimal? discarded, string? prescriber, string? note, SecondPersonInput second)
        {
            User.RequireClinician();
            var register = await RegisterAsync(registerId);
            if (register.ControlledPlace.IsPharmacy) throw new ClinicalException("The pharmacy gives medicines out to a patient; doses are given from the register of the ward.");
            await RequirePatientAsync(patientId);
            await _chart.RequireAccessAsync(patientId);
            var (out_, waste) = Taken(taken, discarded);
            var by = ClinicalStore.Required(prescriber, "Who ordered the dose", 200);
            await EntryAsync(register, new ControlledEntry { Kind = ControlledEntry.Given, PatientId = patientId, QuantityOut = out_, QuantityDiscarded = waste, Details = Join($"Ordered by {by}", ClinicalStore.Cut(note, 500)) }, second);
        }

        /// <summary>The pharmacy gives a medicine out to a patient: one entry, one line on the pharmacy bill.</summary>
        public async Task DispenseAsync(int registerId, int patientId, decimal? quantity, string? dosage, string? frequency, int days, string? prescriber, SecondPersonInput second)
        {
            RequireKeeper();
            var register = await RegisterAsync(registerId);
            if (!register.ControlledPlace.IsPharmacy) throw new ClinicalException("Only the pharmacy gives medicines out to patients.");
            await RequirePatientAsync(patientId);
            var amount = Amount(quantity, "The quantity", whole: true);
            if (amount > 10000) throw new ClinicalException("The quantity must be at most 10000.");
            var dose = ClinicalStore.Required(dosage, "The dose", 100);
            var often = ClinicalStore.Required(frequency, "How often it is taken", 100);
            if (days is < 1 or > 365) throw new ClinicalException("The number of days must be from 1 to 365.");
            var by = ClinicalStore.Required(prescriber, "Who prescribed it", 200);
            var signed = await SignAsync(second, register.HospitalId, pharmacist: true);
            await _store.InTransactionAsync(async () =>
            {
                await LockAsync(register);
                var medicine = register.ControlledMedicine.Medicine;
                var entry = await WriteAsync(register, new ControlledEntry { Kind = ControlledEntry.Dispensed, PatientId = patientId, QuantityOut = amount, Details = $"Prescribed by {by}: {dose}, {often}, {days} days" }, signed);
                var bill = await _pharmacy.AddDispensedAsync(patientId, new Prescription { MedicineId = medicine.Id, Dosage = dose, Frequency = often, Duration = days, Quantity = (int)amount, UnitPrice = medicine.UnitPrice, Instructions = "" }, register.HospitalId, User.Name);
                entry.Details = ClinicalStore.Cut($"{entry.Details}. Pharmacy bill {bill}", 1000);
                await Db.SaveChangesAsync();
            });
            await AuditEntryAsync(register, ControlledEntry.Dispensed, amount, signed.Name);
        }

        public async Task DiscardAsync(int registerId, decimal? quantity, string? reason, SecondPersonInput second)
        {
            RequireKeeper();
            var register = await RegisterAsync(registerId);
            var amount = Amount(quantity, "The quantity", register.ControlledPlace.IsPharmacy);
            var text = ClinicalStore.Required(reason, "The reason (broken, expired, not used ...)", 500);
            await EntryAsync(register, new ControlledEntry { Kind = ControlledEntry.Discarded, QuantityOut = amount, QuantityDiscarded = amount, Details = text }, second);
        }

        /// <summary>A mistake is never overwritten: a new entry puts the balance right and names the wrong one.</summary>
        public async Task CorrectAsync(int registerId, int entryNumber, decimal? change, string? reason, SecondPersonInput second)
        {
            RequireKeeper();
            var register = await RegisterAsync(registerId);
            var wrong = await Db.ControlledEntries.AsNoTracking().FirstOrDefaultAsync(e => e.ControlledRegisterId == registerId && e.EntryNumber == entryNumber) ?? throw new ClinicalException($"This register has no entry {entryNumber}.");
            if (change is null or 0) throw new ClinicalException("Enter by how much the balance changes, for example 1 or -1.");
            var amount = Amount(Math.Abs(change.Value), "The change", register.ControlledPlace.IsPharmacy);
            var text = ClinicalStore.Required(reason, "What was wrong", 500);
            await EntryAsync(register, new ControlledEntry
            {
                Kind = ControlledEntry.Correction, CorrectsEntry = entryNumber, PatientId = wrong.PatientId, QuantityIn = change > 0 ? amount : 0, QuantityOut = change < 0 ? amount : 0,
                Details = $"Corrects entry {entryNumber} ({wrong.Kind.ToLowerInvariant()}): {text}"
            }, second, pharmacist: true);
        }

        private async Task EntryAsync(ControlledRegister register, ControlledEntry entry, SecondPersonInput second, bool pharmacist = false)
        {
            var signed = await SignAsync(second, register.HospitalId, pharmacist || register.ControlledPlace.IsPharmacy);
            await _store.InTransactionAsync(async () =>
            {
                await LockAsync(register);
                await WriteAsync(register, entry, signed);
            });
            await AuditEntryAsync(register, entry.Kind, entry.QuantityIn > 0 ? entry.QuantityIn : entry.QuantityOut, signed.Name);
        }

        /// <summary>Adds the next line. The register must be locked by the caller. The pharmacy stock follows its register.</summary>
        private async Task<ControlledEntry> WriteAsync(ControlledRegister register, ControlledEntry entry, Signature? signed)
        {
            var balance = register.Balance + entry.QuantityIn - entry.QuantityOut;
            if (balance < 0) throw new ClinicalException($"The register of {register.ControlledPlace.Name} shows {Number(register.Balance)}; {Number(entry.QuantityOut)} cannot be taken. Count the medicine. Nothing was saved.");
            if (balance > Most) throw new ClinicalException("The balance would be too high. Nothing was saved.");
            register.Balance = balance;
            entry.HospitalId = register.HospitalId; entry.ControlledRegister = register; entry.EntryNumber = ++register.LastEntry; entry.BalanceAfter = balance; entry.RecordedAt = DateTime.Now;
            entry.EnteredByUserId = User.Id; entry.EnteredBy = User.Name; entry.SecondUserId = signed?.UserId ?? ""; entry.SecondPerson = signed?.Name ?? "";
            Db.ControlledEntries.Add(entry);
            if (register.ControlledPlace.IsPharmacy)
            {
                var medicine = await Db.Medicines.IgnoreQueryFilters().FirstAsync(m => m.Id == register.ControlledMedicine.MedicineId);
                medicine.StockQuantity = (int)balance;
            }
            await Db.SaveChangesAsync();
            return entry;
        }

        // ── Doses of the medication chart ────────────────────────
        /// <summary>Is this medicine order about a controlled medicine? By the chosen medicine, or by name when it was typed.</summary>
        private static bool Concerns(ControlledMedicine c, MedicationOrder order) =>
            c.MedicineId == order.MedicineId || DecisionSupportService.NamesMatch(c.Medicine.Name, order.MedicineName)
            || (c.Medicine.GenericName is { Length: > 0 } generic && (DecisionSupportService.NamesMatch(generic, order.MedicineName) || DecisionSupportService.NamesMatch(generic, order.GenericName)));

        /// <summary>For each order of a controlled medicine: the registers a dose can come from. Orders that are not listed need none.</summary>
        public async Task<Dictionary<int, List<DoseSource>>> SourcesAsync(IReadOnlyCollection<MedicationOrder> orders, int patientId)
        {
            var found = new Dictionary<int, List<DoseSource>>();
            var controlled = await Db.ControlledMedicines.AsNoTracking().Include(c => c.Medicine).Where(c => c.EndedAt == null).ToListAsync();
            if (controlled.Count == 0) return found;
            var ward = await Db.IPDAdmissions.Where(a => a.PatientId == patientId && a.Status == "Admitted").Select(a => (int?)a.Bed.WardId).FirstOrDefaultAsync();
            var registers = await Db.ControlledRegisters.AsNoTracking().Include(r => r.ControlledPlace).Where(r => r.ControlledPlace.IsActive && !r.ControlledPlace.IsPharmacy && r.ControlledMedicine.EndedAt == null).ToListAsync();
            foreach (var order in orders)
            {
                var medicines = controlled.Where(c => (order.HospitalId == null || c.HospitalId == order.HospitalId) && Concerns(c, order)).ToList();
                if (medicines.Count == 0) continue;
                found[order.Id] = (from r in registers join c in medicines on r.ControlledMedicineId equals c.Id
                                   orderby ward != null && r.ControlledPlace.WardId == ward descending, r.Balance > 0 descending, r.ControlledPlace.Name
                                   select new DoseSource(r.Id, $"{c.Medicine.Name} {(c.Medicine.Name.Contains(c.Medicine.Strength ?? "", StringComparison.OrdinalIgnoreCase) ? "" : c.Medicine.Strength)}".Trim(), r.ControlledPlace.Name, c.Unit, r.Balance, ward != null && r.ControlledPlace.WardId == ward)).ToList();
            }
            return found;
        }

        /// <summary>Checks everything about a dose before it is written on the chart. Null when the medicine is not controlled.</summary>
        public async Task<CheckedDose?> CheckDoseAsync(MedicationOrder order, ChartDoseRequest request, string reason)
        {
            if (!(await SourcesAsync(new[] { order }, order.PatientId)).TryGetValue(order.Id, out var sources)) return null;
            if (request.RegisterId == null) throw new ClinicalException($"{order.MedicineName} is a controlled medicine. Choose the register it was taken from.");
            ControlledRegister? register = null;
            decimal taken = 0, waste = 0;
            if (request.RegisterId == 0)
            {
                if (reason.Length == 0) throw new ClinicalException("Enter as the reason where the dose came from, for example the patient's own supply.");
            }
            else
            {
                if (sources.All(s => s.RegisterId != request.RegisterId)) throw new ClinicalException("This register does not belong to the ordered medicine.");
                register = await RegisterAsync(request.RegisterId.Value);
                (taken, waste) = Taken(request.TakenQuantity, request.DiscardedQuantity);
            }
            if (request.NoSecondPerson)
                return new CheckedDose(register, taken, waste, null, ClinicalStore.Required(request.NoSecondReason, "The reason why nobody could sign as second person", 500));
            return new CheckedDose(register, taken, waste, await _second.VerifyAsync(request, order.HospitalId), "");
        }

        /// <summary>Writes the entry of a dose; runs in the transaction of the medication chart.</summary>
        public async Task WriteDoseAsync(CheckedDose dose, MedicationOrder order, MedicationAdministration given)
        {
            if (dose.Register == null) return;
            await LockAsync(dose.Register);
            await WriteAsync(dose.Register, new ControlledEntry
            {
                Kind = ControlledEntry.Given, PatientId = order.PatientId, MedicationAdministration = given, QuantityOut = dose.Taken, QuantityDiscarded = dose.Discarded,
                NoSecondReason = dose.NoSecondReason, Details = ClinicalStore.Cut(Join($"Medication chart: {given.DoseGiven}, ordered by {order.PrescriberName}", given.Reason), 1000)
            }, dose.Second);
        }

        /// <summary>After the dose is saved: supervisors hear of doses without a second person or from outside the registers.</summary>
        public async Task TellAboutDoseAsync(CheckedDose dose, MedicationOrder order)
        {
            if (dose.Register != null) await AuditEntryAsync(dose.Register, ControlledEntry.Given, dose.Taken, dose.Second?.Name ?? "nobody: " + dose.NoSecondReason);
            if (dose.Register == null)
                await _store.NotifyRolesAsync("Controlled medicine not from a register", $"A dose of {order.MedicineName} was given that was not taken from a register. The reason is on the medication chart of the patient.", "Clinical", "MedicationOrder", order.Id, "Pharmacist", "Admin");
            else if (dose.Second == null)
                await _store.NotifyRolesAsync("Controlled medicine without a second person", $"{dose.Register.ControlledPlace.Name}: a dose of {order.MedicineName} was given without a second person. Check the entry under Controlled Medicines.", "Clinical", "ControlledRegister", dose.Register.Id, "Pharmacist", "Admin");
        }

        /// <summary>A supervisor has looked at a dose that nobody signed as second person.</summary>
        public async Task CheckEntryAsync(int entryId, string? note)
        {
            RequireSupervisor();
            var entry = await Db.ControlledEntries.FirstOrDefaultAsync(e => e.Id == entryId) ?? throw new ClinicalException("The entry was not found.");
            if (entry.NoSecondReason.Length == 0 || entry.CheckedAt != null) throw new ClinicalException("This entry does not need a check.");
            if (entry.EnteredByUserId == User.Id) throw new ClinicalException("Somebody else must check your own entry.");
            entry.CheckNote = ClinicalStore.Required(note, "What you found", 500);
            entry.CheckedBy = User.Name; entry.CheckedAt = DateTime.Now;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CHECK", "ControlledEntry", entry.Id, entry.CheckNote);
        }

        // ── Counts ───────────────────────────────────────────────
        /// <summary>Registers that are counted in a place.</summary>
        public Task<List<ControlledRegister>> RegistersAsync(int placeId) =>
            Db.ControlledRegisters.Include(r => r.ControlledPlace).Include(r => r.ControlledMedicine).ThenInclude(c => c.Medicine)
                .Where(r => r.ControlledPlaceId == placeId && r.ControlledMedicine.EndedAt == null).OrderBy(r => r.ControlledMedicine.Medicine.Name).ThenBy(r => r.Id).ToListAsync();

        /// <summary>Two people counted. The register is not changed: a difference stays open until it is explained.</summary>
        public async Task<ControlledCount> CountAsync(int placeId, IReadOnlyDictionary<int, decimal?> counted, string? note, SecondPersonInput second)
        {
            RequireKeeper();
            var place = await Db.ControlledPlaces.FirstOrDefaultAsync(p => p.Id == placeId && p.IsActive) ?? throw new ClinicalException("The place was not found.");
            var registers = await RegistersAsync(placeId);
            if (registers.Count == 0) throw new ClinicalException("There is nothing to count here.");
            var amounts = new Dictionary<int, decimal>();
            foreach (var r in registers)
            {
                if (counted.GetValueOrDefault(r.Id) == null) throw new ClinicalException($"Enter what you counted of {r.ControlledMedicine.Medicine.Name}, also when it is 0.");
                amounts[r.Id] = Amount(counted[r.Id], r.ControlledMedicine.Medicine.Name, place.IsPharmacy, zero: true);
            }
            var signed = await SignAsync(second, place.HospitalId, place.IsPharmacy);
            var shift = NursingService.CurrentShift(await Db.RosterShifts.AsNoTracking().ToListAsync(), DateTime.Now);
            var count = new ControlledCount { HospitalId = place.HospitalId, ControlledPlace = place, ShiftName = shift.Name, CountedByUserId = User.Id, CountedBy = User.Name, SecondUserId = signed.UserId, SecondPerson = signed.Name, Note = ClinicalStore.Cut(note, 500) };
            var news = new List<string>();
            await _store.InTransactionAsync(async () =>
            {
                foreach (var r in registers.OrderBy(r => r.Id)) await LockAsync(r);
                var ids = registers.Select(r => r.Id).ToList();
                var open = await Db.ControlledCountLines.Where(l => ids.Contains(l.ControlledRegisterId) && l.Status == ControlledCountLine.Open).ToListAsync();
                foreach (var r in registers)
                {
                    var line = new ControlledCountLine { ControlledRegister = r, Expected = r.Balance, Counted = amounts[r.Id] };
                    if (line.Difference != 0)
                    {
                        // The same difference at every change of shift is one matter; the newest count carries it on.
                        var earlier = open.Where(l => l.ControlledRegisterId == r.Id).ToList();
                        if (earlier.All(l => l.Difference != line.Difference)) news.Add($"{r.ControlledMedicine.Medicine.Name}: register {Number(line.Expected)}, counted {Number(line.Counted)}");
                        foreach (var l in earlier) l.Status = ControlledCountLine.Replaced;
                        line.Status = ControlledCountLine.Open;
                    }
                    count.Lines.Add(line);
                }
                place.LastCountAt = count.CountedAt;
                Db.ControlledCounts.Add(count);
                await Db.SaveChangesAsync();
            });
            var differences = count.Lines.Count(l => l.Status == ControlledCountLine.Open);
            await _store.AuditAsync(differences == 0 ? "COUNT" : "COUNT DIFFERS", "ControlledPlace", place.Id, $"{place.Name}, {registers.Count} medicine(s), with {signed.Name}. {(differences == 0 ? "Everything agrees." : string.Join("; ", news))}");
            if (news.Count > 0) await _store.NotifyRolesAsync("Controlled medicines: the count differs", $"{place.Name}: {string.Join("; ", news)}. Open Controlled Medicines to settle it.", "Clinical", "ControlledPlace", place.Id, "Pharmacist", "Admin");
            return count;
        }

        /// <summary>
        /// Settles a difference: a supervisor who did not count, with a second person, counts again and explains. If the
        /// register is still wrong, an entry puts it right.
        /// </summary>
        public async Task SettleAsync(int lineId, decimal? countedNow, string? explanation, SecondPersonInput second)
        {
            RequireSupervisor();
            var line = await Db.ControlledCountLines.Include(l => l.ControlledCount).FirstOrDefaultAsync(l => l.Id == lineId) ?? throw new ClinicalException("The difference was not found.");
            if (line.Status != ControlledCountLine.Open) throw new ClinicalException($"This difference is \"{line.Status}\" already.");
            if (line.ControlledCount.CountedByUserId == User.Id || line.ControlledCount.SecondUserId == User.Id) throw new ClinicalException("Somebody who did not take part in the count must settle the difference.");
            var register = await RegisterAsync(line.ControlledRegisterId);
            var now = Amount(countedNow, "The number counted now", register.ControlledPlace.IsPharmacy, zero: true);
            var text = ClinicalStore.Required(explanation, "The explanation", 900);
            var signed = await SignAsync(second, register.HospitalId, register.ControlledPlace.IsPharmacy);
            decimal change = 0;
            await _store.InTransactionAsync(async () =>
            {
                await LockAsync(register);
                await Db.Entry(line).ReloadAsync();
                if (line.Status != ControlledCountLine.Open) throw new ClinicalException("This difference has just been settled or counted again. Open the page again.");
                change = now - register.Balance;
                if (change != 0)
                    await WriteAsync(register, new ControlledEntry { Kind = ControlledEntry.Correction, QuantityIn = Math.Max(change, 0), QuantityOut = Math.Max(-change, 0), Details = ClinicalStore.Cut($"After the count of {line.ControlledCount.CountedAt:yyyy-MM-dd HH:mm}: {text}", 1000) }, signed);
                line.Status = ControlledCountLine.Closed; line.ClosedBy = $"{User.Name}, {signed.Name}"; line.ClosedAt = DateTime.Now;
                line.ClosedBy = ClinicalStore.Cut(line.ClosedBy, 256);
                line.Explanation = ClinicalStore.Cut($"{text} Counted now: {Number(now)}. {(change == 0 ? "The register was not changed." : $"Register changed by {(change > 0 ? "+" : "")}{Number(change)}.")}", 1000);
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync("SETTLE", "ControlledCountLine", line.Id, $"{register.ControlledMedicine.Medicine.Name}, {register.ControlledPlace.Name}: {line.Explanation} With {signed.Name}");
        }

        /// <summary>When the running shift, day or week began.</summary>
        public static DateTime PeriodStart(string rhythm, IReadOnlyCollection<RosterShift> shifts, DateTime now)
        {
            if (rhythm == ControlledPlace.EveryDay) return now.Date;
            if (rhythm == ControlledPlace.EveryWeek) return now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            var (name, date) = NursingService.CurrentShift(shifts, now);
            return date + (shifts.FirstOrDefault(s => s.IsActive && s.Name == name)?.StartTime ?? TimeSpan.Zero);
        }

        /// <summary>Counted, Due or Late. A count up to an hour before the change of shift belongs to the new one.</summary>
        public static string State(ControlledPlace place, DateTime start, DateTime now, int graceMinutes) =>
            (place.LastCountAt ?? place.CreatedAt) >= start.AddHours(-1) ? "Counted" : graceMinutes > 0 && now > start.AddMinutes(graceMinutes) ? "Late" : "Due";

        public async Task<List<PlaceState>> PlacesAsync()
        {
            var now = DateTime.Now;
            var grace = await GraceAsync();
            var shifts = await Db.RosterShifts.AsNoTracking().ToListAsync();
            var places = await Db.ControlledPlaces.AsNoTracking().Where(p => p.IsActive).OrderByDescending(p => p.IsPharmacy).ThenBy(p => p.Name).ToListAsync();
            var registers = await Db.ControlledRegisters.Where(r => r.ControlledMedicine.EndedAt == null).GroupBy(r => r.ControlledPlaceId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var open = await Db.ControlledCountLines.Where(l => l.Status == ControlledCountLine.Open).GroupBy(l => l.ControlledRegister.ControlledPlaceId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            return places.Select(p =>
            {
                var start = PeriodStart(p.CountEvery, shifts, now);
                var n = registers.GetValueOrDefault(p.Id);
                return new PlaceState(p, n, open.GetValueOrDefault(p.Id), n == 0 ? "" : State(p, start, now, grace), start);
            }).ToList();
        }

        private Task<int> GraceAsync() => _store.IntSettingAsync("Clinical:ControlledCountMinutes", 60);

        /// <summary>Reports a count that was not done, once for each shift, day or week.</summary>
        public async Task<int> RemindAsync()
        {
            var late = (await PlacesAsync()).Where(p => p.State == "Late" && p.Place.ReportedFor != p.PeriodStart).ToList();
            foreach (var p in late)
            {
                var place = await Db.ControlledPlaces.FirstAsync(x => x.Id == p.Place.Id);
                place.ReportedFor = p.PeriodStart;
                await Db.SaveChangesAsync();
                const string title = "Controlled medicines were not counted";
                var message = $"{place.Name}: the count since {p.PeriodStart:dd-MMM HH:mm} is missing.";
                await _store.NotifyRolesAsync(title, message, "Clinical", "ControlledPlace", place.Id, "Pharmacist", "Admin");
                if (place.WardId == null) continue;
                var nurses = await Db.NurseAssignments.Where(n => n.IPDAdmission.Bed.WardId == place.WardId && n.IPDAdmission.Status == "Admitted" && n.ShiftDate == p.PeriodStart.Date).Select(n => n.NurseUserId).Distinct().ToListAsync();
                foreach (var nurse in nurses) await _store.NotifyUserAsync(nurse, title, message, "Clinical", "ControlledPlace", place.Id);
            }
            return late.Count;
        }

        // ── Shared ───────────────────────────────────────────────
        private void RequireKeeper() { if (!SecondPersonCheck.Roles.Any(User.IsInRole)) throw new ClinicalException("Only a doctor, a nurse or a pharmacist can write in the register."); }
        private void RequireSupervisor() { if (!Supervisors.Split(',').Any(User.IsInRole)) throw new ClinicalException("Only a pharmacist or an administrator can do this."); }
        private async Task RequirePatientAsync(int id) { if (!await Db.Patients.AnyAsync(p => p.Id == id && p.IsActive)) throw new ClinicalException("Choose the patient."); }

        private async Task<Signature> SignAsync(SecondPersonInput second, int? hospitalId, bool pharmacist)
        {
            var signed = await _second.VerifyAsync(second, hospitalId);
            if (pharmacist && !signed.IsPharmacist && !User.IsInRole("Pharmacist")) throw new ClinicalException("One of the two people must be a pharmacist. Nothing was saved.");
            return signed;
        }

        private async Task<ControlledRegister> RegisterAsync(int id)
        {
            var register = await Db.ControlledRegisters.Include(r => r.ControlledPlace).Include(r => r.ControlledMedicine).ThenInclude(c => c.Medicine).FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The register was not found.");
            if (register.ControlledMedicine.EndedAt != null) throw new ClinicalException("This register is closed.");
            if (!register.ControlledPlace.IsActive) throw new ClinicalException("This place is closed.");
            return register;
        }

        /// <summary>Only one person at a time writes in a register; the balance is read again after the wait.</summary>
        private async Task LockAsync(ControlledRegister register)
        {
            if (!Db.Database.IsRelational()) return;
            await Db.Database.ExecuteSqlAsync($"UPDATE ControlledRegisters SET LastEntry = LastEntry WHERE Id = {register.Id}");
            await Db.Entry(register).ReloadAsync();
        }

        private static decimal Amount(decimal? value, string label, bool whole, bool zero = false)
        {
            if (value == null) throw new ClinicalException($"{label}: enter a number.");
            if (value < 0 || (value == 0 && !zero)) throw new ClinicalException($"{label}: enter a number {(zero ? "that is not negative" : "above 0")}.");
            if (value > Most) throw new ClinicalException($"{label}: the number is too high.");
            if (value != Math.Round(value.Value, whole ? 0 : 2)) throw new ClinicalException($"{label}: {(whole ? "the pharmacy counts whole units" : "use at most two decimal places")}.");
            return value.Value;
        }

        /// <summary>Taken from the cupboard, and the part of it that was destroyed. Something must have been given.</summary>
        private static (decimal Taken, decimal Discarded) Taken(decimal? taken, decimal? discarded)
        {
            var all = Amount(taken, "Taken from the cupboard", whole: false);
            var waste = Amount(discarded ?? 0, "Discarded", whole: false, zero: true);
            if (waste >= all) throw new ClinicalException("More was discarded than taken, or nothing was given. A medicine that was not given at all is recorded as discarded in the register.");
            return (all, waste);
        }

        private static string Join(string a, string b) => b.Length == 0 ? a : $"{a}. {b}";
        private Task AuditEntryAsync(ControlledRegister r, string kind, decimal amount, string second) =>
            _store.AuditAsync(kind.ToUpperInvariant(), "ControlledRegister", r.Id, $"{r.ControlledMedicine.Medicine.Name}, {r.ControlledPlace.Name}, entry {r.LastEntry}: {Number(amount)}, balance {Number(r.Balance)}, second person {second}");
    }
}
