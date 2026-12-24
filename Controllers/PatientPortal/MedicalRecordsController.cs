using MedyxHMS.Extensions;
using MedyxHMS.DTOs;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// Purpose: Contains application code for MedicalRecordsController and its related runtime behavior.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal")]
    [Authorize(Roles = "Patient")]
    [Route("PatientPortal/[controller]/[action]")]
    public class MedicalRecordsController : Controller
    {
        private readonly IPatientPortalService _patientPortalService;
        private readonly IPrescriptionService _prescriptionService;
        private readonly IExportService _exportService;
        private MedyxHMS.Services.Privacy.ReleasedResults Released => HttpContext.RequestServices.GetRequiredService<MedyxHMS.Services.Privacy.ReleasedResults>();

        public MedicalRecordsController(
            IPatientPortalService patientPortalService,
            IPrescriptionService prescriptionService,
            IExportService exportService)
        {
            _patientPortalService = patientPortalService;
            _prescriptionService = prescriptionService;
            _exportService = exportService;
        }

        // GET: /PatientPortal/MedicalRecords/Index
        [HttpGet, HttpGet("/PatientPortal/MedicalRecords")]
        public async Task<IActionResult> Index(DateTime? startDate = null, DateTime? endDate = null, int page = 1, int pageSize = 10)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var records = await _patientPortalService.GetPatientMedicalRecordsAsync(patientId.Value.ToString(), startDate, endDate);

                var viewModel = new PatientPortalMedicalRecordsViewModel
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = records.Count(),
                    MedicalRecords = records
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(r => new PatientPortalMedicalRecordDto
                        {
                            Id = r.Id.ToString(),
                            RecordDate = r.RecordDate,
                            DoctorName = r.DoctorName,
                            Department = MedicalRecordService.TypeLabel(r.RecordType),
                            Diagnosis = r.Diagnosis,
                            Treatment = r.Treatment,
                            Prescription = r.Prescription?.ToString(),
                            Notes = r.Notes
                        })
                        .ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading medical records: {ex.ForUser()}";
                return View(new PatientPortalMedicalRecordsViewModel());
            }
        }

        // GET: /PatientPortal/MedicalRecords/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            var record = await _patientPortalService.GetMedicalRecordDetailsAsync(id);
            if (record == null)
            {
                return NotFound();
            }

            // Verify patient owns this record
            if (record.PatientId != patientId.Value)
            {
                return Forbid();
            }

            var viewModel = new PatientPortalMedicalRecordDetailsViewModel
            {
                MedicalRecord = new PatientPortalMedicalRecordDto
                {
                    Id = record.Id.ToString(),
                    RecordDate = record.RecordDate,
                    DoctorName = record.DoctorName,
                    Department = MedicalRecordService.TypeLabel(record.RecordType),
                    Diagnosis = record.Diagnosis,
                    Treatment = record.Treatment,
                    Prescription = record.Prescription?.ToString(),
                    Notes = record.Notes
                },
                Doctor = new PatientPortalDoctorDto
                {
                    Id = record.Doctor?.Id,
                    FirstName = record.Doctor?.FirstName,
                    LastName = record.Doctor?.LastName,
                    Department = string.Empty
                }
            };

            return View(viewModel);
        }

        // GET: /PatientPortal/MedicalRecords/Prescriptions
        public async Task<IActionResult> Prescriptions(int page = 1, int pageSize = 10)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var prescriptions = await _prescriptionService.GetPrescriptionsByPatientAsync(patientId.Value);

                var viewModel = new PatientPortalPrescriptionsViewModel
                {
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = prescriptions.Count(),
                    Prescriptions = prescriptions
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new PatientPortalPrescriptionDto
                        {
                            Id = p.Id,
                            MedicineName = p.Medicine?.Name ?? string.Empty,
                            Dosage = p.Dosage,
                            Frequency = p.Frequency,
                            Duration = p.Duration,
                            Quantity = p.Quantity,
                            UnitPrice = p.UnitPrice,
                            TotalPrice = p.TotalPrice,
                            Instructions = p.Instructions,
                            PrescribedDate = p.CreatedDate,
                            PharmacyBillNumber = p.PharmacyBill?.BillNumber ?? string.Empty,
                            BillStatus = p.PharmacyBill?.Status ?? string.Empty
                        })
                        .ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading prescriptions: {ex.ForUser()}";
                return View(new PatientPortalPrescriptionsViewModel());
            }
        }

        // GET: /MedicalRecords/LabResults
        public async Task<IActionResult> LabResults(DateTime? startDate = null, DateTime? endDate = null, int page = 1, int pageSize = 10)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var results = (IEnumerable<MedyxHMS.Models.LabResult>)await Released.LabsAsync(patientId.Value);

                if (startDate.HasValue)
                {
                    results = results.Where(r => (r.ResultDate ?? r.OrderDate) >= startDate.Value).ToList();
                }

                if (endDate.HasValue)
                {
                    results = results.Where(r => (r.ResultDate ?? r.OrderDate) <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate.Value)).ToList();
                }

                var viewModel = new PatientPortalTestResultsViewModel
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = results.Count(),
                    TestTypeFilter = "Pathology",
                    TestResults = results
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(r => new PatientPortalTestResultDto
                        {
                            Id = r.Id.ToString(),
                            TestName = r.LabTest?.TestName ?? string.Empty,
                            TestType = "Pathology",
                            TestDate = r.ResultDate ?? r.OrderDate,
                            Result = r.ResultValue,
                            Units = r.Unit,
                            ReferenceRange = r.NormalRange,
                            Status = string.IsNullOrWhiteSpace(r.Interpretation) ? r.Status : r.Interpretation,
                            Notes = r.Notes,
                            ReportPath = string.Empty
                        })
                        .ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading pathology results: {ex.ForUser()}";
                return View(new PatientPortalTestResultsViewModel { TestTypeFilter = "Pathology" });
            }
        }

        // GET: /MedicalRecords/RadiologyResults
        public async Task<IActionResult> RadiologyResults(DateTime? startDate = null, DateTime? endDate = null, int page = 1, int pageSize = 10)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var results = (IEnumerable<MedyxHMS.Models.RadiologyResult>)await Released.ImagingAsync(patientId.Value);

                if (startDate.HasValue)
                {
                    results = results.Where(r => (r.ResultDate ?? r.OrderDate) >= startDate.Value).ToList();
                }

                if (endDate.HasValue)
                {
                    results = results.Where(r => (r.ResultDate ?? r.OrderDate) <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate.Value)).ToList();
                }

                var viewModel = new PatientPortalTestResultsViewModel
                {
                    StartDate = startDate,
                    EndDate = endDate,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = results.Count(),
                    TestTypeFilter = "Radiology",
                    TestResults = results
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(r => new PatientPortalTestResultDto
                        {
                            Id = r.Id.ToString(),
                            TestName = r.RadiologyTest?.TestName ?? string.Empty,
                            TestType = "Radiology",
                            TestDate = r.ResultDate ?? r.OrderDate,
                            Result = r.Findings,
                            Units = string.Empty,
                            ReferenceRange = string.Empty,
                            Status = r.Status,
                            Notes = string.IsNullOrWhiteSpace(r.Impression) ? r.Notes : $"Impression: {r.Impression}" + (string.IsNullOrWhiteSpace(r.Notes) ? string.Empty : $" | Notes: {r.Notes}"),
                            ReportPath = r.ImagePath
                        })
                        .ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading radiology results: {ex.ForUser()}";
                return View(new PatientPortalTestResultsViewModel { TestTypeFilter = "Radiology" });
            }
        }

        private async Task<int?> ResolveCurrentPatientIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var patient = await _patientPortalService.GetPatientByIdAsync(userId);
            if (patient != null)
            {
                return patient.Id;
            }

            return int.TryParse(userId, out var parsedPatientId) ? parsedPatientId : null;
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReport(DateTime? startDate = null, DateTime? endDate = null, string format = "pdf")
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
                return LocalRedirect("/PatientPortal/Account/Login");

            var records = await _patientPortalService.GetPatientMedicalRecordsAsync(patientId.Value.ToString(), startDate, endDate);

            var headers = new[] { "Date", "Doctor", "Department", "Diagnosis", "Treatment" };
            var rows = records.Select(r => (IReadOnlyList<string>)new[]
            {
                r.RecordDate.ToString("yyyy-MM-dd"),
                r.DoctorName ?? string.Empty,
                MedicalRecordService.TypeLabel(r.RecordType),
                r.Diagnosis ?? string.Empty,
                r.Treatment ?? string.Empty
            }).ToList();

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if ((format ?? "pdf").Equals("excel", StringComparison.OrdinalIgnoreCase))
            {
                var excelBytes = _exportService.BuildExcel("Medical Records", headers, rows);
                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"medical_report_{stamp}.xlsx");
            }
            var bytes = _exportService.BuildPdfTable("Patient Medical Report", headers, rows);
            return File(bytes, "application/pdf", $"medical_report_{stamp}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPrescriptionsReport(string format = "pdf")
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
                return LocalRedirect("/PatientPortal/Account/Login");

            var prescriptions = await _prescriptionService.GetPrescriptionsByPatientAsync(patientId.Value);
            var headers = new[] { "Date", "Medicine", "Dosage", "Frequency", "Duration (days)", "Qty", "Amount" };
            var rows = prescriptions.Select(p => (IReadOnlyList<string>)new[]
            {
                p.CreatedDate.ToString("yyyy-MM-dd"),
                p.Medicine?.Name ?? string.Empty,
                p.Dosage ?? string.Empty,
                p.Frequency ?? string.Empty,
                p.Duration.ToString(),
                p.Quantity.ToString(),
                p.TotalPrice.ToString("0.00")
            }).ToList();

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if ((format ?? "pdf").Equals("excel", StringComparison.OrdinalIgnoreCase))
            {
                var excelBytes = _exportService.BuildExcel("Prescriptions", headers, rows);
                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"prescriptions_report_{stamp}.xlsx");
            }
            var bytes = _exportService.BuildPdfTable("Patient Prescription Report", headers, rows);
            return File(bytes, "application/pdf", $"prescriptions_report_{stamp}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadLabResultsReport(DateTime? startDate = null, DateTime? endDate = null, string format = "pdf")
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
                return LocalRedirect("/PatientPortal/Account/Login");

            var results = (IEnumerable<MedyxHMS.Models.LabResult>)await Released.LabsAsync(patientId.Value);
            if (startDate.HasValue)
                results = results.Where(r => (r.ResultDate ?? r.OrderDate) >= startDate.Value).ToList();
            if (endDate.HasValue)
                results = results.Where(r => (r.ResultDate ?? r.OrderDate) <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate.Value)).ToList();

            var headers = new[] { "Date", "Test", "Result", "Units", "Reference Range", "Status" };
            var rows = results.Select(r => (IReadOnlyList<string>)new[]
            {
                (r.ResultDate ?? r.OrderDate).ToString("yyyy-MM-dd"),
                r.LabTest?.TestName ?? string.Empty,
                r.ResultValue ?? string.Empty,
                r.Unit ?? string.Empty,
                r.NormalRange ?? string.Empty,
                (string.IsNullOrWhiteSpace(r.Interpretation) ? r.Status : r.Interpretation) ?? string.Empty
            }).ToList();

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if ((format ?? "pdf").Equals("excel", StringComparison.OrdinalIgnoreCase))
            {
                var excelBytes = _exportService.BuildExcel("Lab Results", headers, rows);
                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"pathology_report_{stamp}.xlsx");
            }
            var bytes = _exportService.BuildPdfTable("Patient Pathology Report", headers, rows);
            return File(bytes, "application/pdf", $"pathology_report_{stamp}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadRadiologyResultsReport(DateTime? startDate = null, DateTime? endDate = null, string format = "pdf")
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
                return LocalRedirect("/PatientPortal/Account/Login");

            var results = (IEnumerable<MedyxHMS.Models.RadiologyResult>)await Released.ImagingAsync(patientId.Value);
            if (startDate.HasValue)
                results = results.Where(r => (r.ResultDate ?? r.OrderDate) >= startDate.Value).ToList();
            if (endDate.HasValue)
                results = results.Where(r => (r.ResultDate ?? r.OrderDate) <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate.Value)).ToList();

            var headers = new[] { "Date", "Test", "Findings", "Impression", "Status" };
            var rows = results.Select(r => (IReadOnlyList<string>)new[]
            {
                (r.ResultDate ?? r.OrderDate).ToString("yyyy-MM-dd"),
                r.RadiologyTest?.TestName ?? string.Empty,
                r.Findings ?? string.Empty,
                r.Impression ?? string.Empty,
                r.Status ?? string.Empty
            }).ToList();

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if ((format ?? "pdf").Equals("excel", StringComparison.OrdinalIgnoreCase))
            {
                var excelBytes = _exportService.BuildExcel("Radiology Results", headers, rows);
                return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"radiology_report_{stamp}.xlsx");
            }
            var bytes = _exportService.BuildPdfTable("Patient Radiology Report", headers, rows);
            return File(bytes, "application/pdf", $"radiology_report_{stamp}.pdf");
        }
    }
}
