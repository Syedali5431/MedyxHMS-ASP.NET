using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Blood bank: stock per group, bags, blood groups and cross-matches, issue, transfusions and reactions.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = BloodSafetyService.Everyone)]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Blood)]
    public class BloodBankController : ClinicalController
    {
        private readonly IBloodBankService _bloodBankService;
        private readonly BloodSafetyService _blood;

        public BloodBankController(IBloodBankService bloodBankService, BloodSafetyService blood)
        {
            _bloodBankService = bloodBankService;
            _blood = blood;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? bloodGroup = null)
        {
            ViewBag.Issues = await _bloodBankService.GetBloodIssuesAsync();
            var inventory = await _bloodBankService.GetBloodInventoryAsync();
            if (!string.IsNullOrWhiteSpace(bloodGroup))
            {
                inventory = inventory.Where(i => i.BloodGroup != null && i.BloodGroup.Equals(bloodGroup, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            ViewBag.FilterBloodGroup = bloodGroup;
            return View(inventory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInventory(string bloodGroup, int unitsAvailable, int minimumLevel = 5, int? id = null)
        {
            try
            {
                await _bloodBankService.UpsertInventoryAsync(bloodGroup, unitsAvailable, minimumLevel, id);
                TempData["SuccessMessage"] = $"Inventory updated for {bloodGroup}.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.ForUser();
            }

            return RedirectToAction(nameof(Index));
        }

        // ── Bags ──
        [HttpGet]
        public async Task<IActionResult> Units(string? status = null, string? bloodGroup = null)
        {
            await _blood.ReleaseExpiredAsync();
            var units = Db.BloodUnits.AsNoTracking().Include(u => u.ReservedForPatient).AsQueryable();
            units = string.IsNullOrEmpty(status) ? units.Where(u => u.Status == BloodUnit.Available || u.Status == BloodUnit.Reserved) : status == "All" ? units : units.Where(u => u.Status == status);
            if (!string.IsNullOrEmpty(bloodGroup)) units = units.Where(u => u.BloodGroup == bloodGroup);
            ViewBag.Status = status;
            ViewBag.Group = bloodGroup;
            return View(await units.OrderBy(u => u.ExpiresOn).ThenBy(u => u.BagNumber).Take(500).ToListAsync());
        }

        [HttpPost, Authorize(Roles = BloodSafetyService.Keepers)]
        public Task<IActionResult> AddUnit([Bind("BagNumber,BloodGroup,Component,VolumeMl,ExpiresOn,Source")] BloodUnit unit, bool alreadyCounted) => Do(() => _blood.AddUnitAsync(unit, alreadyCounted), "Bag added.");

        [HttpPost, Authorize(Roles = BloodSafetyService.Keepers)]
        public Task<IActionResult> DiscardUnit(int id, string? reason) => Do(() => _blood.DiscardUnitAsync(id, reason), "Bag discarded and taken out of the stock.");

        [HttpPost, Authorize(Roles = BloodSafetyService.Keepers)]
        public Task<IActionResult> ReleaseUnit(int id) => Do(() => _blood.ReleaseReservationAsync(id), "The bag is free for other patients again.");

        // ── Blood groups and cross-matches ──
        [HttpGet]
        public async Task<IActionResult> Tests(int? patientId = null)
        {
            await _blood.ReleaseExpiredAsync();
            ViewBag.Patient = patientId == null ? null : await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId && p.IsActive);
            var group = patientId == null ? null : (await _blood.ConfirmedGroupAsync(patientId.Value))?.BloodGroup;
            ViewBag.Group = group;
            var today = DateTime.Today;
            var free = group == null ? new List<BloodUnit>() : await Db.BloodUnits.AsNoTracking().Where(u => u.ExpiresOn >= today && (u.Status == BloodUnit.Available || (u.Status == BloodUnit.Reserved && u.ReservedForPatientId == patientId))).OrderBy(u => u.ExpiresOn).ToListAsync();
            ViewBag.Units = free.Where(u => BloodRules.NeedsCrossMatch(u.Component) && BloodRules.Suits(u.Component, u.BloodGroup, group)).ToList();
            ViewBag.CrossMatches = await Db.BloodCrossMatches.AsNoTracking().Include(m => m.Patient).Include(m => m.BloodUnit).Where(m => patientId == null || m.PatientId == patientId).OrderByDescending(m => m.Id).Take(100).ToListAsync();
            return View(await Db.BloodGroupTests.AsNoTracking().Include(t => t.Patient).Where(t => patientId == null || t.PatientId == patientId)
                .OrderBy(t => t.Status == BloodGroupTest.Different ? 0 : t.Status == BloodGroupTest.Waiting ? 1 : 2).ThenByDescending(t => t.Id).Take(100).ToListAsync());
        }

        [HttpPost, Authorize(Roles = BloodSafetyService.Laboratory)]
        public Task<IActionResult> AddGroupTest(int patientId, string? sampleNumber, string? bloodGroup, string? antibodyScreen) =>
            Do(() => _blood.AddGroupTestAsync(patientId, sampleNumber, bloodGroup, antibodyScreen), "Blood group saved. It counts after a second person has confirmed it.");

        [HttpPost, Authorize(Roles = BloodSafetyService.Laboratory)]
        public async Task<IActionResult> ConfirmGroupTest(int id, string? bloodGroup)
        {
            if (await _blood.ConfirmGroupTestAsync(id, bloodGroup)) TempData["SuccessMessage"] = "Blood group confirmed.";
            else TempData["ErrorMessage"] = "The results differ. No blood may be given by group until a pathologist has settled this. Take a new sample.";
            return Back();
        }

        [HttpPost, Authorize(Roles = "Pathologist")]
        public Task<IActionResult> WithdrawGroupTest(int id, string? reason) => Do(() => _blood.WithdrawGroupTestAsync(id, reason), "The blood group test no longer counts.");

        [HttpPost, Authorize(Roles = BloodSafetyService.Laboratory)]
        public async Task<IActionResult> CrossMatch(int patientId, int unitId, string? sampleNumber, DateTime sampleTakenAt, string? result)
        {
            var match = await _blood.CrossMatchAsync(patientId, unitId, sampleNumber, sampleTakenAt, result);
            TempData["SuccessMessage"] = match.Result == BloodCrossMatch.Compatible ? $"Compatible. The bag is kept for this patient until {match.ValidUntil:dd-MMM-yyyy HH:mm}." : "Incompatible. This bag cannot be given to this patient.";
            return Back();
        }

        // ── Issue ──
        [HttpGet]
        public async Task<IActionResult> Issue(int? patientId = null)
        {
            await _blood.ReleaseExpiredAsync();
            ViewBag.Patient = patientId == null ? null : await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId && p.IsActive);
            var rows = new List<(BloodUnit Unit, string? Refusal)>();
            if (ViewBag.Patient != null)
            {
                ViewBag.Group = (await _blood.ConfirmedGroupAsync(patientId!.Value))?.BloodGroup;
                var today = DateTime.Today;
                foreach (var unit in await Db.BloodUnits.AsNoTracking().Where(u => u.ExpiresOn >= today && (u.Status == BloodUnit.Available || (u.Status == BloodUnit.Reserved && u.ReservedForPatientId == patientId))).OrderBy(u => u.ExpiresOn).Take(500).ToListAsync())
                {
                    // Bags that may never be given to this patient are not shown at all.
                    if (await _blood.RefusalAsync(unit, patientId.Value, true) != null) continue;
                    rows.Add((unit, await _blood.RefusalAsync(unit, patientId.Value, false)));
                }
            }
            return View(rows.OrderBy(r => r.Refusal == null ? 0 : 1).ToList());
        }

        [HttpPost]
        public async Task<IActionResult> Issue(int patientId, int[] unitIds, string? requestedBy, string? notes, bool emergency, string? emergencyReason)
        {
            var given = await _blood.IssueAsync(patientId, unitIds, requestedBy, notes, emergency, emergencyReason);
            TempData["SuccessMessage"] = $"{given.Count} bag(s) issued and billed.";
            return RedirectToAction(nameof(Transfusions));
        }

        // ── Transfusions ──
        [HttpGet]
        public async Task<IActionResult> Transfusions()
        {
            ViewBag.Checkers = (await _blood.CheckersAsync()).Where(u => u.Id != Me.Id).ToList();
            ViewBag.Reactions = await Db.TransfusionReactions.AsNoTracking().Include(r => r.Patient).Include(r => r.BloodTransfusion).ThenInclude(t => t.BloodUnit).OrderBy(r => r.Status == "Open" ? 0 : 1).ThenByDescending(r => r.Id).Take(100).ToListAsync();
            return View(await Db.BloodTransfusions.AsNoTracking().Include(t => t.Patient).Include(t => t.BloodUnit)
                .OrderBy(t => t.Status == BloodTransfusion.Running ? 0 : t.Status == BloodTransfusion.Issued ? 1 : 2).ThenByDescending(t => t.Id).Take(200).ToListAsync());
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> StartTransfusion(int id, string? patientNumber, string? bagNumber, string? secondUserId) => Do(() => _blood.StartAsync(id, patientNumber, bagNumber, secondUserId), "Checked by two people. The transfusion has started.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> EndTransfusion(int id, int? volumeMl, bool stopped, string? notes) => Do(() => _blood.EndAsync(id, volumeMl, stopped, notes), stopped ? "Transfusion stopped." : "Transfusion completed.");

        [HttpPost, Authorize(Roles = BloodSafetyService.Keepers)]
        public Task<IActionResult> ReturnBag(int id, bool keptCool, string? reason) => Do(() => _blood.ReturnAsync(id, keptCool, reason), "Bag returned. The charge stays on the bill until Billing corrects it.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> ReportReaction(int id, string? severity, string? signs, string? actionTaken, DateTime noticedAt, int? volumeMl) => Do(() => _blood.ReportReactionAsync(id, severity, signs, actionTaken, noticedAt, volumeMl), "Reaction reported. The care team and the laboratory have been told.");

        [HttpPost, Authorize(Roles = "Doctor,Pathologist")]
        public Task<IActionResult> CloseReaction(int id, string? conclusion) => Do(() => _blood.CloseReactionAsync(id, conclusion), "Investigation closed.");
    }
}
