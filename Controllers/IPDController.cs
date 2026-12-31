using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatientDto = MedyxHMS.DTOs.PatientDto;

// Purpose: Contains application code for IPDController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Doctor,Nurse")]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Beds)]
    public class IPDController : Controller
    {
        private readonly IIPDService _ipdService;
        private readonly IPatientService _patientService;
        private readonly IStaffService _staffService;
        private readonly IWardService _wardService;
        private readonly IBedService _bedService;
        private readonly IBillingService _billingService;
        private readonly IAuditService _auditService;
        private readonly ApplicationDbContext _context;

        public IPDController(
            IIPDService ipdService,
            IPatientService patientService,
            IStaffService staffService,
            IWardService wardService,
            IBedService bedService,
            IBillingService billingService,
            IAuditService auditService,
            ApplicationDbContext context)
        {
            _ipdService = ipdService;
            _patientService = patientService;
            _staffService = staffService;
            _wardService = wardService;
            _bedService = bedService;
            _billingService = billingService;
            _auditService = auditService;
            _context = context;
        }

        // List all IPD admissions
        [HttpGet]
        public async Task<IActionResult> Index(string status = "all", int page = 1, int pageSize = 10,
            DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null, int? patientId = null)
        {
            var admissions = _context.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).ThenInclude(d => d.Department).Include(a => a.Bed).ThenInclude(b => b.Ward).AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(status) && status != "all")
            {
                admissions = admissions.Where(a => a.Status == status);
            }

            if (startDate.HasValue)
            {
                admissions = admissions.Where(a => a.AdmissionDate >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                admissions = admissions.Where(a => a.AdmissionDate <= endDate.Value.Date.AddDays(1).AddTicks(-1));
            }

            if (doctorId.HasValue)
            {
                admissions = admissions.Where(a => a.DoctorId == doctorId.Value);
            }

            if (patientId.HasValue)
            {
                admissions = admissions.Where(a => a.PatientId == patientId.Value);
            }

            var (admissionList, info) = await admissions.OrderByDescending(a => a.AdmissionDate).ThenByDescending(a => a.Id).PageAsync(page, pageSize);

            var viewModel = new IPDAdmissionViewModel
            {
                CurrentPage = info.Page,
                PageSize = info.Size,
                TotalRecords = info.Total,
                Status = status,
                StartDate = startDate,
                EndDate = endDate,
                DoctorId = doctorId,
                PatientId = patientId,
                Admissions = admissionList.Select(a => MapToIPDAdmissionDto(a)).ToList()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Dashboard()
        {
            var admissions = (await _ipdService.GetAllIPDAdmissionsAsync()).ToList();
            var wards = (await _wardService.GetAllWardsAsync()).ToList();

            var today = DateTime.Today;
            var currentAdmissions = admissions.Where(a => a.Status == "Admitted").ToList();
            var todayAdmissions = admissions.Where(a => a.AdmissionDate.Date == today).ToList();
            var todayDischarges = admissions.Where(a => a.DischargeDate.HasValue && a.DischargeDate.Value.Date == today).ToList();

            var dischargedWithDuration = admissions.Where(a => a.DischargeDate.HasValue).ToList();
            var avgStay = dischargedWithDuration.Any()
                ? dischargedWithDuration.Average(a => (a.DischargeDate!.Value - a.AdmissionDate).TotalDays)
                : 0;

            var recentAdmissions = admissions
                .OrderByDescending(a => a.AdmissionDate)
                .Take(10)
                .Select(a => MapToIPDAdmissionDto(a))
                .ToList();

            var recentDischarges = admissions
                .Where(a => a.DischargeDate.HasValue)
                .OrderByDescending(a => a.DischargeDate)
                .Take(10)
                .Select(a => MapToIPDAdmissionDto(a))
                .ToList();

            var admissionsByDepartment = admissions
                .Where(a => a.Doctor?.Department != null)
                .GroupBy(a => a.Doctor.Department.Name)
                .ToDictionary(g => g.Key, g => g.Count());

            var wardOccupancy = wards
                .Select(w => new WardDto
                {
                    Id = w.Id,
                    Name = w.Name,
                    Description = w.Description,
                    TotalBeds = w.TotalBeds,
                    OccupiedBeds = w.OccupiedBeds,
                    IsActive = w.IsActive,
                    CreatedDate = w.CreatedDate
                })
                .ToList();

            var viewModel = new IPDDashboardViewModel
            {
                CurrentAdmissions = currentAdmissions.Count,
                AvailableBeds = wards.Sum(w => w.TotalBeds - w.OccupiedBeds),
                TotalBeds = wards.Sum(w => w.TotalBeds),
                TodayAdmissions = todayAdmissions.Count,
                TodayDischarges = todayDischarges.Count,
                AverageStayDuration = (decimal)avgStay,
                RecentAdmissions = recentAdmissions,
                RecentDischarges = recentDischarges,
                WardOccupancy = wardOccupancy,
                AdmissionsByDepartment = admissionsByDepartment
            };

            return View(viewModel);
        }

        // Get IPD admission details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var admission = await _ipdService.GetIPDAdmissionByIdAsync(id);
            if (admission == null)
            {
                return NotFound();
            }

            var patient = await _patientService.GetPatientByIdAsync(admission.PatientId);
            var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == admission.DoctorId);
            var relatedBills = await _billingService.GetBillsByPatientAsync(admission.PatientId);
            var ipdBills = relatedBills.Where(b => b.BillType == "IPD").ToList();

            var totalCharges = admission.DailyCharges * Math.Max(1, (decimal)((admission.DischargeDate ?? DateTime.Now) - admission.AdmissionDate).TotalDays);

            var viewModel = new IPDAdmissionDetailsViewModel
            {
                Admission = MapToIPDAdmissionDto(admission),
                Patient = MapToPatientPortalDto(patient),
                Doctor = MapDoctorToStaffDto(doctor),
                Bed = admission.Bed != null ? MapToBedDto(admission.Bed) : null,
                Ward = admission.Bed?.Ward != null ? MapToWardDto(admission.Bed.Ward) : null,
                RelatedBills = ipdBills.Select(b => MapToBillDto(b)).ToList(),
                TotalCharges = (decimal)totalCharges
            };
            ViewBag.Expected = await _context.DischargeEstimates.AsNoTracking().FirstOrDefaultAsync(e => e.IPDAdmissionId == id && e.IsCurrent);

            return View(viewModel);
        }

        // Get IPD admission create form
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff,Nurse")]
        public async Task<IActionResult> Create(int? patientId)
        {
            var patients = await HttpContext.PatientChoicesAsync();
            // IPDAdmission.DoctorId is an int FK into the Doctors table (see Models/OPD.cs), not
            // the Staff table (whose Id is a string ApplicationUser Id) - must source from Doctors.
            var doctors = await _context.Doctors.Where(d => d.IsActive).OrderBy(d => d.FirstName).ToListAsync();
            var wards = await _wardService.GetAllWardsAsync();
            var availableBeds = await _bedService.GetAvailableBedsAsync();

            var viewModel = new CreateIPDAdmissionViewModel
            {
                Admission = new IPDAdmissionCreateDto
                {
                    AdmissionDate = DateTime.Now,
                    PatientId = patientId ?? 0,
                    Status = "Admitted",
                    AdmissionType = "Planned"
                },
                Patients = patients.Select(p => new PatientDto
                {
                    Id = p.Id,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    Email = p.Email,
                    Phone = p.Phone
                }).ToList(),
                Doctors = doctors.Select(d => new StaffDto
                {
                    Id = d.Id.ToString(),
                    FirstName = d.FirstName,
                    LastName = d.LastName,
                    EmployeeId = d.EmployeeId,
                    Department = d.Specialization
                }).ToList(),
                Wards = wards.Select(w => MapToWardDto(w)).ToList(),
                AvailableBeds = availableBeds.Select(b => MapToBedDto(b)).ToList(),
                SelectedPatientId = patientId
            };

            return View(viewModel);
        }

        // Post IPD admission create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff,Nurse")]
        public async Task<IActionResult> Create(CreateIPDAdmissionViewModel model)
        {
            if (ModelState.IsValid)
            {
                var admission = new IPDAdmission
                {
                    PatientId = model.Admission.PatientId,
                    DoctorId = model.Admission.DoctorId,
                    BedId = model.Admission.BedId,
                    // Create.cshtml has no AdmissionDate input, so the posted DTO value is
                    // always default(DateTime); the admission is always "now" in this flow.
                    AdmissionDate = DateTime.Now,
                    AdmissionType = model.Admission.AdmissionType,
                    Diagnosis = model.Admission.Diagnosis,
                    Treatment = model.Admission.Treatment,
                    Notes = model.Admission.Notes,
                    DailyCharges = model.Admission.DailyCharges,
                    Status = "Admitted",
                    CreatedBy = User.Identity.Name
                };

                try
                {
                    await _ipdService.CreateIPDAdmissionAsync(admission);
                }
                catch (InvalidOperationException ex)
                {
                    // The bed was taken meanwhile, or the patient is already admitted.
                    TempData["ErrorMessage"] = ex.ForUser();
                    return RedirectToAction(nameof(Create), new { patientId = model.Admission.PatientId });
                }

                // Log activity
                await _auditService.LogActivityAsync(
                    User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    "CREATE",
                    "IPDAdmission",
                    admission.Id.ToString(),
                    null,
                    $"Patient: {admission.PatientId}, Doctor: {admission.DoctorId}, Diagnosis: {admission.Diagnosis}"
                );

                TempData["Success"] = "IPD admission created successfully.";
                return RedirectToAction(nameof(Index));
            }

            // Reload dropdown data if validation fails
            var patients = await HttpContext.PatientChoicesAsync();
            var doctors = await _context.Doctors.Where(d => d.IsActive).OrderBy(d => d.FirstName).ToListAsync();
            var wards = await _wardService.GetAllWardsAsync();
            var availableBeds = await _bedService.GetAvailableBedsAsync();

            model.Patients = patients.Select(p => new PatientDto
            {
                Id = p.Id,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Email = p.Email,
                Phone = p.Phone
            }).ToList();

            model.Doctors = doctors.Select(d => new StaffDto
            {
                Id = d.Id.ToString(),
                FirstName = d.FirstName,
                LastName = d.LastName,
                EmployeeId = d.EmployeeId,
                Department = d.Specialization
            }).ToList();

            model.Wards = wards.Select(w => MapToWardDto(w)).ToList();
            model.AvailableBeds = availableBeds.Select(b => MapToBedDto(b)).ToList();

            return View(model);
        }

        // Get IPD admission edit form
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.IPDAdmission), IdField = "AdmissionId")]
        public async Task<IActionResult> Edit(int id)
        {
            var admission = await _ipdService.GetIPDAdmissionByIdAsync(id);
            if (admission == null)
            {
                return NotFound();
            }

            var patient = await _patientService.GetPatientByIdAsync(admission.PatientId);
            var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == admission.DoctorId);
            var availableBeds = await _bedService.GetAvailableBedsAsync();
            var wards = await _wardService.GetAllWardsAsync();

            var viewModel = new EditIPDAdmissionViewModel
            {
                AdmissionId = admission.Id,
                Admission = new IPDAdmissionUpdateDto
                {
                    Id = admission.Id,
                    BedId = admission.BedId,
                    DischargeDate = admission.DischargeDate,
                    Diagnosis = admission.Diagnosis,
                    Treatment = admission.Treatment,
                    Notes = admission.Notes,
                    Status = admission.Status
                },
                CurrentAdmission = MapToIPDAdmissionDto(admission),
                Patient = MapToPatientPortalDto(patient),
                Doctor = MapDoctorToStaffDto(doctor),
                AvailableBeds = availableBeds.Select(b => MapToBedDto(b)).ToList(),
                Wards = wards.Select(w => MapToWardDto(w)).ToList()
            };

            return View(viewModel);
        }

        // Post IPD admission edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.IPDAdmission), IdField = "AdmissionId")]
        public async Task<IActionResult> Edit(EditIPDAdmissionViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingAdmission = await _ipdService.GetIPDAdmissionByIdAsync(model.AdmissionId);
                if (existingAdmission == null)
                {
                    return NotFound();
                }

                var oldValues = $"Status: {existingAdmission.Status}, Bed: {existingAdmission.BedId}";

                existingAdmission.BedId = model.Admission.BedId ?? existingAdmission.BedId;
                existingAdmission.Diagnosis = model.Admission.Diagnosis ?? existingAdmission.Diagnosis;
                existingAdmission.Treatment = model.Admission.Treatment ?? existingAdmission.Treatment;
                existingAdmission.Notes = model.Admission.Notes ?? existingAdmission.Notes;
                // Setting the status to Discharged goes through Discharge Patient (bed, IPD bill, discharge report).
                var dischargingNow = existingAdmission.Status != "Discharged" && model.Admission.Status == "Discharged";
                existingAdmission.Status = dischargingNow ? existingAdmission.Status : model.Admission.Status ?? existingAdmission.Status;

                if (model.Admission.DischargeDate.HasValue)
                {
                    existingAdmission.DischargeDate = model.Admission.DischargeDate;
                }

                try
                {
                    await _ipdService.UpdateIPDAdmissionAsync(existingAdmission);
                }
                catch (InvalidOperationException ex)
                {
                    TempData["ErrorMessage"] = ex.ForUser();
                    return RedirectToAction(nameof(Edit), new { id = model.AdmissionId });
                }

                // Log activity
                await _auditService.LogActivityAsync(
                    User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    "UPDATE",
                    "IPDAdmission",
                    existingAdmission.Id.ToString(),
                    oldValues,
                    $"Status: {existingAdmission.Status}, Diagnosis: {existingAdmission.Diagnosis}"
                );

                if (dischargingNow)
                {
                    TempData["InfoMessage"] = "Changes saved. Complete the discharge here – this frees the bed, completes the IPD bill and creates the discharge report.";
                    return RedirectToAction("Patient", "Discharge", new { admissionId = model.AdmissionId });
                }

                TempData["Success"] = "IPD admission updated successfully.";
                return RedirectToAction(nameof(Details), new { id = model.AdmissionId });
            }

            var admission = await _ipdService.GetIPDAdmissionByIdAsync(model.AdmissionId);
            if (admission != null)
            {
                var patient = await _patientService.GetPatientByIdAsync(admission.PatientId);
                var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == admission.DoctorId);
                var availableBeds = await _bedService.GetAvailableBedsAsync();
                var wards = await _wardService.GetAllWardsAsync();

                model.CurrentAdmission = MapToIPDAdmissionDto(admission);
                model.Patient = MapToPatientPortalDto(patient);
                model.Doctor = MapDoctorToStaffDto(doctor);
                model.AvailableBeds = availableBeds.Select(b => MapToBedDto(b)!).ToList();
                model.Wards = wards.Select(w => MapToWardDto(w)!).ToList();
            }

            return View(model);
        }

        // Discharge patient
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Nurse")]
        public IActionResult Discharge(int id, DateTime dischargeDate)
        {
            // Discharging goes through the Discharge Patient form, which also creates the discharge report.
            return RedirectToAction("Patient", "Discharge", new { admissionId = id });
        }

        // Former one-click discharge; replaced by Discharge Patient (DischargeController) and not routed.
        [NonAction]
        public async Task<IActionResult> DischargeImmediately(int id, DateTime dischargeDate)
        {
            var admission = await _ipdService.GetIPDAdmissionByIdAsync(id);
            if (admission == null)
            {
                return NotFound();
            }

            // The Discharge buttons post only today's date: record the actual discharge time (not midnight).
            if (dischargeDate == default || (dischargeDate.Date == DateTime.Today && dischargeDate.TimeOfDay == TimeSpan.Zero))
            {
                dischargeDate = DateTime.Now;
            }

            var result = await _ipdService.DischargePatientAsync(id, dischargeDate);
            if (result)
            {
                var daysAdmitted = Math.Max(1, (dischargeDate.Date - admission.AdmissionDate.Date).Days);
                var totalCharges = admission.DailyCharges * daysAdmitted;

                // Log activity
                await _auditService.LogActivityAsync(
                    User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    "DISCHARGE",
                    "IPDAdmission",
                    admission.Id.ToString(),
                    $"Status: Admitted",
                    $"Status: Discharged, Total Charges: {totalCharges}"
                );

                TempData["Success"] = $"Patient discharged successfully. IPD bill generated/updated. Total daily charges: {totalCharges:C}";
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Error"] = "Failed to discharge patient.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // AJAX: Get available beds for ward
        [HttpGet]
        public async Task<IActionResult> GetAvailableBedsForWard(int wardId)
        {
            var beds = await _bedService.GetBedsByWardAsync(wardId);
            var availableBeds = beds.Where(b => b.Status == "Available").ToList();

            return Json(new
            {
                success = true,
                beds = availableBeds.Select(b => new
                {
                    id = b.Id,
                    bedNumber = b.BedNumber,
                    bedType = b.BedType,
                    dailyCharges = b.DailyCharges
                }).ToList()
            });
        }

        // AJAX: Get patient medical history
        [HttpGet]
        public async Task<IActionResult> GetPatientMedicalHistory(int patientId)
        {
            var previousAdmissions = await _ipdService.GetIPDAdmissionsByPatientAsync(patientId);
            var previousAdmissionsList = previousAdmissions.Where(a => a.Status == "Discharged").Take(5).ToList();

            return Json(new
            {
                success = true,
                admissions = previousAdmissionsList.Select(a => new
                {
                    admissionDate = a.AdmissionDate.ToString("yyyy-MM-dd"),
                    dischargeDate = a.DischargeDate?.ToString("yyyy-MM-dd"),
                    diagnosis = a.Diagnosis,
                    treatment = a.Treatment
                }).ToList()
            });
        }

        #region Helper Methods

        private IPDAdmissionDto MapToIPDAdmissionDto(IPDAdmission admission)
        {
            return new IPDAdmissionDto
            {
                Id = admission.Id,
                HospitalId = admission.HospitalId,
                PatientId = admission.PatientId,
                PatientName = admission.Patient != null ? $"{admission.Patient.FirstName} {admission.Patient.LastName}" : "Unknown",
                DoctorId = admission.DoctorId,
                DoctorName = admission.Doctor != null ? $"{admission.Doctor.FirstName} {admission.Doctor.LastName}" : "Unknown",
                BedId = admission.BedId,
                BedNumber = admission.Bed?.BedNumber,
                WardName = admission.Bed?.Ward?.Name,
                AdmissionDate = admission.AdmissionDate,
                DischargeDate = admission.DischargeDate,
                AdmissionType = admission.AdmissionType,
                Diagnosis = admission.Diagnosis,
                Treatment = admission.Treatment,
                Notes = admission.Notes,
                Status = admission.Status,
                DailyCharges = admission.DailyCharges,
                CreatedDate = admission.CreatedDate,
                CreatedBy = admission.CreatedBy
            };
        }

        private PatientPortalDto? MapToPatientPortalDto(Patient? patient)
        {
            if (patient == null) return null;
            return new PatientPortalDto
            {
                Id = patient.Id.ToString(),
                FirstName = patient.FirstName,
                LastName = patient.LastName,
                Email = patient.Email,
                Phone = patient.Phone,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                Address = patient.Address
            };
        }

        private StaffDto? MapToStaffDto(Staff? staff)
        {
            if (staff == null) return null;
            return new StaffDto
            {
                Id = staff.Id,
                FirstName = staff.FirstName,
                LastName = staff.LastName,
                Email = staff.Email,
                Phone = staff.Phone,
                EmployeeId = staff.EmployeeId,
                Department = staff.Department
            };
        }

        // IPDAdmission.DoctorId is an int FK into the Doctors table, not Staff (whose Id is a
        // string ApplicationUser Id) - see the Create-flow fix above. Details/Edit need the same
        // correction when looking up the attending doctor to display.
        private StaffDto? MapDoctorToStaffDto(Doctor? doctor)
        {
            if (doctor == null) return null;
            return new StaffDto
            {
                Id = doctor.Id.ToString(),
                FirstName = doctor.FirstName,
                LastName = doctor.LastName,
                Email = doctor.Email,
                Phone = doctor.Phone,
                EmployeeId = doctor.EmployeeId,
                Department = doctor.Department != null ? doctor.Department.Name : doctor.Specialization
            };
        }

        private BedDto? MapToBedDto(Bed? bed)
        {
            if (bed == null) return null;
            return new BedDto
            {
                Id = bed.Id,
                WardId = bed.WardId,
                WardName = bed.Ward?.Name,
                BedNumber = bed.BedNumber,
                BedType = bed.BedType,
                DailyCharges = bed.DailyCharges,
                Status = bed.Status,
                IsActive = bed.IsActive,
                CreatedDate = bed.CreatedDate
            };
        }

        private WardDto? MapToWardDto(Ward? ward)
        {
            if (ward == null) return null;
            return new WardDto
            {
                Id = ward.Id,
                Name = ward.Name,
                Description = ward.Description,
                TotalBeds = ward.TotalBeds,
                OccupiedBeds = ward.OccupiedBeds,
                IsActive = ward.IsActive,
                CreatedDate = ward.CreatedDate
            };
        }

        private BillDto? MapToBillDto(Bill? bill)
        {
            if (bill == null) return null;
            return new BillDto
            {
                Id = bill.Id.ToString(),
                BillNumber = bill.BillNumber,
                PatientId = bill.PatientId,
                BillDate = bill.BillDate,
                TotalAmount = bill.TotalAmount,
                PaidAmount = bill.PaidAmount,
                PendingAmount = bill.PendingAmount,
                Status = bill.Status,
                BillType = bill.BillType
            };
        }

        #endregion
    }
}
