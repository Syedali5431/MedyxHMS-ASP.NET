using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Growth charts of a child and the references behind them. The rules live in GrowthService.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ClinicalRoles.ChartReaders)]
    public class GrowthController : ClinicalController
    {
        private const string Office = "SuperAdmin,Admin,Doctor";
        private readonly GrowthService _growth;
        public GrowthController(GrowthService growth) => _growth = growth;

        private async Task<IActionResult> ShowAsync(int patientId, GrowthInput? input = null, string? problem = null)
        {
            ViewBag.Input = input ?? new GrowthInput { PatientId = patientId, MeasuredOn = DateTime.Today };
            ViewBag.Problem = problem;
            return View("Patient", await _growth.PageAsync(patientId));
        }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> Patient(int id) => await Db.Patients.AnyAsync(p => p.Id == id) ? await ShowAsync(id) : NotFound();

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Add(GrowthInput input)
        {
            // What was typed stays on the page when something is not right.
            if (!ModelState.IsValid) return await ShowAsync(input.PatientId, input, "One of the values is not a number or not a day.");
            try { await _growth.AddAsync(input); }
            catch (ClinicalException problem) when (problem is not ChartRestrictedException) { return await Db.Patients.AnyAsync(p => p.Id == input.PatientId) ? await ShowAsync(input.PatientId, input, problem.Message) : NotFound(); }
            TempData["SuccessMessage"] = "Measurement saved.";
            return LocalRedirect($"/Growth/Patient/{input.PatientId}");
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> StrikeOut(int id, string? reason) => Do(() => _growth.StrikeOutAsync(id, reason), "The measurement was struck out.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Gestation(int patientId, int weeks, int days) => Do(() => _growth.SetGestationAsync(patientId, weeks, days), "Saved.");

        // ── References ──
        [HttpGet, Authorize(Roles = Office)]
        public async Task<IActionResult> References() => View(await Db.GrowthReferences.AsNoTracking().OrderByDescending(r => r.Id).ToListAsync());

        [HttpPost, Authorize(Roles = Office)]
        public Task<IActionResult> LoadCdc(int from, int until) => Do(() => _growth.LoadCdcAsync(from, until), "The CDC tables were loaded as a draft. A doctor approves them before they are used.", "/Growth/References");

        [HttpPost, Authorize(Roles = Office), RequestSizeLimit(2_000_000)]
        public async Task<IActionResult> Import(string? name, string? source, string? right, int from, int until, IFormFile? file)
        {
            if (file == null || file.Length == 0) throw new ClinicalException("Choose a file.");
            if (file.Length > 1_500_000) throw new ClinicalException("The file is larger than 1.5 MB.");
            using var reader = new StreamReader(file.OpenReadStream());
            var text = await reader.ReadToEndAsync();
            return await Do(() => _growth.ImportAsync(name, source, right, from, until, text), "The table was loaded as a draft. A doctor approves it before it is used.", "/Growth/References");
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Decide(int id, bool approve, string? note) => Do(() => _growth.DecideAsync(id, approve, note), approve ? "The reference is approved and in use." : "The reference was rejected.", "/Growth/References");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> End(int id, string? reason) => Do(() => _growth.EndAsync(id, reason), "The reference is out of use.", "/Growth/References");
    }
}
