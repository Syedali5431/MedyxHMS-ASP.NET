using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of the order sets: list, writing, approval, placing for a patient. The rules live in OrderSetService.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = OrderSetService.Readers)]
    [OneAtATime(OneAtATimeAttribute.OrderSets)]
    public class OrderSetsController : ClinicalController
    {
        private readonly OrderSetService _sets;
        private readonly ChartService _chart;
        public OrderSetsController(OrderSetService sets, ChartService chart)
        {
            _sets = sets;
            _chart = chart;
        }

        // ── Lists ──
        [HttpGet]
        public async Task<IActionResult> Index(int? patientId, string? encounterType, int? encounterId)
        {
            if (patientId > 0) await _chart.RequireAccessAsync(patientId.Value);
            ViewBag.PatientId = patientId > 0 ? patientId : null;
            ViewBag.EncounterType = encounterType;
            ViewBag.EncounterId = encounterId;
            ViewBag.Others = User.IsInRole("Nurse") ? new List<OrderSet>() : await Db.OrderSets.AsNoTracking().Include(s => s.Versions)
                .Where(s => !s.IsActive || s.Versions.Any(v => v.Status == OrderSetVersion.Draft || v.Status == OrderSetVersion.Waiting) || !s.Versions.Any(v => v.Status == OrderSetVersion.Approved)).OrderBy(s => s.Name).ToListAsync();
            return View(await _sets.InUseAsync());
        }

        /// <summary>A set with all its versions, and how often it was used.</summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var set = await Db.OrderSets.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (set == null) return NotFound();
            ViewBag.Versions = await Db.OrderSetVersions.AsNoTracking().Include(v => v.Lines).ThenInclude(l => l.LabTest).Include(v => v.Lines).ThenInclude(l => l.RadiologyTest).Include(v => v.Lines).ThenInclude(l => l.Medicine)
                .Where(v => v.OrderSetId == id).OrderByDescending(v => v.VersionNumber).ToListAsync();
            var since = DateTime.Today.AddDays(-90);
            ViewBag.Uses = await Db.OrderSetUses.CountAsync(u => u.OrderSetVersion.OrderSetId == id && u.PlacedAt >= since);
            // What is often left out shows the authors where the set does not fit.
            ViewBag.Left = await Db.OrderSetUseLines.Where(l => l.OrderSetUse.OrderSetVersion.OrderSetId == id && l.OrderSetUse.PlacedAt >= since && l.ClinicalOrderId == null)
                .GroupBy(l => l.OrderSetLineId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            ViewBag.Me = ((List<OrderSetVersion>)ViewBag.Versions).Where(_sets.Wrote).Select(v => v.Id).ToHashSet();
            return View(set);
        }

        // ── Writing ──
        [HttpGet, Authorize(Roles = ClinicalRoles.Doctor)]
        public IActionResult Create() => View(new OrderSetVersion());

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Create(string? name, string? purpose, string? source)
        {
            try
            {
                var version = await _sets.CreateAsync(name, purpose, source);
                TempData["SuccessMessage"] = "The draft was started. Add its lines now.";
                return RedirectToAction(nameof(Edit), new { id = version.Id });
            }
            catch (ClinicalException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return View(new OrderSetVersion { Name = name ?? "", Purpose = purpose ?? "", SourceReference = source ?? "" });
            }
        }

        [HttpGet, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Edit(int id)
        {
            var version = await _sets.VersionAsync(id);
            return version.Status == OrderSetVersion.Draft ? View(version) : RedirectToAction(nameof(Details), new { id = version.OrderSetId });
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Edit(int id, string? name, string? purpose, string? source) => Do(() => _sets.SaveHeadAsync(id, name, purpose, source), "Saved.", $"/OrderSets/Edit/{id}");

        private async Task<IActionResult> LineViewAsync(int versionId, OrderSetLine line)
        {
            var version = await _sets.VersionAsync(versionId);
            if (version.Status != OrderSetVersion.Draft) return RedirectToAction(nameof(Details), new { id = version.OrderSetId });
            var hospital = version.OrderSet.HospitalId;
            ViewBag.Version = version;
            ViewBag.LabTests = await Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.RadiologyTests = await Db.RadiologyTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.Medicines = await Db.Medicines.AsNoTracking().Where(m => m.IsActive && (hospital == null || m.HospitalId == null || m.HospitalId == hospital)).OrderBy(m => m.Name).ToListAsync();
            return View("Line", line);
        }

        [HttpGet, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Line(int id, int? lineId)
        {
            var line = lineId == null ? new OrderSetLine() : await Db.OrderSetLines.AsNoTracking().FirstOrDefaultAsync(l => l.Id == lineId && l.OrderSetVersionId == id);
            return line == null ? NotFound() : await LineViewAsync(id, line);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Line(int id, int lineId, string? orderType, string? priority, bool isPreselected, string? advice, int? labTestId, int? radiologyTestId, string? description,
            int? medicineId, string? dose, string? route, string? frequency, string? scheduleTimes, bool isPrn, int? durationDays, string? instructions)
        {
            var line = new OrderSetLine
            {
                Id = lineId, OrderType = orderType ?? "", Priority = priority ?? "", IsPreselected = isPreselected, Advice = advice ?? "", LabTestId = labTestId, RadiologyTestId = radiologyTestId, Description = description ?? "",
                MedicineId = medicineId, Dose = dose ?? "", Route = route ?? "", Frequency = frequency ?? "", ScheduleTimes = scheduleTimes ?? "", IsPrn = isPrn, DurationDays = durationDays, Instructions = instructions ?? ""
            };
            try
            {
                await _sets.SaveLineAsync(id, line);
                TempData["SuccessMessage"] = lineId == 0 ? "The line was added." : "The line was changed.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await LineViewAsync(id, line);
            }
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RemoveLine(int id, int lineId) => Do(() => _sets.RemoveLineAsync(id, lineId), "The line was removed.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> MoveUp(int id, int lineId) => Do(() => _sets.MoveUpAsync(id, lineId), "The line was moved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> NewVersion(int id, string? reason)
        {
            var version = await _sets.NewVersionAsync(id, reason);
            TempData["SuccessMessage"] = "A copy was made. The version in use stays in use until the copy is approved.";
            return RedirectToAction(nameof(Edit), new { id = version.Id });
        }

        // ── Approval ──
        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Submit(int id)
        {
            await _sets.SubmitAsync(id);
            TempData["SuccessMessage"] = "Sent for approval. A doctor who did not write on it must approve it.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Approve(int id, long seen, DateTime? reviewOn, string? note) => Do(() => _sets.ApproveAsync(id, seen, reviewOn, note), "Approved. The set can be used now.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> SendBack(int id, string? note) => Do(() => _sets.SendBackAsync(id, note), "The set is a draft again.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Withdraw(int id, string? reason)
        {
            await _sets.WithdrawAsync(id, reason);
            TempData["SuccessMessage"] = "The version was withdrawn.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Doctor")]
        public Task<IActionResult> Switch(int id, bool on, string? reason) => Do(() => _sets.SwitchAsync(id, on, reason), on ? "The set can be used again." : "The set cannot be used any more.");

        // ── Placing ──
        private void ShowPlacing(OrderSetVersion version, IReadOnlyDictionary<int, LineState> states)
        {
            ViewBag.Version = version;
            ViewBag.States = states;
        }

        [HttpGet, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Place(int id, int patientId, string? encounterType, int? encounterId)
        {
            if (patientId <= 0)
            {
                ViewBag.Version = await _sets.VersionAsync(id);
                return View("ChoosePatient", id);
            }
            var (version, form, states) = await _sets.OpenAsync(id, patientId, encounterType ?? EncounterTypes.Chart, encounterId);
            ShowPlacing(version, states);
            return View(form);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Place(SetPlacement form)
        {
            if (form.PatientId <= 0) throw new ClinicalException("Choose the patient.");
            try
            {
                var use = await _sets.PlaceAsync(form);
                TempData["SuccessMessage"] = User.IsInRole("Doctor") ? "The orders were placed." : "The orders were sent to the doctor for authorisation.";
                return RedirectToAction(nameof(Placed), new { id = use.Id });
            }
            catch (SetNotPlacedException ex)
            {
                // What was typed stays on the page.
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                form.Lines ??= new();
                ShowPlacing(await _sets.VersionAsync(form.VersionId), ex.Lines);
                return View(form);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Placed(int id)
        {
            var use = await Db.OrderSetUses.AsNoTracking().Include(u => u.OrderSetVersion).ThenInclude(v => v.OrderSet)
                .Include(u => u.Lines).ThenInclude(l => l.ClinicalOrder).Include(u => u.Lines).ThenInclude(l => l.OrderSetLine).ThenInclude(l => l.LabTest)
                .Include(u => u.Lines).ThenInclude(l => l.OrderSetLine).ThenInclude(l => l.RadiologyTest).Include(u => u.Lines).ThenInclude(l => l.OrderSetLine).ThenInclude(l => l.Medicine)
                .AsSplitQuery().FirstOrDefaultAsync(u => u.Id == id);
            if (use == null) return NotFound();
            await _chart.RequireAccessAsync(use.PatientId);
            return View(use);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Authorise(int id)
        {
            var (done, problems) = await _sets.AuthoriseAsync(id);
            if (done > 0) TempData["SuccessMessage"] = done == 1 ? "1 order was authorised." : $"{done} orders were authorised.";
            if (problems.Count > 0) TempData["ErrorMessage"] = "Not authorised: " + string.Join(" ", problems);
            return RedirectToAction(nameof(Placed), new { id });
        }
    }
}
