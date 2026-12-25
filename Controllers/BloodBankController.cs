using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// Purpose: Contains application code for BloodBankController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Doctor,Nurse")]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Blood)]
    public class BloodBankController : Controller
    {
        private readonly IBloodBankService _bloodBankService;
        private readonly IPatientService _patientService;
        private readonly IAuditService _auditService;

        public BloodBankController(IBloodBankService bloodBankService, IPatientService patientService, IAuditService auditService)
        {
            _bloodBankService = bloodBankService;
            _patientService = patientService;
            _auditService = auditService;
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

        [HttpGet]
        public async Task<IActionResult> Issue()
        {
            ViewBag.Patients = await HttpContext.PatientChoicesAsync();
            ViewBag.Inventory = await _bloodBankService.GetStockForIssueAsync();
            return View(new BloodIssue());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Issue(BloodIssue model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Patients = await HttpContext.PatientChoicesAsync();
                ViewBag.Inventory = await _bloodBankService.GetStockForIssueAsync();
                return View(model);
            }

            try
            {
                var created = await _bloodBankService.IssueBloodAsync(model);
                await _auditService.LogActivityAsync(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    "CREATE",
                    "BloodIssue",
                    created.Id.ToString(),
                    null,
                    $"Patient: {created.PatientId}, Group: {created.BloodGroup}, Units: {created.UnitsIssued}");

                TempData["SuccessMessage"] = "Blood issued and billing entry created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.ForUser());
                ViewBag.Patients = await HttpContext.PatientChoicesAsync();
                ViewBag.Inventory = await _bloodBankService.GetStockForIssueAsync();
                return View(model);
            }
        }
    }
}
