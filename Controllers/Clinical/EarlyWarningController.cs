using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: The list of patients by early warning score, the scale of one patient, and the scales with their approval.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ClinicalRoles.Ward)]
    public class EarlyWarningController : ClinicalController
    {
        private const string Authors = AppRoles.Managers + "," + ClinicalRoles.Doctor;
        private readonly EarlyWarningService _warning;
        public EarlyWarningController(EarlyWarningService warning) => _warning = warning;

        [HttpGet]
        public async Task<IActionResult> Index(int? wardId = null)
        {
            var list = await _warning.PatientsAsync(wardId);
            var ids = list.Select(w => w.Patient.Id).ToList();
            ViewBag.WardId = wardId;
            ViewBag.Wards = await Db.Wards.AsNoTracking().Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            ViewBag.InUse = await _warning.InUseAsync();
            ViewBag.Restricted = (await Db.PatientRestrictions.AsNoTracking().Where(r => r.IsActive && ids.Contains(r.PatientId)).Select(r => r.PatientId).ToListAsync()).ToHashSet();
            return View(list);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Choose(int admissionId, string? scale, string? reason) =>
            Do(() => _warning.ChooseAsync(admissionId, scale, scale == "-", reason), scale == "-" ? "This patient gets no early warning score during the stay." : "The scale of this patient was set. It is used from the next observations.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> EndChoice(int admissionId) => Do(() => _warning.EndChoiceAsync(admissionId), "The scale for the age is used again from the next observations.");

        // ── Scales ──
        [HttpGet, Authorize(Roles = Authors)]
        public async Task<IActionResult> Scales() => View(await Db.EarlyWarningScales.AsNoTracking().OrderBy(s => s.Name).ThenByDescending(s => s.VersionNumber).ToListAsync());

        [HttpGet, Authorize(Roles = Authors)]
        public async Task<IActionResult> Scale(int id, VitalSign values, bool tried = false)
        {
            var scale = await Db.EarlyWarningScales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (scale == null) return NotFound();
            ViewBag.Values = tried ? values : null;
            ViewBag.Result = tried ? EarlyWarningService.Calculate(EarlyWarningService.Read(scale), values) : null;
            ViewBag.IsInUse = (await _warning.InUseAsync()).Any(s => s.Id == id);
            return View(scale);
        }

        /// <summary>An empty form, or the values of an earlier version to change.</summary>
        [HttpGet, Authorize(Roles = Authors)]
        public async Task<IActionResult> Propose(int? from)
        {
            var input = new WarningScaleInput();
            var scale = from == null ? null : await Db.EarlyWarningScales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == from);
            if (scale != null)
            {
                var d = EarlyWarningService.Read(scale);
                input.Name = scale.Name;
                input.FromYears = Math.Round(scale.FromMonths / 12m, 2);
                input.BelowYears = scale.BelowMonths == null ? null : Math.Round(scale.BelowMonths.Value / 12m, 2);
                input.OnlyWhenChosen = scale.OnlyWhenChosen;
                input.Points = d.Measurements.ToDictionary(m => m.Key, m => (string?)EarlyWarningService.WriteBands(m.Value));
                input.OxygenPoints = d.OxygenPoints;
                input.Consciousness = d.Consciousness.ToDictionary(c => c.Key, c => (int?)c.Value);
                input.Steps = d.Steps.Select(s => new WarningStepInput { FromTotal = s.FromTotal, FromSingle = s.FromSingle, Name = s.Name, Severity = s.Severity, Instruction = s.Instruction, RepeatMinutes = s.RepeatMinutes, AnswerMinutes = s.AnswerMinutes, DoctorAnswers = s.DoctorAnswers }).ToList();
                input.Source = scale.SourceReference;
            }
            return View(input);
        }

        [HttpPost, Authorize(Roles = Authors)]
        public async Task<IActionResult> Propose(WarningScaleInput input)
        {
            try
            {
                if (ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault() is { } wrong) throw new ClinicalException(wrong.ErrorMessage);
                var id = await _warning.ProposeAsync(input);
                TempData["SuccessMessage"] = "The draft was saved. Try it, then a second doctor must approve it.";
                return RedirectToAction(nameof(Scale), new { id });
            }
            catch (ClinicalException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return View(input);
            }
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Approve(int id, string? authority, DateTime? reviewOn, string? note) => Do(() => _warning.ApproveAsync(id, authority, reviewOn, note), "The scale is approved and in use.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Reject(int id, string? note) => Do(() => _warning.RejectAsync(id, note), "The draft was rejected.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> EndScale(int id, string? reason) => Do(() => _warning.EndAsync(id, reason), "The scale is out of use. New observations get no score from it.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RollBack(int id, string? reason) => Do(() => _warning.RollBackAsync(id, reason), "The earlier version is in use again.", "/EarlyWarning/Scales");
    }
}
