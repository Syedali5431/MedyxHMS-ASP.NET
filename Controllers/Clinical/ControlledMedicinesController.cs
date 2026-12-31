using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Register of controlled medicines: places, registers, entries, counts, and which medicines are controlled.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ControlledMedicineService.Readers)]
    [OneAtATime(OneAtATimeAttribute.Stock)]
    public class ControlledMedicinesController : ClinicalController
    {
        private const string Keepers = "Doctor,Nurse,Pharmacist";
        private readonly ControlledMedicineService _controlled;
        public ControlledMedicinesController(ControlledMedicineService controlled) => _controlled = controlled;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.Differences = await Db.ControlledCountLines.AsNoTracking().Include(l => l.ControlledCount).ThenInclude(c => c.ControlledPlace)
                .Include(l => l.ControlledRegister).ThenInclude(r => r.ControlledMedicine).ThenInclude(c => c.Medicine)
                .Where(l => l.Status == ControlledCountLine.Open).OrderBy(l => l.Id).Take(200).ToListAsync();
            ViewBag.Unsigned = await Db.ControlledEntries.AsNoTracking().Include(e => e.ControlledRegister).ThenInclude(r => r.ControlledPlace)
                .Include(e => e.ControlledRegister).ThenInclude(r => r.ControlledMedicine).ThenInclude(c => c.Medicine)
                .Where(e => e.NoSecondReason != "" && e.CheckedAt == null).OrderBy(e => e.Id).Take(200).ToListAsync();
            return View(await _controlled.PlacesAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Place(int id)
        {
            var place = (await _controlled.PlacesAsync()).FirstOrDefault(p => p.Place.Id == id);
            if (place == null) return NotFound();
            ViewBag.Registers = await _controlled.RegistersAsync(id);
            ViewBag.Counts = await Db.ControlledCounts.AsNoTracking().Include(c => c.Lines).ThenInclude(l => l.ControlledRegister).ThenInclude(r => r.ControlledMedicine).ThenInclude(c => c.Medicine)
                .Where(c => c.ControlledPlaceId == id).OrderByDescending(c => c.Id).Take(30).ToListAsync();
            return View(place);
        }

        /// <summary>One register for a period, newest first; it can be printed.</summary>
        [HttpGet]
        public async Task<IActionResult> Register(int id, DateTime? from, DateTime? to)
        {
            var register = await Db.ControlledRegisters.AsNoTracking().Include(r => r.ControlledPlace).Include(r => r.ControlledMedicine).ThenInclude(c => c.Medicine).FirstOrDefaultAsync(r => r.Id == id);
            if (register == null) return NotFound();
            var start = (from ?? DateTime.Today.AddDays(-30)).Date;
            var end = DateRange.EndOfDay(to ?? DateTime.Today);
            var entries = await Db.ControlledEntries.AsNoTracking().Include(e => e.Patient).Where(e => e.ControlledRegisterId == id && e.RecordedAt >= start && e.RecordedAt <= end).OrderByDescending(e => e.EntryNumber).Take(1000).ToListAsync();
            var patients = entries.Where(e => e.PatientId != null).Select(e => e.PatientId!.Value).Distinct().ToList();
            ViewBag.Entries = entries;
            ViewBag.From = start;
            ViewBag.To = end.Date;
            ViewBag.Restricted = (await Db.PatientRestrictions.AsNoTracking().Where(r => r.IsActive && patients.Contains(r.PatientId)).Select(r => r.PatientId).ToListAsync()).ToHashSet();
            ViewBag.Places = await Db.ControlledPlaces.AsNoTracking().Where(p => p.IsActive && p.Id != register.ControlledPlaceId && p.HospitalId == register.HospitalId).OrderByDescending(p => p.IsPharmacy).ThenBy(p => p.Name).ToListAsync();
            return View(register);
        }

        [HttpPost, Authorize(Roles = "Pharmacist,Doctor,Nurse")]
        public Task<IActionResult> Receive(int id, decimal? quantity, string? supplier, string? document, SecondPersonInput second) => Do(() => _controlled.ReceiveAsync(id, quantity, supplier, document, second), "The delivery is in the register.");

        [HttpPost, Authorize(Roles = Keepers)]
        public Task<IActionResult> Move(int id, int toPlaceId, decimal? quantity, string? note, SecondPersonInput second) => Do(() => _controlled.MoveAsync(id, toPlaceId, quantity, note, second), "Written in both registers.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Give(int id, int patientId, decimal? taken, decimal? discarded, string? prescriber, string? note, SecondPersonInput second) =>
            Do(() => _controlled.GiveAsync(id, patientId, taken, discarded, prescriber, note, second), "The dose is in the register.");

        [HttpPost, Authorize(Roles = Keepers)]
        public Task<IActionResult> Dispense(int id, int patientId, decimal? quantity, string? dosage, string? frequency, int days, string? prescriber, SecondPersonInput second) =>
            Do(() => _controlled.DispenseAsync(id, patientId, quantity, dosage, frequency, days, prescriber, second), "Written in the register and added to the pharmacy bill of the patient.");

        [HttpPost, Authorize(Roles = Keepers)]
        public Task<IActionResult> Discard(int id, decimal? quantity, string? reason, SecondPersonInput second) => Do(() => _controlled.DiscardAsync(id, quantity, reason, second), "The discarded quantity is in the register.");

        [HttpPost, Authorize(Roles = Keepers)]
        public Task<IActionResult> Correct(int id, int entryNumber, decimal? change, string? reason, SecondPersonInput second) => Do(() => _controlled.CorrectAsync(id, entryNumber, change, reason, second), "The correction is in the register. The wrong entry stays readable.");

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> CheckEntry(int entryId, string? note) => Do(() => _controlled.CheckEntryAsync(entryId, note), "The entry is marked as checked.");

        // ── Counts ──
        [HttpGet, Authorize(Roles = Keepers)]
        public async Task<IActionResult> Count(int id)
        {
            var registers = await _controlled.RegistersAsync(id);
            if (registers.Count == 0) throw new ClinicalException("There is nothing to count here.");
            return View(registers);
        }

        [HttpPost, Authorize(Roles = Keepers)]
        public async Task<IActionResult> Count(int id, Dictionary<string, decimal?> counted, string? note, SecondPersonInput second)
        {
            // Text as the key: a form without any number would otherwise stop the request before it gets here.
            var numbers = counted.Where(c => int.TryParse(c.Key, out var n) && n.ToString() == c.Key).ToDictionary(c => int.Parse(c.Key), c => c.Value);
            try
            {
                var count = await _controlled.CountAsync(id, numbers, note, second);
                var different = count.Lines.Where(l => l.Difference != 0).ToList();
                if (different.Count == 0) TempData["SuccessMessage"] = "Counted. Everything agrees with the registers.";
                else TempData["WarningMessage"] = $"Counted. {different.Count} medicine(s) differ from the register. The pharmacist and the administrator were told. Look for a dose that was not written down.";
                return RedirectToAction(nameof(Place), new { id });
            }
            catch (ClinicalException ex)
            {
                // The numbers stay on the page; the password does not.
                Db.ChangeTracker.Clear();
                var registers = await _controlled.RegistersAsync(id);
                if (registers.Count == 0) throw;
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                ViewBag.Counted = numbers;
                ViewBag.Note = note;
                return View(registers);
            }
        }

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> Settle(int lineId, decimal? countedNow, string? explanation, SecondPersonInput second) => Do(() => _controlled.SettleAsync(lineId, countedNow, explanation, second), "The difference is settled.");

        // ── What is controlled, and where ──
        [HttpGet, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public async Task<IActionResult> Medicines()
        {
            var list = await Db.ControlledMedicines.AsNoTracking().Include(c => c.Medicine).OrderBy(c => c.EndedAt != null).ThenBy(c => c.Medicine.Name).ToListAsync();
            var marked = list.Where(c => c.EndedAt == null).Select(c => c.MedicineId).ToList();
            var hospitalId = await Db.HospitalForNewRecordsAsync();
            ViewBag.Free = await Db.Medicines.AsNoTracking().Where(m => m.IsActive && (hospitalId == null || m.HospitalId == hospitalId) && !marked.Contains(m.Id)).OrderBy(m => m.Name).ToListAsync();
            ViewBag.Places = await Db.ControlledPlaces.AsNoTracking().OrderByDescending(p => p.IsPharmacy).ThenByDescending(p => p.IsActive).ThenBy(p => p.Name).ToListAsync();
            var used = ((List<ControlledPlace>)ViewBag.Places).Select(p => p.WardId).ToList();
            ViewBag.Wards = (await Db.Wards.AsNoTracking().Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync()).Where(w => !used.Contains(w.Id)).ToList();
            return View(list);
        }

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> Mark(int medicineId, string? unit, string? legalClass, decimal? counted, SecondPersonInput second) =>
            Do(() => _controlled.MarkAsync(medicineId, unit, legalClass, counted, second), "The medicine is controlled now. Its register in the pharmacy begins with the counted stock.");

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> End(int id, string? reason, SecondPersonInput second) => Do(() => _controlled.EndAsync(id, reason, second), "The medicine is not controlled any more. Its registers stay readable.");

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> AddPlace(int? wardId, string? name, string? countEvery) => Do(() => _controlled.AddPlaceAsync(wardId, name, countEvery), "The place was added.");

        [HttpPost, Authorize(Roles = ControlledMedicineService.Supervisors)]
        public Task<IActionResult> ChangePlace(int id, string? countEvery, bool active) => Do(() => _controlled.ChangePlaceAsync(id, countEvery, active), "The place was changed.");
    }
}
