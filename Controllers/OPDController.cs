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
using System.Security.Claims;
using PatientDto = MedyxHMS.DTOs.PatientDto;

// Purpose: Contains application code for OPDController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Doctor")]
    public class OPDController : Controller
    {
        private readonly IOPDService _opdService;
        private readonly IPatientService _patientService;
        private readonly IStaffService _staffService;
        private readonly IBillingService _billingService;
        private readonly ApplicationDbContext _context;
        private readonly ISystemNotificationService _notificationService;

        public OPDController(IOPDService opdService, IPatientService patientService, IStaffService staffService, IBillingService billingService, ApplicationDbContext context, ISystemNotificationService notificationService)
        {
            _opdService = opdService;
            _patientService = patientService;
            _staffService = staffService;
            _billingService = billingService;
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(string filter = "all", int page = 1, int pageSize = 10,
            DateTime? startDate = null, DateTime? endDate = null, int? doctorId = null, int? patientId = null)
        {
            var visits = _context.OPDVisits.AsNoTracking().Include(v => v.Patient).Include(v => v.Doctor).AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(filter) && filter != "all")
            {
                visits = visits.Where(v => v.PaymentStatus == filter);
            }

            if (startDate.HasValue)
            {
                visits = visits.Where(v => v.VisitDate >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                visits = visits.Where(v => v.VisitDate <= endDate.Value.Date.AddDays(1).AddTicks(-1));
            }

            if (doctorId.HasValue)
            {
                visits = visits.Where(v => v.DoctorId == doctorId.Value);
            }

            if (patientId.HasValue)
            {
                visits = visits.Where(v => v.PatientId == patientId.Value);
            }

            var (visitList, info) = await visits.OrderByDescending(v => v.VisitDate).ThenByDescending(v => v.Id).PageAsync(page, pageSize);

            var viewModel = new OPDVisitViewModel
            {
                CurrentPage = info.Page,
                PageSize = info.Size,
                TotalRecords = info.Total,
                Filter = filter,
                StartDate = startDate,
                EndDate = endDate,
                DoctorId = doctorId,
                PatientId = patientId,
                Visits = visitList.Select(v => new OPDVisitDto
                {
                    Id = v.Id,
                    HospitalId = v.HospitalId,
                    PatientId = v.PatientId,
                    PatientName = v.Patient != null ? $"{v.Patient.FirstName} {v.Patient.LastName}" : "Unknown",
                    DoctorId = v.DoctorId,
                    DoctorName = v.Doctor != null ? $"{v.Doctor.FirstName} {v.Doctor.LastName}" : "Unknown",
                    VisitDate = v.VisitDate,
                    Symptoms = v.Symptoms,
                    Diagnosis = v.Diagnosis,
                    Treatment = v.Treatment,
                    Prescription = v.Prescription,
                    Notes = v.Notes,
                    ConsultationFee = v.ConsultationFee,
                    PaymentStatus = v.PaymentStatus,
                    CreatedDate = v.CreatedDate,
                    CreatedBy = v.CreatedBy
                }).ToList()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Dashboard()
        {
            var visits = _context.OPDVisits.AsNoTracking();

            var today = DateTime.Today;
            var weekStart = today.AddDays(-(int)today.DayOfWeek);
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var since = weekStart < monthStart ? weekStart : monthStart;
            var days = await visits.Where(v => v.VisitDate >= since).GroupBy(v => v.VisitDate.Date).Select(g => new { Day = g.Key, Count = g.Count(), Fees = g.Sum(v => v.ConsultationFee) }).ToListAsync();
            var todayVisits = days.Where(d => d.Day == today).ToList();
            var weekVisits = days.Where(d => d.Day >= weekStart).ToList();
            var monthVisits = days.Where(d => d.Day >= monthStart).ToList();

            var recentVisits = (await visits.Include(v => v.Patient).Include(v => v.Doctor).ThenInclude(d => d.Department).OrderByDescending(v => v.VisitDate).Take(10).ToListAsync())
                .Select(v => new OPDVisitDto
                {
                    Id = v.Id,
                    PatientId = v.PatientId,
                    PatientName = v.Patient != null ? $"{v.Patient.FirstName} {v.Patient.LastName}" : "Unknown",
                    DoctorId = v.DoctorId,
                    DoctorName = v.Doctor != null ? $"{v.Doctor.FirstName} {v.Doctor.LastName}" : "Unknown",
                    VisitDate = v.VisitDate,
                    Diagnosis = v.Diagnosis,
                    ConsultationFee = v.ConsultationFee,
                    PaymentStatus = v.PaymentStatus,
                    Department = v.Doctor?.Department?.Name ?? "Unknown",
                    Status = "Completed",
                    CreatedDate = v.CreatedDate,
                    CreatedBy = v.CreatedBy
                })
                .ToList();

            var visitsByDepartment = (await visits.Where(v => v.Doctor.Department != null).GroupBy(v => v.Doctor.Department.Name).Select(g => new { g.Key, Count = g.Count() }).ToListAsync()).ToDictionary(g => g.Key, g => g.Count);

            var topDoctors = (await visits.GroupBy(v => new { v.DoctorId, v.Doctor.FirstName, v.Doctor.LastName }).Select(g => new { g.Key, Count = g.Count() }).OrderByDescending(g => g.Count).Take(5).ToListAsync())
                .Select(g => new StaffDto
                {
                    Id = g.Key.DoctorId.ToString(),
                    FirstName = g.Key.FirstName,
                    LastName = g.Key.LastName,
                    VisitCount = g.Count
                })
                .OrderByDescending(d => d.VisitCount)
                .Take(5)
                .ToList();

            var viewModel = new OPDDashboardViewModel
            {
                TodayVisits = todayVisits.Sum(d => d.Count),
                ThisWeekVisits = weekVisits.Sum(d => d.Count),
                ThisMonthVisits = monthVisits.Sum(d => d.Count),
                TodayRevenue = todayVisits.Sum(d => d.Fees),
                ThisWeekRevenue = weekVisits.Sum(d => d.Fees),
                ThisMonthRevenue = monthVisits.Sum(d => d.Fees),
                RecentVisits = recentVisits,
                TopDoctors = topDoctors,
                VisitsByDepartment = visitsByDepartment
            };

            return View(viewModel);
        }

        // GET: /OPD/ThermalSlip/5 – OPD visit slip with consultation fee for receipt printers.
        [HttpGet]
        public async Task<IActionResult> ThermalSlip(int id, int? w, [FromServices] IReceiptPrintService receiptPrint)
        {
            var visit = await _opdService.GetOPDVisitByIdAsync(id);
            if (visit == null)
            {
                return NotFound();
            }

            var vm = await receiptPrint.CreateAsync("OPD Visit Slip", visit.HospitalId, w, User.Identity?.Name);
            vm.HighlightLabel = "Visit No.";
            vm.Highlight = $"OPD-{visit.Id:D5}";
            vm.Lines.Add(new ReceiptLine("Date", visit.VisitDate.ToString("dd-MMM-yyyy hh:mm tt", System.Globalization.CultureInfo.InvariantCulture)));
            vm.Lines.Add(new ReceiptLine("Patient", visit.Patient != null ? $"{visit.Patient.FirstName} {visit.Patient.LastName}".Trim() : "Unknown"));
            if (!string.IsNullOrWhiteSpace(visit.Patient?.PatientId)) vm.Lines.Add(new ReceiptLine("Patient ID", visit.Patient!.PatientId));
            vm.Lines.Add(new ReceiptLine("Doctor", visit.Doctor != null ? "Dr. " + visit.Doctor.Name : "-"));
            if (!string.IsNullOrWhiteSpace(visit.Doctor?.Specialization)) vm.Lines.Add(new ReceiptLine("Dept.", visit.Doctor!.Specialization));
            vm.Lines.Add(new ReceiptLine("Payment", string.IsNullOrWhiteSpace(visit.PaymentStatus) ? "-" : visit.PaymentStatus));
            vm.Totals.Add(new ReceiptTotal("Consultation fee", visit.ConsultationFee, emphasis: true));
            vm.BackUrl = Url.Action(nameof(Details), new { id });
            return View("ThermalReceipt", vm);
        }

        public async Task<IActionResult> Details(int id)
        {
            var visit = await _opdService.GetOPDVisitByIdAsync(id);
            if (visit == null)
            {
                return NotFound();
            }

            var patient = await _patientService.GetPatientByIdAsync(visit.PatientId);
            var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == visit.DoctorId);

            var viewModel = new OPDVisitDetailsViewModel
            {
                Visit = new OPDVisitDto
                {
                    Id = visit.Id,
                    PatientId = visit.PatientId,
                    PatientName = visit.Patient != null ? $"{visit.Patient.FirstName} {visit.Patient.LastName}" : "Unknown",
                    DoctorId = visit.DoctorId,
                    DoctorName = visit.Doctor != null ? $"{visit.Doctor.FirstName} {visit.Doctor.LastName}" : "Unknown",
                    VisitDate = visit.VisitDate,
                    Symptoms = visit.Symptoms,
                    Diagnosis = visit.Diagnosis,
                    Treatment = visit.Treatment,
                    Prescription = visit.Prescription,
                    Notes = visit.Notes,
                    ConsultationFee = visit.ConsultationFee,
                    PaymentStatus = visit.PaymentStatus,
                    CreatedDate = visit.CreatedDate,
                    CreatedBy = visit.CreatedBy
                },
                Patient = patient != null ? new PatientPortalDto
                {
                    Id = patient.Id.ToString(),
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    Email = patient.Email,
                    Phone = patient.Phone,
                    DateOfBirth = patient.DateOfBirth,
                    Gender = patient.Gender,
                    Address = patient.Address
                } : new PatientPortalDto(),
                Doctor = doctor != null ? new StaffDto
                {
                    Id = doctor.Id.ToString(),
                    FirstName = doctor.FirstName,
                    LastName = doctor.LastName,
                    Email = doctor.Email,
                    Phone = doctor.Phone,
                    EmployeeId = doctor.EmployeeId,
                    Department = doctor.Department != null ? doctor.Department.Name : doctor.Specialization
                } : new StaffDto()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Create(int? patientId, int? doctorId)
        {
            var patients = await HttpContext.PatientChoicesAsync();
            // OPDVisit.DoctorId is an int FK into the Doctors table (see Models/OPD.cs), not the
            // Staff table (whose Id is a string ApplicationUser Id) - must source from Doctors.
            var doctors = await _context.Doctors.Where(d => d.IsActive).OrderBy(d => d.FirstName).ToListAsync();

            var viewModel = new CreateOPDVisitViewModel
            {
                Visit = new OPDVisitCreateDto
                {
                    VisitDate = DateTime.Now,
                    PatientId = patientId ?? 0,
                    DoctorId = doctorId ?? 0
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
                SelectedPatientId = patientId,
                SelectedDoctorId = doctorId
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateOPDVisitViewModel model)
        {
            if (ModelState.IsValid)
            {
                var visit = new OPDVisit
                {
                    PatientId = model.Visit.PatientId,
                    DoctorId = model.Visit.DoctorId,
                    VisitDate = model.Visit.VisitDate,
                    Symptoms = model.Visit.Symptoms,
                    Diagnosis = model.Visit.Diagnosis,
                    Treatment = model.Visit.Treatment,
                    Prescription = model.Visit.Prescription,
                    Notes = model.Visit.Notes,
                    ConsultationFee = model.Visit.ConsultationFee,
                    PaymentStatus = model.Visit.PaymentStatus,
                    CreatedBy = User.Identity.Name
                };

                var createdVisit = await _opdService.CreateOPDVisitAsync(visit);

                // Link OPD visit to billing by creating a consultation bill.
                if (createdVisit.ConsultationFee > 0 && !string.Equals(createdVisit.PaymentStatus, "Waived", StringComparison.OrdinalIgnoreCase))
                {
                    var isPaid = string.Equals(createdVisit.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase);
                    var bill = new Bill
                    {
                        PatientId = createdVisit.PatientId,
                        BillDate = createdVisit.VisitDate,
                        DueDate = createdVisit.VisitDate.Date,
                        TotalAmount = createdVisit.ConsultationFee,
                        BillType = "OPD",
                        Notes = MedyxHMS.Services.Implementations.BillingService.NoteForVisit(createdVisit.Id),
                        CreatedBy = User.Identity?.Name ?? "System",
                        BillItems = new List<BillItem>
                        {
                            new BillItem
                            {
                                ItemName = "OPD Consultation",
                                ItemType = "Service",
                                Quantity = 1,
                                UnitPrice = createdVisit.ConsultationFee,
                                TotalPrice = createdVisit.ConsultationFee,
                                Description = $"Consultation charge for OPD Visit #{createdVisit.Id}",
                                CreatedDate = DateTime.Now
                            }
                        }
                    };

                    var createdBill = await _billingService.CreateBillAsync(bill);
                    if (isPaid && createdBill != null && !await _billingService.ProcessPaymentAsync(new Payment
                        {
                            BillId = createdBill.Id, Amount = createdBill.TotalAmount, PaymentMethod = "Cash", TransactionId = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                            PaymentGateway = "Internal", Notes = "Marked as paid when the visit was recorded; the way of payment was not asked.", ProcessedBy = User.Identity?.Name ?? "System"
                        }, notMoreThanOwed: true))
                        TempData["Error"] = "The payment was not booked. Record it on the bill.";
                    TempData["Success"] = createdBill != null
                        ? $"OPD visit created successfully. Bill {createdBill.BillNumber} generated."
                        : "OPD visit created successfully.";
                }
                else
                {
                    TempData["Success"] = "OPD visit created successfully.";
                }

                return RedirectToAction(nameof(Index));
            }

            // Reload dropdown data if validation fails
            var patients = await HttpContext.PatientChoicesAsync();
            var doctors = await _context.Doctors.Where(d => d.IsActive).OrderBy(d => d.FirstName).ToListAsync();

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

            return View(model);
        }

        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.OPDVisit), IdField = "VisitId")]
        public async Task<IActionResult> Edit(int id)
        {
            var visit = await _opdService.GetOPDVisitByIdAsync(id);
            if (visit == null)
            {
                return NotFound();
            }

            var patient = await _patientService.GetPatientByIdAsync(visit.PatientId);
            var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == visit.DoctorId);

            var viewModel = new EditOPDVisitViewModel
            {
                VisitId = visit.Id,
                Visit = new OPDVisitUpdateDto
                {
                    Id = visit.Id,
                    Diagnosis = visit.Diagnosis,
                    Treatment = visit.Treatment,
                    Prescription = visit.Prescription,
                    Notes = visit.Notes,
                    PaymentStatus = visit.PaymentStatus
                },
                CurrentVisit = new OPDVisitDto
                {
                    Id = visit.Id,
                    PatientId = visit.PatientId,
                    PatientName = visit.Patient != null ? $"{visit.Patient.FirstName} {visit.Patient.LastName}" : "Unknown",
                    DoctorId = visit.DoctorId,
                    DoctorName = visit.Doctor != null ? $"{visit.Doctor.FirstName} {visit.Doctor.LastName}" : "Unknown",
                    VisitDate = visit.VisitDate,
                    Symptoms = visit.Symptoms,
                    Diagnosis = visit.Diagnosis,
                    Treatment = visit.Treatment,
                    Prescription = visit.Prescription,
                    Notes = visit.Notes,
                    ConsultationFee = visit.ConsultationFee,
                    PaymentStatus = visit.PaymentStatus,
                    CreatedDate = visit.CreatedDate,
                    CreatedBy = visit.CreatedBy
                },
                Patient = patient != null ? new PatientPortalDto
                {
                    Id = patient.Id.ToString(),
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    Email = patient.Email,
                    Phone = patient.Phone,
                    DateOfBirth = patient.DateOfBirth,
                    Gender = patient.Gender,
                    Address = patient.Address
                } : new PatientPortalDto(),
                Doctor = doctor != null ? new StaffDto
                {
                    Id = doctor.Id.ToString(),
                    FirstName = doctor.FirstName,
                    LastName = doctor.LastName,
                    Email = doctor.Email,
                    Phone = doctor.Phone,
                    EmployeeId = doctor.EmployeeId,
                    Department = doctor.Department != null ? doctor.Department.Name : doctor.Specialization
                } : new StaffDto()
            };

            // Load note history
            viewModel.NoteHistory = await _context.VisitNoteHistories
                .Where(h => h.OPDVisitId == id)
                .OrderByDescending(h => h.UpdatedAtUtc)
                .Take(20)
                .ToListAsync();

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.OPDVisit), IdField = "VisitId")]
        public async Task<IActionResult> Edit(EditOPDVisitViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingVisit = await _opdService.GetOPDVisitByIdAsync(model.VisitId);
                if (existingVisit == null)
                {
                    return NotFound();
                }

                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
                var oldNotes = existingVisit.Notes ?? "";
                var newNotes = model.Visit.Notes ?? "";

                // Save note history if notes changed
                if (!string.Equals(oldNotes, newNotes, StringComparison.Ordinal))
                {
                    _context.VisitNoteHistories.Add(new VisitNoteHistory
                    {
                        OPDVisitId = existingVisit.Id,
                        Notes = newNotes,
                        UpdatedBy = currentUserId,
                        UpdatedAtUtc = DateTime.UtcNow
                    });

                    // Notify patient
                    var patient = await _patientService.GetPatientByIdAsync(existingVisit.PatientId);
                    if (patient?.UserId != null)
                    {
                        await _notificationService.CreateForUserAsync(
                            patient.UserId,
                            "Doctor updated your visit notes",
                            $"Notes for your OPD visit on {existingVisit.VisitDate:MMM dd, yyyy} have been updated.",
                            "DoctorNote",
                            nameof(OPDVisit),
                            existingVisit.Id.ToString());
                    }
                }

                existingVisit.Diagnosis = model.Visit.Diagnosis;
                existingVisit.Treatment = model.Visit.Treatment;
                existingVisit.Prescription = model.Visit.Prescription;
                existingVisit.Notes = model.Visit.Notes;
                // With a bill the money decides: the status follows the payments booked on it.
                var billNote = MedyxHMS.Services.Implementations.BillingService.NoteForVisit(existingVisit.Id);
                var visitBill = await _context.Bills.AsNoTracking().Where(b => b.PatientId == existingVisit.PatientId && b.Notes == billNote).Select(b => new { b.BillNumber, b.PendingAmount }).FirstOrDefaultAsync();
                if (visitBill == null) existingVisit.PaymentStatus = model.Visit.PaymentStatus;
                else
                {
                    existingVisit.PaymentStatus = visitBill.PendingAmount <= 0 ? "Paid" : "Pending";
                    if (visitBill.PendingAmount > 0 && model.Visit.PaymentStatus == "Paid")
                        TempData["Error"] = $"Bill {visitBill.BillNumber} is still open. Record the payment on the bill; the visit then shows Paid.";
                }

                await _opdService.UpdateOPDVisitAsync(existingVisit);
                await _context.SaveChangesAsync();
                TempData["Success"] = "OPD visit updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            // Reload current visit data if validation fails
            var visit = await _opdService.GetOPDVisitByIdAsync(model.VisitId);
            if (visit != null)
            {
                var patient = await _patientService.GetPatientByIdAsync(visit.PatientId);
                var doctor = await _context.Doctors.Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == visit.DoctorId);

                model.CurrentVisit = new OPDVisitDto
                {
                    Id = visit.Id,
                    PatientId = visit.PatientId,
                    PatientName = visit.Patient != null ? $"{visit.Patient.FirstName} {visit.Patient.LastName}" : "Unknown",
                    DoctorId = visit.DoctorId,
                    DoctorName = visit.Doctor != null ? $"{visit.Doctor.FirstName} {visit.Doctor.LastName}" : "Unknown",
                    VisitDate = visit.VisitDate,
                    Symptoms = visit.Symptoms,
                    Diagnosis = visit.Diagnosis,
                    Treatment = visit.Treatment,
                    Prescription = visit.Prescription,
                    Notes = visit.Notes,
                    ConsultationFee = visit.ConsultationFee,
                    PaymentStatus = visit.PaymentStatus,
                    CreatedDate = visit.CreatedDate,
                    CreatedBy = visit.CreatedBy
                };

                model.Patient = patient != null ? new PatientPortalDto
                {
                    Id = patient.Id.ToString(),
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    Email = patient.Email,
                    Phone = patient.Phone,
                    DateOfBirth = patient.DateOfBirth,
                    Gender = patient.Gender,
                    Address = patient.Address
                } : new PatientPortalDto();

                model.Doctor = doctor != null ? new StaffDto
                {
                    Id = doctor.Id.ToString(),
                    FirstName = doctor.FirstName,
                    LastName = doctor.LastName,
                    Email = doctor.Email,
                    Phone = doctor.Phone,
                    EmployeeId = doctor.EmployeeId,
                    Department = doctor.Department != null ? doctor.Department.Name : doctor.Specialization
                } : new StaffDto();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var visit = await _context.OPDVisits.AsNoTracking().Include(v => v.NoteHistory).FirstOrDefaultAsync(v => v.Id == id);
                // What a doctor has written belongs to the medical record: only an administrator removes such a visit, and the audit log keeps the text.
                var written = visit == null ? "" : string.Join("; ", new[] { ("symptoms", visit.Symptoms), ("diagnosis", visit.Diagnosis), ("treatment", visit.Treatment), ("prescription", visit.Prescription), ("notes", visit.Notes) }
                    .Concat(visit.NoteHistory.OrderBy(n => n.UpdatedAtUtc).Select(n => ($"note of {n.UpdatedAtUtc:yyyy-MM-dd HH:mm} UTC by {n.UpdatedBy}", n.Notes))).Where(x => !string.IsNullOrWhiteSpace(x.Item2)).Select(x => $"{x.Item1}: {x.Item2}"));
                var treated = visit != null && (visit.NoteHistory.Count > 0 || new[] { visit.Diagnosis, visit.Treatment, visit.Prescription }.Any(x => !string.IsNullOrWhiteSpace(x)));
                if (treated && !User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
                {
                    TempData["Error"] = "This visit already has a diagnosis, a treatment or notes. They belong to the medical record; only an administrator can delete the visit.";
                    return RedirectToAction(nameof(Index));
                }
                var result = await _opdService.DeleteOPDVisitAsync(id);
                if (result && visit != null)
                    await HttpContext.RequestServices.GetRequiredService<IAuditService>().LogActivityAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, "DELETE", "OPDVisit", id.ToString(), $"Patient {visit.PatientId}, doctor {visit.DoctorId}, visit of {visit.VisitDate:yyyy-MM-dd HH:mm}{(written.Length > 0 ? "; " + written : "")}");
                if (result)
                {
                    TempData["Success"] = "OPD visit deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Failed to delete OPD visit.";
                }
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This OPD visit cannot be deleted because it has related records (e.g. bills or prescriptions).";
            }
            return RedirectToAction(nameof(Index));
        }

        // AJAX endpoints for dynamic content
        [HttpGet]
        public async Task<IActionResult> GetPatientDetails(int patientId)
        {
            var patient = await _patientService.GetPatientByIdAsync(patientId);
            if (patient == null)
            {
                return Json(new { success = false });
            }

            return Json(new
            {
                success = true,
                patient = new
                {
                    id = patient.Id,
                    name = $"{patient.FirstName} {patient.LastName}",
                    phone = patient.Phone,
                    email = patient.Email,
                    dateOfBirth = patient.DateOfBirth.ToString("yyyy-MM-dd"),
                    gender = patient.Gender
                }
            });
        }

        // Is the doctor free on this day? The booked times tell which hours are taken.
        [HttpGet]
        public async Task<IActionResult> GetDoctorSchedule(int doctorId, DateTime date)
        {
            var active = await _context.Doctors.AnyAsync(d => d.Id == doctorId && d.IsActive);
            var booked = await _context.Appointments.IgnoreQueryFilters()
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate >= date.Date && a.AppointmentDate < date.Date.AddDays(1) && a.Status != "Cancelled")
                .OrderBy(a => a.AppointmentTime).Select(a => a.AppointmentTime).ToListAsync();
            return Json(new { available = active && date.Date >= DateTime.Today, bookedTimes = booked.Select(t => t.ToString(@"hh\:mm")) });
        }
    }
}
