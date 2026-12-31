using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;
using AuthService = MedyxHMS.Services.Interfaces.IAuthorizationService;
using PatientDto = MedyxHMS.DTOs.PatientDto;
using AppointmentSummaryDto = MedyxHMS.ViewModels.AppointmentSummaryDto;

// Purpose: Contains application code for PatientController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize]
    public class PatientController : Controller
    {
        private readonly IPatientService _patientService;
        private readonly AuthService _authorizationService;
        private readonly IAuditService _auditService;
        private readonly IExportService _exportService;
        private readonly ApplicationDbContext _context;

        public PatientController(
            IPatientService patientService,
            AuthService authorizationService,
            IAuditService auditService,
            IExportService exportService,
            ApplicationDbContext context)
        {
            _patientService = patientService;
            _authorizationService = authorizationService;
            _auditService = auditService;
            _exportService = exportService;
            _context = context;
        }

        // GET: Patient
        [HttpGet]
        public async Task<IActionResult> Index(string searchTerm, int page = 1)
        {
            // Check permissions
            if (!await HasPermissionAsync("Patient", "View"))
            {
                return Forbid();
            }

            var matching = _context.Patients.AsNoTracking().AsQueryable();
            foreach (var word in (searchTerm ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
                matching = matching.Where(p => p.FirstName.Contains(word) || p.LastName.Contains(word) || p.Email.Contains(word) || p.Phone.Contains(word) || p.PatientId.Contains(word)
                    || _context.PatientMerges.Any(m => m.KeptPatientId == p.Id && m.UndoneAt == null && m.RemovedNumber.Contains(word))); // number of a merged record
            var (rows, info) = await matching.Where(p => p.IsActive).OrderByDescending(p => p.CreatedDate).ThenByDescending(p => p.Id).PageAsync(page, 25);
            var inactive = await matching.CountAsync(p => !p.IsActive);

            ViewBag.Pager = info;
            // The details of a confidential chart are closed to people who cannot ask for emergency access: no buttons that lead nowhere.
            var shown = rows.Select(p => p.Id).ToList();
            ViewBag.Closed = User.IsInRole("Doctor") || User.IsInRole("Nurse") ? new HashSet<int>()
                : (await _context.PatientRestrictions.Where(r => r.IsActive && shown.Contains(r.PatientId) && r.SetBy != User.Identity!.Name).Select(r => r.PatientId).ToListAsync()).ToHashSet();
            var viewModel = new PatientIndexViewModel
            {
                Patients = rows.Select(MapToDto).ToList(),
                SearchTerm = searchTerm,
                TotalPatients = info.Total + inactive,
                ActivePatients = info.Total,
                InactivePatients = inactive
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Export(string format = "csv", string searchTerm = null)
        {
            if (!await HasPermissionAsync("Patient", "View"))
                return Forbid();

            format = (format ?? "csv").Trim().ToLowerInvariant();
            if (format != "csv" && format != "pdf")
                return BadRequest("Only CSV and PDF exports are supported.");

            var patients = string.IsNullOrWhiteSpace(searchTerm)
                ? await _patientService.GetAllPatientsAsync()
                : await _patientService.SearchPatientsAsync(searchTerm);

            var headers = new[] { "Patient ID", "Name", "Email", "Phone", "Gender", "Blood Group", "Status", "Created" };
            var rows = patients.Select(p => (IReadOnlyList<string>)new[]
            {
                p.PatientId ?? string.Empty,
                (p.FirstName + " " + p.LastName).Trim(),
                p.Email ?? string.Empty,
                p.Phone ?? string.Empty,
                p.Gender ?? string.Empty,
                p.BloodGroup ?? string.Empty,
                p.IsActive ? "Active" : "Inactive",
                p.CreatedDate.ToString("yyyy-MM-dd")
            }).ToList();

            var title = "Patient Management Export";
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            if (format == "csv")
            {
                var bytes = _exportService.BuildCsv(title, headers, rows);
                return File(bytes, "text/csv", $"patients_{stamp}.csv");
            }

            var pdfBytes = _exportService.BuildPdfTable(title, headers, rows);
            return File(pdfBytes, "application/pdf", $"patients_{stamp}.pdf");
        }

        // GET: Patient/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await HasPermissionAsync("Patient", "View"))
            {
                return Forbid();
            }

            if (await PatientIdentityService.KeptIdAsync(_context, id) is { } kept)
            {
                TempData["InfoMessage"] = "This record was merged. You see the record that is used now.";
                return RedirectToAction(nameof(Details), new { id = kept });
            }

            var patient = await _patientService.GetPatientByIdAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            var patientDto = MapToDto(patient);
            ViewBag.EarlierNumbers = await _context.PatientMerges.AsNoTracking().Where(m => m.KeptPatientId == id && m.UndoneAt == null).Select(m => m.RemovedNumber).ToListAsync();
            ViewBag.PatientUserId = patient.UserId; // portal account: profile picture
            if (new[] { "SuperAdmin", "Admin", "Receptionist", "Doctor", "Nurse" }.Any(User.IsInRole))
                ViewBag.National = await _context.PatientNationalDetails.AsNoTracking().FirstOrDefaultAsync(d => d.PatientId == id);

            var appointments = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => a.PatientId == id)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.AppointmentTime)
                .ToListAsync();

            var bills = await _context.Bills
                .Where(b => b.PatientId == id)
                .OrderByDescending(b => b.BillDate)
                .ToListAsync();

            var viewModel = new PatientDetailsViewModel
            {
                Patient = patientDto,
                RecentAppointments = appointments
                    .Take(5)
                    .Select(a => new AppointmentSummaryDto
                    {
                        Id = a.Id,
                        AppointmentDate = a.AppointmentDate,
                        AppointmentTime = a.AppointmentTime,
                        Status = a.Status,
                        AppointmentType = a.AppointmentType,
                        PatientName = $"{patient.FirstName} {patient.LastName}",
                        DoctorName = a.Doctor != null ? $"{a.Doctor.FirstName} {a.Doctor.LastName}" : "Unknown"
                    })
                    .ToList(),
                RecentBills = bills
                    .Take(5)
                    .Select(b => new BillSummaryDto
                    {
                        Id = b.Id,
                        BillDate = b.BillDate,
                        Amount = b.TotalAmount,
                        Status = b.Status,
                        Description = b.BillType
                    })
                    .ToList(),
                TotalAppointments = appointments.Count,
                TotalBills = bills.Count,
                TotalAmountPaid = bills.Sum(b => b.PaidAmount)
            };

            return View(viewModel);
        }

        // GET: Patient/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!await HasPermissionAsync("Patient", "Add"))
            {
                return Forbid();
            }

            var viewModel = new PatientCreateViewModel
            {
                Patient = new PatientCreateDto()
            };

            return View(viewModel);
        }

        // POST: Patient/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PatientCreateViewModel model)
        {
            if (!await HasPermissionAsync("Patient", "Add"))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.Patient == null) // a request without any field
            {
                ModelState.AddModelError("", "Enter the details of the patient.");
                model.Patient = new PatientCreateDto();
                return View(model);
            }

            // The person may have a record already: whoever registers looks at it first.
            var similar = await HttpContext.RequestServices.GetRequiredService<PatientIdentityService>()
                .FindAsync(model.Patient.FirstName, model.Patient.LastName, model.Patient.DateOfBirth, model.Patient.Phone, model.Patient.Email);
            if (similar.Count > 0 && !model.AnotherPerson)
            {
                ViewBag.Similar = similar;
                return View(model);
            }

            try
            {
                var patient = new Patient
                {
                    FirstName = model.Patient.FirstName,
                    LastName = model.Patient.LastName,
                    Email = model.Patient.Email,
                    Phone = model.Patient.Phone,
                    DateOfBirth = model.Patient.DateOfBirth,
                    Gender = model.Patient.Gender,
                    Address = model.Patient.Address ?? string.Empty,
                    City = model.Patient.City ?? string.Empty,
                    State = model.Patient.State ?? string.Empty,
                    Country = model.Patient.Country ?? string.Empty,
                    PostalCode = model.Patient.PostalCode ?? string.Empty,
                    BloodGroup = model.Patient.BloodGroup ?? string.Empty,
                    EmergencyContactName = model.Patient.EmergencyContactName ?? string.Empty,
                    EmergencyContactPhone = model.Patient.EmergencyContactPhone ?? string.Empty,
                    EmergencyContactRelation = string.Empty,
                    MedicalHistory = model.Patient.MedicalHistory ?? string.Empty,
                    Allergies = model.Patient.Allergies ?? string.Empty,
                    GuardianName = string.Empty,
                    GuardianPhone = string.Empty,
                    MaritalStatus = string.Empty,
                    Occupation = string.Empty,
                    ProfileImagePath = string.Empty,
                    IsActive = true
                };

                var createdPatient = await _patientService.CreatePatientAsync(patient);

                // Log the activity
                await _auditService.LogActivityAsync(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    "Create",
                    "Patient",
                    createdPatient.Id.ToString(),
                    null,
                    $"Created patient: {createdPatient.FirstName} {createdPatient.LastName} ({createdPatient.PatientId})"
                        + (similar.Count > 0 ? $". Confirmed as another person than {string.Join(", ", similar.Select(m => m.Patient.Number))}" : "")
                );

                TempData["SuccessMessage"] = $"Patient {createdPatient.FirstName} {createdPatient.LastName} has been created successfully with ID: {createdPatient.PatientId}";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An error occurred while creating the patient. Please try again.");
                try
                {
                    await _auditService.LogActivityAsync(
                        User.FindFirstValue(ClaimTypes.NameIdentifier),
                        "Create",
                        "Patient",
                        "Failed",
                        null,
                        $"Failed to create patient: {ex.ForUser()}"
                    );
                }
                catch
                {
                    // The DbContext may still be holding the failed entity from the SaveChangesAsync
                    // above, which would make this logging call fail too - never let that mask the
                    // original error and turn a graceful validation message into a 500.
                }
                return View(model);
            }
        }

        // GET: Patient/Edit/5
        [HttpGet]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Patient))]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await HasPermissionAsync("Patient", "Edit"))
            {
                return Forbid();
            }

            var patient = await _patientService.GetPatientByIdAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            var patientDto = MapToDto(patient);

            var updateDto = new PatientUpdateDto
            {
                FirstName = patient.FirstName,
                LastName = patient.LastName,
                Email = patient.Email,
                Phone = patient.Phone,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                Address = patient.Address,
                City = patient.City,
                State = patient.State,
                Country = patient.Country,
                PostalCode = patient.PostalCode,
                BloodGroup = patient.BloodGroup,
                EmergencyContactName = patient.EmergencyContactName,
                EmergencyContactPhone = patient.EmergencyContactPhone,
                MedicalHistory = patient.MedicalHistory,
                Allergies = patient.Allergies,
                IsActive = patient.IsActive
            };

            var viewModel = new PatientEditViewModel
            {
                CurrentPatient = patientDto,
                Patient = updateDto
            };

            return View(viewModel);
        }

        // POST: Patient/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Patient))]
        public async Task<IActionResult> Edit(int id, PatientEditViewModel model)
        {
            if (!await HasPermissionAsync("Patient", "Edit"))
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                // Re-populate the current patient data
                var patient = await _patientService.GetPatientByIdAsync(id);
                if (patient != null)
                {
                    model.CurrentPatient = MapToDto(patient);
                }
                return View(model);
            }

            try
            {
                var existingPatient = await _patientService.GetPatientByIdAsync(id);
                if (existingPatient == null)
                {
                    return NotFound();
                }

                var oldValues = $"Name: {existingPatient.FirstName} {existingPatient.LastName}, Email: {existingPatient.Email}";

                var updatedPatient = new Patient
                {
                    Id = id,
                    FirstName = model.Patient.FirstName,
                    LastName = model.Patient.LastName,
                    Email = model.Patient.Email,
                    Phone = model.Patient.Phone,
                    DateOfBirth = model.Patient.DateOfBirth,
                    Gender = model.Patient.Gender,
                    Address = model.Patient.Address,
                    City = model.Patient.City,
                    State = model.Patient.State,
                    Country = model.Patient.Country,
                    PostalCode = model.Patient.PostalCode,
                    BloodGroup = model.Patient.BloodGroup,
                    EmergencyContactName = model.Patient.EmergencyContactName,
                    EmergencyContactPhone = model.Patient.EmergencyContactPhone,
                    MedicalHistory = model.Patient.MedicalHistory,
                    Allergies = model.Patient.Allergies,
                    IsActive = model.Patient.IsActive
                };

                var result = await _patientService.UpdatePatientAsync(updatedPatient);
                if (result == null)
                {
                    return NotFound();
                }

                var newValues = $"Name: {result.FirstName} {result.LastName}, Email: {result.Email}";

                // Log the activity
                await _auditService.LogActivityAsync(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    "Update",
                    "Patient",
                    id.ToString(),
                    oldValues,
                    newValues
                );

                TempData["SuccessMessage"] = $"Patient {result.FirstName} {result.LastName} has been updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An error occurred while updating the patient. Please try again.");
                await _auditService.LogActivityAsync(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    "Update",
                    "Patient",
                    id.ToString(),
                    null,
                    $"Failed to update patient: {ex.ForUser()}"
                );

                // Re-populate the current patient data
                var patient = await _patientService.GetPatientByIdAsync(id);
                if (patient != null)
                {
                    model.CurrentPatient = MapToDto(patient);
                }
                return View(model);
            }
        }

        // GET: Patient/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await HasPermissionAsync("Patient", "Delete"))
            {
                return Forbid();
            }

            var patient = await _patientService.GetPatientByIdAsync(id);
            if (patient == null)
            {
                return NotFound();
            }

            var patientDto = MapToDto(patient);

            // Check for related data that might prevent deletion
            var hasActiveAppointments = patient.Appointments?.Any(a =>
                a.Status == "Scheduled" || a.Status == "Confirmed") ?? false;
            var hasUnpaidBills = patient.Bills?.Any(b => b.Status != "Paid") ?? false;

            var warningMessage = "";
            if (hasActiveAppointments && hasUnpaidBills)
            {
                warningMessage = "This patient has active appointments and unpaid bills. Deleting this patient will affect billing and appointment records.";
            }
            else if (hasActiveAppointments)
            {
                warningMessage = "This patient has active appointments. Deleting this patient will cancel all future appointments.";
            }
            else if (hasUnpaidBills)
            {
                warningMessage = "This patient has unpaid bills. Deleting this patient will affect billing records.";
            }

            var viewModel = new PatientDeleteViewModel
            {
                Patient = patientDto,
                HasActiveAppointments = hasActiveAppointments,
                HasUnpaidBills = hasUnpaidBills,
                WarningMessage = warningMessage
            };

            return View(viewModel);
        }

        // POST: Patient/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await HasPermissionAsync("Patient", "Delete"))
            {
                return Forbid();
            }

            try
            {
                var patient = await _patientService.GetPatientByIdAsync(id);
                if (patient == null)
                {
                    return NotFound();
                }

                var patientName = $"{patient.FirstName} {patient.LastName}";

                var result = await _patientService.DeletePatientAsync(id);
                if (!result)
                {
                    return NotFound();
                }

                // Log the activity
                await _auditService.LogActivityAsync(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    "Delete",
                    "Patient",
                    id.ToString(),
                    $"Name: {patientName}, ID: {patient.PatientId}",
                    "Patient marked as inactive (soft delete)"
                );

                TempData["SuccessMessage"] = $"Patient {patientName} has been deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await _auditService.LogActivityAsync(
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    "Delete",
                    "Patient",
                    id.ToString(),
                    null,
                    $"Failed to delete patient: {ex.ForUser()}"
                );

                TempData["ErrorMessage"] = "An error occurred while deleting the patient. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Helper method to map Patient entity to PatientDto
        private PatientDto MapToDto(Patient patient)
        {
            return new PatientDto
            {
                Id = patient.Id,
                PatientId = patient.PatientId,
                FullName = $"{patient.FirstName} {patient.LastName}",
                Email = patient.Email,
                Phone = patient.Phone,
                DateOfBirth = patient.DateOfBirth,
                Age = CalculateAge(patient.DateOfBirth),
                Gender = patient.Gender,
                BloodGroup = patient.BloodGroup,
                Address = patient.Address,
                City = patient.City,
                State = patient.State,
                Country = patient.Country,
                PostalCode = patient.PostalCode,
                EmergencyContactName = patient.EmergencyContactName,
                EmergencyContactPhone = patient.EmergencyContactPhone,
                MedicalHistory = patient.MedicalHistory,
                Allergies = patient.Allergies,
                IsActive = patient.IsActive,
                CreatedDate = patient.CreatedDate,
                LastVisitDate = patient.LastVisitDate
            };
        }

        // Helper method to calculate age from date of birth
        private int CalculateAge(DateTime dateOfBirth)
        {
            var today = DateTime.Today;
            var age = today.Year - dateOfBirth.Year;
            if (dateOfBirth.Date > today.AddYears(-age)) age--;
            return age;
        }

        private async Task<bool> HasPermissionAsync(string module, string action)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            return await _authorizationService.HasPermissionAsync(userId, $"{module}.{action}");
        }

        // ======== Insurance Management ========

        private static bool CanManageInsurance(System.Security.Principal.IPrincipal user) =>
            user.IsInRole("Receptionist") ||
            user.IsInRole("Admin") || user.IsInRole("SuperAdmin");

        [HttpGet]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceList(int patientId)
        {
            var patient = await _patientService.GetPatientByIdAsync(patientId);
            if (patient == null) return NotFound();

            var insurances = await _context.PatientInsurances
                .Where(i => i.PatientId == patientId)
                .OrderByDescending(i => i.IsActive)
                .ThenByDescending(i => i.ValidTo)
                .ToListAsync();

            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            ViewBag.PatientId = patientId;
            return View(insurances);
        }

        [HttpGet]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceCreate(int patientId)
        {
            var patient = await _patientService.GetPatientByIdAsync(patientId);
            if (patient == null) return NotFound();

            var ins = new PatientInsurance { PatientId = patientId, IsActive = true };
            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            return View(ins);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceCreate(PatientInsurance model)
        {
            ModelState.Remove("Patient");
            if (!ModelState.IsValid)
                return View(model);

            if (!await _context.Patients.AnyAsync(p => p.Id == model.PatientId && p.IsActive)) return NotFound();
            model.Id = 0;
            _context.PatientInsurances.Add(model);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Insurance details added.";
            return RedirectToAction(nameof(InsuranceList), new { patientId = model.PatientId });
        }

        [HttpGet]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceEdit(int id)
        {
            var ins = await _context.PatientInsurances.FindAsync(id);
            if (ins == null) return NotFound();

            // Same rule as the list: the insurance of a removed patient is not opened or changed.
            var patient = await _patientService.GetPatientByIdAsync(ins.PatientId);
            if (patient == null) return NotFound();
            ViewBag.PatientName = $"{patient.FirstName} {patient.LastName}";
            return View(ins);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceEdit(PatientInsurance model)
        {
            ModelState.Remove("Patient");
            if (!ModelState.IsValid)
            {
                var patient = await _patientService.GetPatientByIdAsync(model.PatientId);
                ViewBag.PatientName = patient != null ? $"{patient.FirstName} {patient.LastName}" : "";
                return View(model);
            }

            // The record stays with its patient, whatever number was posted.
            var stored = await _context.PatientInsurances.FirstOrDefaultAsync(i => i.Id == model.Id && i.PatientId == model.PatientId && i.Patient.IsActive);
            if (stored == null) return NotFound();
            (stored.ProviderName, stored.PolicyNumber, stored.InsurancePlan, stored.HolderName, stored.ContactNumber, stored.ValidFrom, stored.ValidTo, stored.Notes, stored.IsActive, stored.UpdatedAtUtc) =
                (model.ProviderName, model.PolicyNumber, model.InsurancePlan, model.HolderName, model.ContactNumber, model.ValidFrom, model.ValidTo, model.Notes ?? "", model.IsActive, DateTime.UtcNow);
            await _context.SaveChangesAsync();
            await _auditService.LogActivityAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, "Update", "PatientInsurance", stored.Id.ToString(), null, $"Patient {stored.PatientId}");
            TempData["SuccessMessage"] = "Insurance details updated.";
            return RedirectToAction(nameof(InsuranceList), new { patientId = model.PatientId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Receptionist,Admin,SuperAdmin")]
        public async Task<IActionResult> InsuranceDelete(int id)
        {
            var ins = await _context.PatientInsurances.FindAsync(id);
            if (ins == null) return NotFound();

            var patientId = ins.PatientId;
            _context.PatientInsurances.Remove(ins);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Insurance record deleted.";
            return RedirectToAction(nameof(InsuranceList), new { patientId });
        }
    }
}
