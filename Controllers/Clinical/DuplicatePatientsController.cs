using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages for administrators: records that may belong to one person, comparison, merge and the way back.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = AppRoles.Managers)]
    public class DuplicatePatientsController : ClinicalController
    {
        private const int PageSize = 25;
        private readonly PatientIdentityService _identity;
        public DuplicatePatientsController(PatientIdentityService identity) => _identity = identity;

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            var pairs = await _identity.PairsAsync();
            var pages = Math.Max(1, (pairs.Count + PageSize - 1) / PageSize);
            page = Math.Clamp(page, 1, pages);
            ViewBag.Page = page; ViewBag.Pages = pages; ViewBag.Total = pairs.Count;
            ViewBag.Merges = await Db.PatientMerges.AsNoTracking().Include(m => m.KeptPatient).Include(m => m.RemovedPatient).OrderByDescending(m => m.Id).Take(50).ToListAsync();
            return View(pairs.Skip((page - 1) * PageSize).Take(PageSize).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Compare(int keep, int close) => View(await _identity.PreviewAsync(keep, close));

        [HttpPost]
        public async Task<IActionResult> Merge(int keep, int close, string? reason, bool compared)
        {
            var merge = await _identity.MergeAsync(keep, close, reason, compared);
            TempData["SuccessMessage"] = $"The records are one now. {merge.MovedCount} records were moved.";
            return RedirectToAction(nameof(Details), new { id = merge.Id });
        }

        [HttpPost]
        public Task<IActionResult> NotSame(int first, int second, string? reason) =>
            Do(() => _identity.NotSameAsync(first, second, reason), "Saved. This pair is not shown again.", Url.Action(nameof(Index)));

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var merge = await Db.PatientMerges.AsNoTracking().Include(m => m.KeptPatient).Include(m => m.RemovedPatient).FirstOrDefaultAsync(m => m.Id == id);
            if (merge == null) return NotFound();
            ViewBag.Late = merge.UndoneAt == null ? await _identity.LateCountAsync(merge.RemovedPatientId) : 0;
            return View(merge);
        }

        [HttpPost]
        public async Task<IActionResult> MoveLate(int id)
        {
            var count = await _identity.MoveLateAsync(id);
            TempData["SuccessMessage"] = $"{count} records were moved to the kept record.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public Task<IActionResult> Undo(int id, string? reason) => Do(() => _identity.UndoAsync(id, reason), "The merge was taken back. Both records are open again.", Url.Action(nameof(Details), new { id }));
    }
}
