using Microsoft.EntityFrameworkCore;
﻿using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// Purpose: Contains application code for RadiologyController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Doctor,Radiologist")]
    public class RadiologyController : Controller
    {
        private readonly IRadiologyService _radiologyService;
        private readonly IPatientService _patientService;
        private readonly IAuditService _auditService;
        private readonly IFileService _fileService;

        public RadiologyController(IRadiologyService radiologyService, IPatientService patientService, IAuditService auditService, IFileService fileService)
        {
            _radiologyService = radiologyService;
            _patientService = patientService;
            _auditService = auditService;
            _fileService = fileService;
        }

        // ======== Radiology Test Management ========

        public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
        {
            if (pageSize < 1) pageSize = 10;
            if (page < 1) page = 1;
            var allTests = await _radiologyService.GetAllRadiologyTestsAsync();
            var tests = allTests
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.TotalPages = (int)Math.Ceiling(allTests.Count() / (double)pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalRecords = allTests.Count();

            return View(tests);
        }

        public async Task<IActionResult> Dashboard([FromServices] MedyxHMS.Data.ApplicationDbContext db)
        {
            var results = db.RadiologyResults.AsNoTracking();
            var tests = (await _radiologyService.GetAllRadiologyTestsAsync()).ToList();

            DateTime today = DateTime.Today, tomorrow = today.AddDays(1);
            var critical = results.Where(r => r.Status == "Completed" && r.Impression != null && r.Impression != "" && !r.Impression.Contains("unremarkable") && !r.Impression.Contains("normal") && !r.Impression.Contains("no abnormality"));

            var testsByCategory = tests
                .GroupBy(t => t.Category)
                .ToDictionary(g => g.Key, g => g.Count());

            var resultsByStatus = (await results.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync()).ToDictionary(g => g.Key ?? "Unknown", g => g.Count);

            var criticalFindingsList = (await critical.Include(r => r.Patient).Include(r => r.RadiologyTest).OrderByDescending(r => r.ResultDate ?? r.OrderDate).Take(10).ToListAsync())
                .Select(r => new RadiologyResultDto
                {
                    Id = r.Id,
                    RadiologyTestId = r.RadiologyTestId,
                    PatientName = r.Patient != null ? $"{r.Patient.FirstName} {r.Patient.LastName}" : "Unknown",
                    TestName = r.RadiologyTest != null ? r.RadiologyTest.TestName : "Unknown",
                    TestDate = r.OrderDate,
                    Findings = r.Findings,
                    Impression = r.Impression,
                    Status = r.Status,
                    ImagePath = r.ImagePath,
                    ResultDate = r.ResultDate ?? r.OrderDate,
                    PerformedBy = r.PerformedBy,
                    ReviewedBy = r.VerifiedBy,
                    Notes = r.Notes
                })
                .ToList();

            var viewModel = new RadiologyDashboardViewModel
            {
                TodayTests = await results.CountAsync(r => r.OrderDate >= today && r.OrderDate < tomorrow),
                PendingTests = resultsByStatus.Where(s => s.Key != "Completed" && s.Key != "Cancelled").Sum(s => s.Value),
                CompletedToday = await results.CountAsync(r => r.Status == "Completed" && r.ResultDate >= today && r.ResultDate < tomorrow),
                CriticalFindings = await critical.CountAsync(),
                CriticalFindingsList = criticalFindingsList,
                TestsByCategory = testsByCategory,
                ResultsByStatus = resultsByStatus
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult CreateTest()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateTest(RadiologyTest model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var newTest = await _radiologyService.CreateRadiologyTestAsync(model);
                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Create", "RadiologyTest", newTest.Id.ToString(), null, $"Test: {newTest.TestName}");
                TempData["SuccessMessage"] = $"Radiology test '{newTest.TestName}' created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error creating radiology test: {ex.ForUser()}");
                return View(model);
            }
        }

        [HttpGet]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.RadiologyTest))]
        public async Task<IActionResult> EditTest(int id)
        {
            var test = await _radiologyService.GetRadiologyTestByIdAsync(id);
            if (test == null)
                return NotFound();

            return View(test);
        }

        [HttpPost]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.RadiologyTest))]
        public async Task<IActionResult> EditTest(int id, RadiologyTest model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var existingTest = await _radiologyService.GetRadiologyTestByIdAsync(id);
                var oldValues = $"Category: {existingTest.Category}, Price: {existingTest.Price}, RequiresContrast: {existingTest.RequiresContrast}";

                var updatedTest = await _radiologyService.UpdateRadiologyTestAsync(model);
                var newValues = $"Category: {updatedTest.Category}, Price: {updatedTest.Price}, RequiresContrast: {updatedTest.RequiresContrast}";

                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Update", "RadiologyTest", id.ToString(), oldValues, newValues);
                TempData["SuccessMessage"] = $"Radiology test '{updatedTest.TestName}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating radiology test: {ex.ForUser()}");
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTest(int id)
        {
            try
            {
                var test = await _radiologyService.GetRadiologyTestByIdAsync(id);
                if (test == null)
                    return NotFound();

                var deleted = await _radiologyService.DeleteRadiologyTestAsync(id);
                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, deleted ? "Delete" : "Deactivate", "RadiologyTest", id.ToString(), $"Test: {test.TestName}", null);
                TempData["SuccessMessage"] = deleted
                    ? $"Radiology test '{test.TestName}' deleted successfully!"
                    : $"'{test.TestName}' has been ordered for patients, so their results must stay. The test was switched off instead of deleted.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting radiology test: {ex.ForUser()}";
                return RedirectToAction(nameof(Index));
            }
        }

        // ======== Radiology Results Management ========

        public async Task<IActionResult> Results([FromServices] MedyxHMS.Data.ApplicationDbContext db, int page = 1, int pageSize = 10, string status = "All")
        {
            var query = db.RadiologyResults.AsNoTracking().Include(r => r.Patient).Include(r => r.RadiologyTest).Where(r => status == "All" || r.Status == status);
            var (paginatedResults, info) = await query.OrderByDescending(r => r.CreatedDate).ThenByDescending(r => r.Id).PageAsync(page, pageSize);
            ViewBag.TotalRecords = info.Total;
            ViewBag.CurrentPage = info.Page;
            ViewBag.PageSize = info.Size;
            ViewBag.CurrentStatus = status;

            return View(paginatedResults);
        }

        [HttpGet]
        public async Task<IActionResult> OrderTest()
        {
            var patients = await HttpContext.PatientChoicesAsync();
            var tests = await _radiologyService.GetActiveRadiologyTestsAsync();

            ViewBag.Patients = patients;
            ViewBag.Tests = tests;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> OrderTest(RadiologyResult model)
        {
            if (!ModelState.IsValid)
            {
                var patients = await HttpContext.PatientChoicesAsync();
                var tests = await _radiologyService.GetActiveRadiologyTestsAsync();
                ViewBag.Patients = patients;
                ViewBag.Tests = tests;
                return View(model);
            }

            try
            {
                model.OrderDate = DateTime.Now;
                var newResult = await _radiologyService.CreateRadiologyResultAsync(model);
                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Create", "RadiologyResult", newResult.Id.ToString(), null, $"OrderNumber: {newResult.OrderNumber}");
                TempData["SuccessMessage"] = $"Radiology test ordered successfully! Order #: {newResult.OrderNumber}";
                return RedirectToAction(nameof(Results));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error ordering radiology test: {ex.ForUser()}");
                var patients = await HttpContext.PatientChoicesAsync();
                var tests = await _radiologyService.GetActiveRadiologyTestsAsync();
                ViewBag.Patients = patients;
                ViewBag.Tests = tests;
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> ResultDetails(int id)
        {
            var result = await _radiologyService.GetRadiologyResultByIdAsync(id);
            if (result == null)
                return NotFound();

            return View(result);
        }

        [HttpGet]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.RadiologyResult))]
        public async Task<IActionResult> EditResult(int id)
        {
            var result = await _radiologyService.GetRadiologyResultByIdAsync(id);
            if (result == null)
                return NotFound();
            if (await _radiologyService.IsReportAuthorisedAsync(id))
            {
                if (!User.IsInRole("Radiologist"))
                {
                    TempData["ErrorMessage"] = "This report is authorised and locked. Only a radiologist can correct it.";
                    return RedirectToAction(nameof(ResultDetails), new { id });
                }
                ViewBag.Authorised = true;
            }

            return View(result);
        }

        [HttpPost]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.RadiologyResult))]
        public async Task<IActionResult> EditResult(int id, RadiologyResult model, [FromServices] MedyxHMS.Services.Clinical.OperationsService operations)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var existingResult = await _radiologyService.GetRadiologyResultByIdAsync(id);
                var oldValues = $"Status: {existingResult.Status}, Impression: {existingResult.Impression}";

                if (await _radiologyService.IsReportAuthorisedAsync(id)) await operations.WithdrawAuthorisationAsync(id);
                var updatedResult = await _radiologyService.UpdateRadiologyResultAsync(model);
                var newValues = $"Status: {updatedResult.Status}, Impression: {updatedResult.Impression}";

                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Update", "RadiologyResult", id.ToString(), oldValues, newValues);
                TempData["SuccessMessage"] = "Radiology result updated successfully!";
                return RedirectToAction(nameof(ResultDetails), new { id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating radiology result: {ex.ForUser()}");
                return View(model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateResultStatus(int id, string status)
        {
            try
            {
                var success = await _radiologyService.UpdateRadiologyResultStatusAsync(id, status);
                if (success)
                {
                    await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Update", "RadiologyResult", id.ToString(), null, $"Status updated to: {status}");
                    return Json(new { success = true, message = "Status updated successfully!" });
                }
                return Json(new { success = false, message = "Radiology result not found!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.ForUser()}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteResult(int id)
        {
            try
            {
                var result = await _radiologyService.GetRadiologyResultByIdAsync(id);
                if (result == null)
                    return NotFound();

                await _radiologyService.DeleteRadiologyResultAsync(id);
                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Delete", "RadiologyResult", id.ToString(), $"OrderNumber: {result.OrderNumber}", null);
                TempData["SuccessMessage"] = "Radiology result deleted successfully!";
                return RedirectToAction(nameof(Results));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error deleting radiology result: {ex.ForUser()}";
                return RedirectToAction(nameof(Results));
            }
        }

        // ======== Image Management ========

        [HttpPost]
        public async Task<IActionResult> UploadImage(int radiologyResultId, IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return Json(new { success = false, message = "No image file selected!" });

            try
            {
                var result = await _radiologyService.GetRadiologyResultByIdAsync(radiologyResultId);
                if (result == null)
                    return Json(new { success = false, message = "Radiology result not found!" });

                if (await _radiologyService.IsReportAuthorisedAsync(radiologyResultId))
                    return Json(new { success = false, message = "This report is authorised and locked. Only a radiologist can correct it." });
                var imagePath = await _fileService.UploadFileAsync(imageFile, "radiology-images");
                result.ImagePath = imagePath;
                await _radiologyService.UpdateRadiologyResultAsync(result);

                await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Update", "RadiologyResult", radiologyResultId.ToString(), null, $"Image uploaded: {imagePath}");

                return Json(new { success = true, message = "Image uploaded successfully!", imagePath });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error uploading image: {ex.ForUser()}" });
            }
        }

        // ======== AJAX Methods ========

        [HttpGet]
        public async Task<JsonResult> GetPatientRadiologyResults(int patientId)
        {
            var results = await _radiologyService.GetRadiologyResultsByPatientAsync(patientId);
            return Json(results.Select(r => new
            {
                r.Id,
                r.OrderNumber,
                TestName = r.RadiologyTest?.TestName,
                r.OrderDate,
                r.Status,
                r.Impression
            }));
        }

        [HttpGet]
        public async Task<JsonResult> GetPendingCount()
        {
            var count = await _radiologyService.GetPendingRadiologyTestsCountAsync();
            return Json(new { count });
        }

        [HttpGet]
        public async Task<JsonResult> GetTestsByCategory(string category)
        {
            var tests = await _radiologyService.SearchRadiologyTestsByCategoryAsync(category);
            return Json(tests.Select(t => new 
            { 
                t.Id, 
                t.TestName, 
                t.Price,
                t.RequiresContrast,
                t.SpecialInstructions
            }));
        }
    }
}
