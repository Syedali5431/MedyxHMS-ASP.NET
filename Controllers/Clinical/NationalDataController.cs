using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Australian details of patients, and the national numbers of doctors and hospitals. Confidential charts are
// closed by ConfidentialChartFilter.
namespace MedyxHMS.Controllers
{
    public sealed record NationalNumbersPage(IReadOnlyList<(Doctor Doctor, string HpiI)> Doctors, IReadOnlyList<(int Id, string Name, string HpiO, string Abn)> Hospitals);

    [Authorize(Roles = "SuperAdmin,Admin,Receptionist")]
    public class NationalDataController : ClinicalController
    {
        private readonly NationalDataService _service;
        private readonly IHospitalContext _hospital;
        public NationalDataController(NationalDataService service, IHospitalContext hospital) { _service = service; _hospital = hospital; }

        [HttpGet, Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Index()
        {
            var numbers = await Db.DoctorNationalNumbers.AsNoTracking().ToDictionaryAsync(d => d.DoctorId, d => d.HpiI);
            var own = await Db.HospitalNationalNumbers.AsNoTracking().ToDictionaryAsync(h => h.HospitalId);
            return View(new NationalNumbersPage(
                (await DoctorsAsync()).Select(d => (d, numbers.GetValueOrDefault(d.Id, ""))).ToList(),
                _hospital.AccessibleHospitals.Select(h => (h.Id, h.Name, own.GetValueOrDefault(h.Id)?.HpiO ?? "", own.GetValueOrDefault(h.Id)?.Abn ?? "")).ToList()));
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public Task<IActionResult> Doctor(int id, string? hpiI) => Do(() => _service.SaveDoctorAsync(id, hpiI), "The number of the doctor was saved.", "/NationalData");

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public Task<IActionResult> Hospital(int id, string? hpiO, string? abn)
        {
            if (_hospital.AccessibleHospitals.All(h => h.Id != id)) throw new ClinicalException("Choose a hospital you work in.");
            return Do(() => _service.SaveHospitalAsync(id, hpiO, abn), "The numbers of the hospital were saved.", "/NationalData");
        }

        private Task<Patient?> PatientAsync(int id) => Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        [HttpGet]
        public async Task<IActionResult> Patient(int id)
        {
            if (await PatientAsync(id) is not { } patient) return NotFound();
            ViewBag.Patient = patient;
            return View(await Db.PatientNationalDetails.AsNoTracking().FirstOrDefaultAsync(d => d.PatientId == id) ?? new PatientNationalDetail { PatientId = id });
        }

        [HttpPost]
        public async Task<IActionResult> Patient(int id, [Bind("Ihi,MedicareNumber,MedicareValidTo,DvaNumber,DvaCard,IndigenousStatus,SexAtBirth,GenderIdentity,GenderIdentityText,Pronouns,PronounsText")] PatientNationalDetail model)
        {
            if (await PatientAsync(id) is not { } patient) return NotFound();
            // Numbers may be typed with spaces, so the length rules of the database are checked by the service after cleaning.
            var unreadable = ModelState.TryGetValue(nameof(model.MedicareValidTo), out var month) && month.Errors.Count > 0;
            ModelState.Clear();
            var problems = await _service.SavePatientAsync(id, model, unreadable);
            if (problems.Count == 0)
            {
                TempData["SuccessMessage"] = "The Australian details were saved.";
                return RedirectToAction("Details", "Patient", new { id });
            }
            foreach (var (field, text) in problems) ModelState.AddModelError(field, text);
            model.PatientId = id;
            ViewBag.Patient = patient;
            return View(model);
        }
    }
}
