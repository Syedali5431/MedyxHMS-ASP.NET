using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages for resuscitation and care decisions, dose limits, and diets. The rules live in the services.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ClinicalRoles.ChartReaders)]
    public class CareDecisionsController : ClinicalController
    {
        private readonly CareDecisionService _care;
        private readonly ChartService _chart;
        public CareDecisionsController(CareDecisionService care, ChartService chart) => (_care, _chart) = (care, chart);

        [HttpGet]
        public async Task<IActionResult> Index(int? wardId = null)
        {
            var stays = await Db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward).Where(a => a.Status == "Admitted" && (wardId == null || a.Bed.WardId == wardId)).OrderBy(a => a.Bed.Ward.Name).ThenBy(a => a.Bed.BedNumber).ToListAsync();
            ViewBag.WardId = wardId;
            ViewBag.Wards = await Db.Wards.AsNoTracking().Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            ViewBag.Status = await CareDecisionService.StatusOfAsync(Db, stays.Select(s => (s.PatientId, (DateTime?)s.AdmissionDate)).ToList());
            return View(stays);
        }

        private async Task<IActionResult> ShowAsync(int id, ResuscitationInput? input = null, string? problem = null)
        {
            if (!await Db.Patients.AnyAsync(p => p.Id == id)) return NotFound();
            await _chart.RequireAccessAsync(id);
            var decisions = await Db.ResuscitationDecisions.AsNoTracking().Where(d => d.PatientId == id).OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id).ToListAsync();
            var admitted = await Db.IPDAdmissions.AsNoTracking().Where(a => a.PatientId == id && a.Status == "Admitted").Select(a => (DateTime?)a.AdmissionDate).FirstOrDefaultAsync();
            ViewBag.PatientId = id;
            ViewBag.Status = CareDecisionService.Status(decisions, admitted, DateTime.Today);
            ViewBag.Documents = await Db.AdvanceCareDocuments.AsNoTracking().Where(d => d.PatientId == id).OrderBy(d => d.EndedAt != null).ThenByDescending(d => d.RecordedAt).ToListAsync();
            (ViewBag.Input, ViewBag.Problem) = (input, problem);
            return View("Patient", decisions);
        }

        [HttpGet]
        public Task<IActionResult> Patient(int id) => ShowAsync(id);

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Decide(ResuscitationInput input)
        {
            // What was typed stays on the page when something is missing.
            try { await _care.DecideAsync(input); }
            catch (ClinicalException problem) when (problem is not ChartRestrictedException) { return await ShowAsync(input.PatientId, input, problem.Message); }
            TempData["SuccessMessage"] = "The decision is recorded. It is shown at the top of every page of this patient.";
            return LocalRedirect($"/CareDecisions/Patient/{input.PatientId}");
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Withdraw(int id, string? reason) => Do(() => _care.WithdrawAsync(id, reason), "The decision was withdrawn.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AddDocument(AdvanceCareDocument input) => Do(() => _care.AddDocumentAsync(input), "Saved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> EndDocument(int id, string? reason) => Do(() => _care.EndDocumentAsync(id, reason), "The document does not count any more.");
    }

    [Authorize(Roles = Readers)]
    public class DoseLimitsController : ClinicalController
    {
        private const string Readers = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist", Experts = "Doctor,Pharmacist";
        private readonly DoseLimitService _limits;
        private readonly DecisionSupportService _support;
        public DoseLimitsController(DoseLimitService limits, DecisionSupportService support) => (_limits, _support) = (limits, support);

        [HttpGet]
        public async Task<IActionResult> Index(bool all = false)
        {
            var list = await Db.DoseLimits.AsNoTracking().OrderBy(l => l.Substance).ThenBy(l => l.Id).ToListAsync();
            var medicines = await Db.Medicines.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).Select(m => new { m.Name, m.Strength, m.GenericName }).ToListAsync();
            var inForce = list.Where(l => l.Status == DoseLimit.Approved).ToList();
            ViewBag.Without = medicines.Where(m => !inForce.Any(l => Dosing.IsFor(l, $"{m.Name} {m.Strength}", m.GenericName))).Select(m => $"{m.Name} {m.Strength}".Trim()).ToList();
            ViewBag.Total = medicines.Count;
            ViewBag.InForce = inForce.Count;
            ViewBag.Tests = await Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.KidneyTest = int.TryParse(await Db.Settings.Where(s => s.Key == DecisionSupportService.KidneyTest).Select(s => s.Value).FirstOrDefaultAsync(), out var t) ? t : 0;
            ViewBag.All = all;
            return View(all ? list : list.Where(l => l.Status is DoseLimit.Draft or DoseLimit.Approved).ToList());
        }

        [HttpGet, Authorize(Roles = Experts)]
        public async Task<IActionResult> Propose(int? from)
        {
            var old = from == null ? null : await Db.DoseLimits.AsNoTracking().FirstOrDefaultAsync(l => l.Id == from && l.Status == DoseLimit.Approved);
            if (old != null) old.ReplacesId = old.Id;
            return View(old ?? new DoseLimit());
        }

        [HttpPost, Authorize(Roles = Experts)]
        public async Task<IActionResult> Propose(DoseLimit input)
        {
            // The fields that are not on the form are not asked for; the service checks the rest.
            foreach (var key in ModelState.Where(s => s.Value!.Errors.Count > 0 && s.Value.RawValue == null).Select(s => s.Key).ToList()) ModelState.Remove(key);
            string? problem = ModelState.Where(s => s.Value!.Errors.Count > 0 && s.Value.AttemptedValue?.Length > 0).Any() ? "One of the values is not a number." : null;
            try { if (problem == null) return LocalRedirect("/DoseLimits/Limit/" + await _limits.ProposeAsync(input)); }
            catch (ClinicalException ex) { problem = ex.Message; }
            ViewBag.Problem = problem;
            return View(input);
        }

        /// <summary>One limit, with a trial that runs the same comparison as a real order.</summary>
        [HttpGet]
        public async Task<IActionResult> Limit(int id, string? dose, string? strength, string? route, int? times, decimal? weight, decimal? kidney, int? years, int? months)
        {
            var limit = await Db.DoseLimits.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
            if (limit == null) return NotFound();
            if (!string.IsNullOrWhiteSpace(dose))
                ViewBag.Trial = Dosing.Check(new[] { limit }, new DoseCase(limit.Substance, limit.Substance, strength ?? "", dose, string.IsNullOrEmpty(route) ? limit.Route : route, times), new DosePatient(weight, kidney, years == null && months == null ? null : (years ?? 0) * 12 + (months ?? 0)));
            return View(limit);
        }

        [HttpPost, Authorize(Roles = Experts), Extensions.OneAtATime("DoseLimits")]
        public Task<IActionResult> Decide(int id, bool approve, DateTime? reviewOn, string? note) => Do(() => _limits.DecideAsync(id, approve, reviewOn, note), approve ? "The limit is approved. Every new order is compared with it." : "The limit was rejected.", $"/DoseLimits/Limit/{id}");

        [HttpPost, Authorize(Roles = Experts), Extensions.OneAtATime("DoseLimits")]
        public Task<IActionResult> End(int id, string? reason) => Do(() => _limits.EndAsync(id, reason), "The limit is out of use.", $"/DoseLimits/Limit/{id}");

        [HttpPost, Authorize(Roles = Experts)]
        public Task<IActionResult> KidneyTest(int testId) => Do(() => _limits.SetKidneyTestAsync(testId), "Saved.");

        [HttpGet]
        public async Task<IActionResult> Patient(int id) => await Db.Patients.AnyAsync(p => p.Id == id) ? View(await _limits.PageAsync(id)) : NotFound();

        [HttpPost, Authorize(Roles = "Doctor,Nurse,Pharmacist")]
        public async Task<IActionResult> AddKidney(int patientId, decimal? value, DateTime? measuredOn, string? method)
        {
            if (value == null) throw new ClinicalException("Enter the kidney value as a number.");
            var alerts = await _limits.AddKidneyAsync(patientId, value.Value, measuredOn, method);
            TempData["SuccessMessage"] = "Kidney value saved.";
            if (alerts > 0) TempData["WarningMessage"] = $"{alerts} dose alert(s) were raised for medicines this patient gets now.";
            return LocalRedirect($"/DoseLimits/Patient/{patientId}");
        }

        [HttpPost, Authorize(Roles = "Doctor,Nurse,Pharmacist")]
        public Task<IActionResult> StrikeOut(int id, string? reason) => Do(() => _limits.StrikeOutKidneyAsync(id, reason), "The value was struck out.");
    }

    [Authorize(Roles = Readers)]
    public class DietController : ClinicalController
    {
        /// <summary>The role "Staff" stands for the kitchen: it sees the list, and nothing of the chart.</summary>
        private const string Readers = ClinicalRoles.Ward + ",Staff";
        private readonly DietService _diet;
        public DietController(DietService diet) => _diet = diet;

        [HttpGet]
        public async Task<IActionResult> Index(int? wardId = null)
        {
            ViewBag.WardId = wardId;
            ViewBag.Wards = await Db.Wards.AsNoTracking().Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            return View(await _diet.ListAsync(wardId));
        }

        private async Task<IActionResult> ShowAsync(int id, DietInput? input = null, string? problem = null)
        {
            if (!await Db.IPDAdmissions.AnyAsync(a => a.Id == id)) return NotFound();
            var row = await _diet.StayAsync(id);
            ViewBag.Orders = await Db.DietOrders.AsNoTracking().Where(o => o.IPDAdmissionId == id).OrderByDescending(o => o.StartAt).ThenByDescending(o => o.Id).ToListAsync();
            (ViewBag.Input, ViewBag.Problem) = (input, problem);
            return View("Stay", row);
        }

        [HttpGet, Authorize(Roles = ClinicalRoles.Ward)]
        public Task<IActionResult> Stay(int id) => ShowAsync(id);

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Order(DietInput input)
        {
            try { if (!ModelState.IsValid) throw new ClinicalException("One of the values is not a number or not a time."); await _diet.OrderAsync(input); }
            catch (ClinicalException problem) when (problem is not ChartRestrictedException) { return await ShowAsync(input.AdmissionId, input, problem.Message); }
            TempData["SuccessMessage"] = "The diet was ordered. The kitchen list shows it at once.";
            return LocalRedirect($"/Diet/Stay/{input.AdmissionId}");
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Cancel(int id, string? reason) => Do(() => _diet.CancelAsync(id, reason), "The planned change was taken back.");
    }
}
