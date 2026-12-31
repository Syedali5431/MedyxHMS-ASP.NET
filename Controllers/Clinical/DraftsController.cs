using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Purpose: Drafts of notes: ask, wait, compare and take over. The panel on the note and discharge forms uses these addresses.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,Doctor")]
    public class DraftsController : ClinicalController
    {
        private readonly DraftService _drafts;
        public DraftsController(DraftService drafts) => _drafts = drafts;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.On = await _drafts.SwitchedOnAsync();
            ViewBag.Local = _drafts.ModelIsLocal;
            ViewBag.Model = _drafts.ModelName;
            ViewBag.ApprovedBy = await _drafts.ApprovedByAsync();
            ViewBag.KeepDays = await _drafts.KeepDaysAsync();
            return View(await _drafts.ListAsync());
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public Task<IActionResult> Rules(bool on, string? approvedBy, int keepDays) => Do(() => _drafts.SaveRulesAsync(on, approvedBy, keepDays), "Saved.");

        /// <summary>The panel reads a message; it cannot follow a page.</summary>
        private async Task<IActionResult> Answer(Func<Task<object>> work)
        {
            try { return Json(await work()); }
            catch (ClinicalException problem) { return BadRequest(new { problem = problem.Message }); }
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Start(string? kind, int patientId, string? encounterType, int? encounterId) =>
            Answer(async () => new { id = await _drafts.StartAsync(kind, patientId, encounterType, encounterId) });

        [HttpGet, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> State(int id) => Answer(async () =>
        {
            Response.Headers.CacheControl = "no-store";
            var v = await _drafts.OpenAsync(id);
            if (v.Draft.Status != Models.NoteDraft.Ready) return new { status = v.Draft.Status, problem = v.Draft.Problem };
            var facts = v.Facts.ToDictionary(f => f.Number, f => f.Text);
            return new
            {
                status = v.Draft.Status,
                model = v.Draft.ModelName,
                lines = v.Lines.Select((l, i) => new { number = i, text = l.Text, look = l.Look, leftOut = l.LeftOut, sources = l.Facts.Select(n => facts[n]) }),
                missing = DraftChecker.NotMentioned(v.Facts, v.Lines).Select(f => new { text = f.Text, important = f.Important, sent = f.Sent })
            };
        });

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Take(int id, int[] lines) => Answer(async () => new { text = await _drafts.TakeAsync(id, lines) });
    }
}
