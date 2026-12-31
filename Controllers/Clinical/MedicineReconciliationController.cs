using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages for the medicines a patient takes at home and for comparing them with the hospital orders.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = MedicineReconciliationService.Readers)]
    public class MedicineReconciliationController : ClinicalController
    {
        private readonly MedicineReconciliationService _medicines;
        private readonly ChartService _chart;
        public MedicineReconciliationController(MedicineReconciliationService medicines, ChartService chart)
        {
            _medicines = medicines;
            _chart = chart;
        }

        /// <summary>All open stays of the hospital; those with something to do come first.</summary>
        [HttpGet]
        public async Task<IActionResult> Index(string show = "open")
        {
            var stays = await _medicines.OpenStaysAsync();
            ViewBag.Show = show == "all" ? "all" : "open";
            ViewBag.Open = stays.Count(s => s.NextStage != null);
            ViewBag.All = stays.Count;
            return View(stays.Where(s => show == "all" || s.NextStage != null).OrderBy(s => s.NextStage == null).ThenBy(s => s.Stay.AdmissionDate).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Patient(int id)
        {
            var home = await _medicines.HomeAsync(id);
            ViewBag.PatientId = id;
            ViewBag.Stay = (await _medicines.OpenStaysAsync(id)).FirstOrDefault();
            ViewBag.Dispensed = await _medicines.DispensedAsync(id, home);
            ViewBag.History = await Db.MedicineReconciliations.AsNoTracking().Where(r => r.PatientId == id).OrderByDescending(r => r.Id).Take(50).ToListAsync();
            ViewBag.Names = await Db.Medicines.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).Select(m => (m.Name + " " + m.Strength).Trim()).Distinct().ToListAsync();
            return View(home);
        }

        [HttpPost, Authorize(Roles = MedicineReconciliationService.Recorders)]
        public async Task<IActionResult> Add(int patientId, string? name, string? dose, string? route, string? frequency, string? takenFor, string? lastTaken, string? source)
        {
            var findings = await _medicines.AddHomeAsync(patientId, name, dose, route, frequency, takenFor, lastTaken, source);
            TempData["SuccessMessage"] = $"{name?.Trim()} is on the list.";
            if (findings.Count > 0) TempData["WarningMessage"] = ClinicalStore.Cut("Please note: " + string.Join(" ", findings.Select(f => f.Message)), 1000);
            return RedirectToAction(nameof(Patient), new { id = patientId });
        }

        [HttpPost, Authorize(Roles = MedicineReconciliationService.Recorders)]
        public Task<IActionResult> Change(int id, string? dose, string? route, string? frequency, string? lastTaken, string? reason) =>
            Do(() => _medicines.UpdateHomeAsync(id, dose, route, frequency, lastTaken, reason), "The entry was changed.");

        [HttpPost, Authorize(Roles = MedicineReconciliationService.Recorders)]
        public Task<IActionResult> End(int id, bool inError, string? reason) => Do(() => _medicines.EndHomeAsync(id, inError, reason), "The entry was closed.");

        [HttpGet]
        public async Task<IActionResult> Compare(int admissionId, string? stage) => CompareView(await _medicines.CompareAsync(admissionId, stage), new ComparisonInput { AdmissionId = admissionId });

        private ViewResult CompareView(MedicineComparison comparison, ComparisonInput input)
        {
            ViewBag.Input = input;
            return View("Compare", comparison);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Compare(ComparisonInput input)
        {
            try
            {
                var record = await _medicines.CompleteAsync(input);
                TempData["SuccessMessage"] = "The medicines were compared.";
                return RedirectToAction(nameof(Details), new { id = record.Id });
            }
            catch (ClinicalException ex) when (ex is not ChartRestrictedException)
            {
                // What was typed stays on the page. When the stay has ended, this throws again and leads to the list.
                var now = await _medicines.CompareAsync(input.AdmissionId, input.Stage);
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return CompareView(now, input);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var record = await Db.MedicineReconciliations.AsNoTracking().Include(r => r.Patient).Include(r => r.IPDAdmission).Include(r => r.Decisions).ThenInclude(d => d.HomeMedicine).FirstOrDefaultAsync(r => r.Id == id);
            if (record == null) return NotFound();
            await _chart.RequireAccessAsync(record.PatientId);
            var latest = record.IPDAdmission.Status == "Admitted" && record.Stage != MedicineReconciliation.Discharge && !await Db.MedicineReconciliations.AnyAsync(r => r.IPDAdmissionId == record.IPDAdmissionId && r.Id > id);
            ViewBag.Orders = latest ? await _medicines.OrderStateAsync(record) : null;
            return View(record);
        }
    }
}
