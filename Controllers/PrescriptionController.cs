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

// Purpose: Contains application code for PrescriptionController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Doctor,Nurse,Staff,Pharmacist")]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Stock)]
    public class PrescriptionController : Controller
    {
        private readonly IPrescriptionService _prescriptionService;
        private readonly IPatientService _patientService;
        private readonly IBillingService _billingService;
        private readonly IAuditService _auditService;
        private readonly ApplicationDbContext _context;

        public PrescriptionController(
            IPrescriptionService prescriptionService,
            IPatientService patientService,
            IBillingService billingService,
            IAuditService auditService,
            ApplicationDbContext context)
        {
            _prescriptionService = prescriptionService;
            _patientService = patientService;
            _billingService = billingService;
            _auditService = auditService;
            _context = context;
        }

        #region Prescriptions

        // List all prescriptions
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, int? patientId = null, string? search = null, DateTime? from = null, DateTime? to = null)
        {
            var prescriptions = _context.Prescriptions.AsNoTracking().Include(p => p.Medicine).Include(p => p.PharmacyBill).AsQueryable();
            if (patientId.HasValue) prescriptions = prescriptions.Where(p => p.PharmacyBill.PatientId == patientId.Value);
            foreach (var word in (search ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
                prescriptions = prescriptions.Where(p => p.Medicine.Name.Contains(word) || p.PharmacyBill.Patient.FirstName.Contains(word) || p.PharmacyBill.Patient.LastName.Contains(word));
            if (from.HasValue) prescriptions = prescriptions.Where(p => p.CreatedDate >= from.Value.Date);
            if (to.HasValue) prescriptions = prescriptions.Where(p => p.CreatedDate < to.Value.Date.AddDays(1));
            var (prescriptionList, info) = await prescriptions.OrderByDescending(p => p.CreatedDate).ThenByDescending(p => p.Id).PageAsync(page, pageSize);

            var viewModel = new PrescriptionListViewModel
            {
                CurrentPage = info.Page,
                PageSize = info.Size,
                TotalRecords = info.Total,
                PatientId = patientId,
                Search = search,
                FromDate = from,
                ToDate = to,
                Prescriptions = prescriptionList.Select(p => new PrescriptionDto
                {
                    Id = p.Id,
                    PharmacyBillId = p.PharmacyBillId,
                    MedicineId = p.MedicineId,
                    MedicineName = p.Medicine?.Name,
                    Dosage = p.Dosage,
                    Frequency = p.Frequency,
                    Duration = p.Duration,
                    Quantity = p.Quantity,
                    UnitPrice = p.UnitPrice,
                    TotalPrice = p.TotalPrice,
                    Instructions = p.Instructions,
                    CreatedDate = p.CreatedDate
                }).ToList()
            };

            return View(viewModel);
        }

        // GET: /Prescription/ThermalPharmacyBill/5 – pharmacy bill (all medicines on it) for receipt printers.
        [HttpGet]
        public async Task<IActionResult> ThermalPharmacyBill(int id, int? w, int? prescriptionId, [FromServices] IReceiptPrintService receiptPrint)
        {
            var bill = await _context.PharmacyBills
                .Include(b => b.Patient)
                .Include(b => b.Prescriptions).ThenInclude(p => p.Medicine)
                .FirstOrDefaultAsync(b => b.Id == id);
            if (bill == null)
            {
                return NotFound();
            }

            var vm = await receiptPrint.CreateAsync("Pharmacy Bill", bill.HospitalId, w, User.Identity?.Name);
            vm.HighlightLabel = "Bill No.";
            vm.Highlight = string.IsNullOrWhiteSpace(bill.BillNumber) ? $"PH-{bill.Id}" : bill.BillNumber;
            vm.Lines.Add(new ReceiptLine("Date", bill.BillDate.ToString("dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture)));
            vm.Lines.Add(new ReceiptLine("Patient", bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}".Trim() : "Unknown"));
            if (!string.IsNullOrWhiteSpace(bill.Patient?.PatientId)) vm.Lines.Add(new ReceiptLine("Patient ID", bill.Patient!.PatientId));
            if (!string.IsNullOrWhiteSpace(bill.PaymentMethod)) vm.Lines.Add(new ReceiptLine("Method", bill.PaymentMethod));
            vm.Lines.Add(new ReceiptLine("Status", string.IsNullOrWhiteSpace(bill.Status) ? "-" : bill.Status));

            vm.Items = (bill.Prescriptions ?? new List<Prescription>()).OrderBy(p => p.Id).Select(p => new ReceiptItem
            {
                Description = string.Join(" - ", new[] { p.Medicine?.Name ?? $"Medicine #{p.MedicineId}", p.Dosage, p.Frequency }.Where(x => !string.IsNullOrWhiteSpace(x))),
                Quantity = p.Quantity,
                UnitPrice = p.UnitPrice,
                Amount = p.TotalPrice > 0 ? p.TotalPrice : p.Quantity * p.UnitPrice
            }).ToList();

            // A receipt must add up: the total is the sum of the medicines listed. Older bills can carry a stale stored
            // total (prescriptions added later did not update it), which is pointed out instead of printed as the total.
            var itemsTotal = vm.Items.Sum(i => i.Amount);
            var total = vm.Items.Count > 0 ? itemsTotal : bill.TotalAmount;
            if (vm.Items.Count > 0 && bill.TotalAmount != itemsTotal)
            {
                vm.Note = $"Bill total on record: {vm.Settings.FormatMoney(bill.TotalAmount)} - please check the bill.";
            }
            vm.Totals.Add(new ReceiptTotal("Total", total, emphasis: true));
            vm.Totals.Add(new ReceiptTotal("Paid", bill.PaidAmount));
            vm.Totals.Add(new ReceiptTotal("Balance due", Math.Max(0, total - bill.PaidAmount), emphasis: true));
            vm.BackUrl = prescriptionId.HasValue ? Url.Action(nameof(Details), new { id = prescriptionId.Value }) : Url.Action(nameof(Index));
            return View("ThermalReceipt", vm);
        }

        // Get prescription details
        [HttpGet]
        public async Task<IActionResult> Details(int id, [FromServices] PrescriptionSafetyService safety)
        {
            var prescription = await _prescriptionService.GetPrescriptionByIdAsync(id);
            if (prescription == null)
            {
                return NotFound();
            }

            var dto = new PrescriptionDto
            {
                Id = prescription.Id,
                PharmacyBillId = prescription.PharmacyBillId,
                MedicineId = prescription.MedicineId,
                MedicineName = prescription.Medicine?.Name,
                Dosage = prescription.Dosage,
                Frequency = prescription.Frequency,
                Duration = prescription.Duration,
                Quantity = prescription.Quantity,
                UnitPrice = prescription.UnitPrice,
                TotalPrice = prescription.TotalPrice,
                Instructions = prescription.Instructions,
                CreatedDate = prescription.CreatedDate
            };

            ViewBag.Bill = await _context.PharmacyBills.AsNoTracking().FirstOrDefaultAsync(b => b.Id == prescription.PharmacyBillId);
            var alerts = await safety.AlertsAsync(id);
            ViewBag.Alerts = alerts;
            ViewBag.MayRead = alerts.Count > 0 && await safety.MayReadAsync(prescription.PharmacyBill.PatientId);
            return View(dto);
        }

        /// <summary>Records what a patient pays for the medicines of a pharmacy bill, at most what is owed.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Pharmacist,Staff")]
        public async Task<IActionResult> PayBill(int id, int prescriptionId, decimal amount, string method)
        {
            var bill = await _context.PharmacyBills.FirstOrDefaultAsync(b => b.Id == id);
            if (bill == null) return NotFound();
            var owed = bill.TotalAmount - bill.PaidAmount;
            if (bill.Status == "Cancelled") TempData["Error"] = "This bill is cancelled.";
            else if (owed <= 0) TempData["Error"] = "This bill is already paid.";
            else if (amount <= 0 || amount != Math.Round(amount, 2)) TempData["Error"] = "Enter the amount that was paid.";
            else if (amount > owed) TempData["Error"] = $"Only {owed:N2} is owed on this bill.";
            else if (!PharmacyPaymentMethods.Contains(method)) TempData["Error"] = "Choose how it was paid.";
            else
            {
                var before = $"Paid: {bill.PaidAmount:N2}, status: {bill.Status}";
                bill.PaidAmount += amount;
                bill.PaymentMethod = method;
                if (bill.PaidAmount == bill.TotalAmount) bill.Status = "Paid";
                await _context.SaveChangesAsync();
                await _auditService.LogActivityAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, "PAYMENT", "PharmacyBill", bill.Id.ToString(), before,
                    $"{amount:N2} {method}, paid: {bill.PaidAmount:N2} of {bill.TotalAmount:N2}, status: {bill.Status}");
                TempData["Success"] = $"Payment recorded on pharmacy bill {bill.BillNumber}.";
            }
            return RedirectToAction(nameof(Details), new { id = prescriptionId });
        }

        public static readonly string[] PharmacyPaymentMethods = { "Cash", "Card", "Bank transfer", "Mobile wallet" };

        // Get prescription create form
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff")]
        public async Task<IActionResult> Create(int? pharmacyBillId)
        {
            var medicines = await _prescriptionService.GetMedicinesForNewPrescriptionsAsync();
            var pharmacyBills = await GetPharmacyBillOptionsAsync();

            var viewModel = new CreatePrescriptionViewModel
            {
                Prescription = new PrescriptionCreateDto
                {
                    PharmacyBillId = pharmacyBillId ?? 0,
                    Duration = 7
                },
                Medicines = medicines.Select(m => new MedicineDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    GenericName = m.GenericName,
                    DosageForm = m.DosageForm,
                    Strength = m.Strength,
                    UnitPrice = m.UnitPrice,
                    StockQuantity = m.StockQuantity
                }).ToList(),
                PharmacyBills = pharmacyBills,
                SelectedPharmacyBillId = pharmacyBillId
            };
            ViewBag.Patients = await GetPatientOptionsAsync();
            ViewBag.DoseLimits = await SubstancesWithLimitAsync();

            return View(viewModel);
        }

        // Post prescription create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Doctor,Staff")]
        public async Task<IActionResult> Create(CreatePrescriptionViewModel model, [FromServices] PrescriptionSafetyService safety)
        {
            // A prescription goes onto a pharmacy bill: an existing one, or a new bill for the chosen patient.
            if (model.Prescription.PharmacyBillId <= 0)
            {
                if (!(model.Prescription.PatientId > 0) || !await _context.Patients.AnyAsync(p => p.Id == model.Prescription.PatientId))
                    ModelState.AddModelError("Prescription.PatientId", "Choose the patient for the new pharmacy bill.");
            }
            else if (!await _context.PharmacyBills.AnyAsync(b => b.Id == model.Prescription.PharmacyBillId && b.Status != "Cancelled"))
            {
                ModelState.AddModelError("Prescription.PharmacyBillId", "Choose an open pharmacy bill.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var saved = await safety.PrescribeAsync(new PrescriptionRequest
                    {
                        PharmacyBillId = model.Prescription.PharmacyBillId,
                        PatientId = model.Prescription.PatientId,
                        // The hospital whose pharmacy dispenses (matters when all hospitals are shown).
                        HospitalId = await _context.HospitalForNewRecordsAsync(),
                        MedicineId = model.Prescription.MedicineId,
                        Dosage = model.Prescription.Dosage,
                        Frequency = model.Prescription.Frequency,
                        Duration = model.Prescription.Duration,
                        Quantity = model.Prescription.Quantity,
                        UnitPrice = model.Prescription.UnitPrice,
                        Instructions = model.Prescription.Instructions,
                        OverrideReason = model.OverrideReason,
                        AlertsSeen = model.AlertsSeen
                    });
                    TempData["Success"] = $"Prescription added to pharmacy bill {saved.BillNumber}."
                        + (saved.HasDoseLimit ? "" : " The dose was not checked: the hospital has no dose limit for this medicine.");
                    // What the checks found is read on the page of the prescription.
                    return saved.Findings.Count > 0 ? RedirectToAction(nameof(Details), new { id = saved.Prescription.Id }) : RedirectToAction(nameof(Index));
                }
                catch (ClinicalException ex)
                {
                    ModelState.AddModelError("", ex.ForUser());
                    if (ex is ChartRestrictedException restricted) ViewBag.Confidential = restricted.PatientId;
                }
                catch (InvalidOperationException ex)
                {
                    // Not enough stock, or a medicine of another hospital's pharmacy: show the reason on the form.
                    ModelState.AddModelError("Prescription.Quantity", ex.ForUser());
                }
                if (safety.Findings.Count > 0)
                {
                    ViewBag.Findings = safety.Findings;
                    var patientId = model.Prescription.PharmacyBillId > 0
                        ? await _context.PharmacyBills.Where(b => b.Id == model.Prescription.PharmacyBillId).Select(b => b.PatientId).FirstOrDefaultAsync()
                        : model.Prescription.PatientId ?? 0;
                    ViewBag.MayRead = await safety.MayReadAsync(patientId);
                }
            }

            return await CreateFormAgainAsync(model);
        }

        /// <summary>The prescription form shown again (validation messages, stock refused).</summary>
        private async Task<IActionResult> CreateFormAgainAsync(CreatePrescriptionViewModel model)
        {
            var medicines = await _prescriptionService.GetMedicinesForNewPrescriptionsAsync();
            model.Medicines = medicines.Select(m => new MedicineDto
            {
                Id = m.Id,
                Name = m.Name,
                GenericName = m.GenericName,
                DosageForm = m.DosageForm,
                Strength = m.Strength,
                UnitPrice = m.UnitPrice,
                StockQuantity = m.StockQuantity
            }).ToList();
            model.PharmacyBills = await GetPharmacyBillOptionsAsync();
            ViewBag.Patients = await GetPatientOptionsAsync();
            ViewBag.DoseLimits = await SubstancesWithLimitAsync();

            return View(model);
        }

        private Task<int> SubstancesWithLimitAsync() =>
            _context.DoseLimits.Where(l => l.Status == DoseLimit.Approved).Select(l => l.Substance).Distinct().CountAsync();

        private async Task<List<Patient>> GetPatientOptionsAsync() =>
            await HttpContext.PatientChoicesAsync();

        // Delete prescription
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var medicineId = await _context.Prescriptions.Where(p => p.Id == id).Select(p => p.MedicineId).FirstOrDefaultAsync();
                var controlled = await _prescriptionService.IsControlledAsync(medicineId);
                var result = await _prescriptionService.DeletePrescriptionAsync(id);
                if (result)
                {
                    await _auditService.LogActivityAsync(
                        User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                        "DELETE",
                        "Prescription",
                        id.ToString(),
                        "",
                        ""
                    );

                    TempData["Success"] = controlled
                        ? "Prescription deleted and the bill reduced. The register of the controlled medicine was not changed: correct the entry there if it was wrong."
                        : "Prescription deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Failed to delete prescription.";
                }
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This prescription cannot be deleted because it has related records.";
            }
            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Medicines

        // List all medicines
        [HttpGet]
        public async Task<IActionResult> Medicines(int page = 1, int pageSize = 10, string search = "")
        {
            var medicines = await _prescriptionService.GetAllMedicinesAsync();

            if (!string.IsNullOrEmpty(search))
            {
                medicines = medicines.Where(m => m.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                               m.GenericName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var medicineList = medicines
                .OrderBy(m => m.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new MedicineListViewModel
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalRecords = medicines.Count(),
                SearchTerm = search,
                Medicines = medicineList.Select(m => new MedicineDto
                {
                    Id = m.Id,
                    HospitalId = m.HospitalId,
                    Name = m.Name,
                    GenericName = m.GenericName,
                    Category = m.Category,
                    DosageForm = m.DosageForm,
                    Strength = m.Strength,
                    Manufacturer = m.Manufacturer,
                    UnitPrice = m.UnitPrice,
                    StockQuantity = m.StockQuantity,
                    MinStockLevel = m.MinStockLevel,
                    ExpiryDate = m.ExpiryDate,
                    BatchNumber = m.BatchNumber,
                    IsActive = m.IsActive,
                    CreatedDate = m.CreatedDate
                }).ToList()
            };

            var shown = medicineList.Select(m => m.Id).ToList();
            ViewBag.Controlled = (await _context.ControlledMedicines.Where(c => c.EndedAt == null && shown.Contains(c.MedicineId)).Select(c => c.MedicineId).ToListAsync()).ToHashSet();
            return View(viewModel);
        }

        // Get medicine details
        [HttpGet]
        public async Task<IActionResult> MedicineDetails(int id)
        {
            var medicine = await _prescriptionService.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            var dto = new MedicineDto
            {
                Id = medicine.Id,
                Name = medicine.Name,
                GenericName = medicine.GenericName,
                Category = medicine.Category,
                DosageForm = medicine.DosageForm,
                Strength = medicine.Strength,
                Manufacturer = medicine.Manufacturer,
                UnitPrice = medicine.UnitPrice,
                StockQuantity = medicine.StockQuantity,
                MinStockLevel = medicine.MinStockLevel,
                ExpiryDate = medicine.ExpiryDate,
                BatchNumber = medicine.BatchNumber,
                IsActive = medicine.IsActive,
                CreatedDate = medicine.CreatedDate
            };

            return View(dto);
        }

        // Get medicine create form
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin,Pharmacist")]
        public IActionResult CreateMedicine()
        {
            return View(new MedicineCreateDto { IsActive = true });
        }

        // Post medicine create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Pharmacist")]
        public async Task<IActionResult> CreateMedicine(MedicineCreateDto model)
        {
            if (ModelState.IsValid)
            {
                var medicine = new Medicine
                {
                    Name = model.Name,
                    GenericName = model.GenericName,
                    Category = model.Category,
                    DosageForm = model.DosageForm,
                    Strength = model.Strength,
                    Manufacturer = model.Manufacturer,
                    UnitPrice = model.UnitPrice,
                    StockQuantity = model.StockQuantity,
                    MinStockLevel = model.MinStockLevel,
                    ExpiryDate = model.ExpiryDate,
                    BatchNumber = model.BatchNumber,
                    IsActive = model.IsActive
                };

                await _prescriptionService.CreateMedicineAsync(medicine);

                await _auditService.LogActivityAsync(
                    User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    "CREATE",
                    "Medicine",
                    medicine.Id.ToString(),
                    null,
                    $"Name: {medicine.Name}, StockQuantity: {medicine.StockQuantity}"
                );

                TempData["Success"] = "Medicine created successfully.";
                return RedirectToAction(nameof(Medicines));
            }

            return View(model);
        }

        // Get medicine edit form
        [HttpGet]
        [Authorize(Roles = "Admin,SuperAdmin,Pharmacist")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Medicine))]
        public async Task<IActionResult> EditMedicine(int id)
        {
            var medicine = await _prescriptionService.GetMedicineByIdAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            ViewBag.Controlled = await _prescriptionService.IsControlledAsync(id);
            var model = new MedicineUpdateDto
            {
                Id = medicine.Id,
                Name = medicine.Name,
                GenericName = medicine.GenericName,
                Category = medicine.Category,
                DosageForm = medicine.DosageForm,
                Strength = medicine.Strength,
                Manufacturer = medicine.Manufacturer,
                BatchNumber = medicine.BatchNumber,
                UnitPrice = medicine.UnitPrice,
                StockQuantity = medicine.StockQuantity,
                MinStockLevel = medicine.MinStockLevel,
                ExpiryDate = medicine.ExpiryDate,
                IsActive = medicine.IsActive
            };

            return View(model);
        }

        // Post medicine edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin,Pharmacist")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.Medicine))]
        public async Task<IActionResult> EditMedicine(MedicineUpdateDto model)
        {
            var medicine = await _prescriptionService.GetMedicineByIdAsync(model.Id);
            if (medicine == null)
            {
                return NotFound();
            }

            ViewBag.Controlled = await _prescriptionService.IsControlledAsync(model.Id);
            if (ViewBag.Controlled)
            {
                // The number in the pharmacy is the balance of the register, signed by two people.
                if (model.StockQuantity.HasValue && model.StockQuantity != medicine.StockQuantity)
                    ModelState.AddModelError(nameof(model.StockQuantity), "This is a controlled medicine. Its stock only changes through the register under Controlled Medicines.");
                if (model.IsActive == false)
                    ModelState.AddModelError(nameof(model.IsActive), "This is a controlled medicine. End the control under Controlled Medicines first.");
            }

            if (ModelState.IsValid)
            {
                if (!string.IsNullOrEmpty(model.Name))
                    medicine.Name = model.Name;
                if (!string.IsNullOrEmpty(model.GenericName))
                    medicine.GenericName = model.GenericName;
                if (!string.IsNullOrEmpty(model.Category))
                    medicine.Category = model.Category;
                if (!string.IsNullOrEmpty(model.DosageForm))
                    medicine.DosageForm = model.DosageForm;
                if (!string.IsNullOrEmpty(model.Strength))
                    medicine.Strength = model.Strength;
                if (!string.IsNullOrEmpty(model.Manufacturer))
                    medicine.Manufacturer = model.Manufacturer;
                if (!string.IsNullOrEmpty(model.BatchNumber))
                    medicine.BatchNumber = model.BatchNumber;
                if (model.UnitPrice.HasValue)
                    medicine.UnitPrice = model.UnitPrice.Value;
                if (model.StockQuantity.HasValue)
                    medicine.StockQuantity = model.StockQuantity.Value;
                if (model.MinStockLevel.HasValue)
                    medicine.MinStockLevel = model.MinStockLevel.Value;
                if (model.ExpiryDate.HasValue)
                    medicine.ExpiryDate = model.ExpiryDate.Value;
                if (model.IsActive.HasValue)
                    medicine.IsActive = model.IsActive.Value;

                await _prescriptionService.UpdateMedicineAsync(medicine);

                await _auditService.LogActivityAsync(
                    User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                    "UPDATE",
                    "Medicine",
                    medicine.Id.ToString(),
                    "",
                    $"Name: {medicine.Name}, StockQuantity: {medicine.StockQuantity}"
                );

                TempData["Success"] = "Medicine updated successfully.";
                return RedirectToAction(nameof(Medicines));
            }

            return View(model);
        }

        // AJAX: Get low stock medicines
        [HttpGet]
        public async Task<IActionResult> GetLowStockMedicines()
        {
            var medicines = await _prescriptionService.GetLowStockMedicinesAsync();
            return Json(new
            {
                success = true,
                medicines = medicines.Select(m => new
                {
                    id = m.Id,
                    name = m.Name,
                    stockQuantity = m.StockQuantity,
                    minStockLevel = m.MinStockLevel
                }).ToList()
            });
        }

        // AJAX: Get expiring medicines
        [HttpGet]
        public async Task<IActionResult> GetExpiringMedicines(int daysAhead = 30)
        {
            var medicines = await _prescriptionService.GetExpiringMedicinesAsync(daysAhead);
            return Json(new
            {
                success = true,
                medicines = medicines.Select(m => new
                {
                    id = m.Id,
                    name = m.Name,
                    expiryDate = m.ExpiryDate.ToString("yyyy-MM-dd"),
                    daysRemaining = (m.ExpiryDate.Date - DateTime.Now.Date).Days
                }).ToList()
            });
        }

        #endregion

        #region ViewModels

        public class PrescriptionListViewModel
        {
            public List<PrescriptionDto> Prescriptions { get; set; } = new();
            public int CurrentPage { get; set; } = 1;
            public int PageSize { get; set; } = 10;
            public int TotalRecords { get; set; }
            public int TotalPages => (TotalRecords + PageSize - 1) / PageSize;
            public bool HasPreviousPage => CurrentPage > 1;
            public bool HasNextPage => CurrentPage < TotalPages;
            public int? PatientId { get; set; }
            public string? Search { get; set; }
            public DateTime? FromDate { get; set; }
            public DateTime? ToDate { get; set; }
        }

        private async Task<List<PharmacyBillOption>> GetPharmacyBillOptionsAsync()
        {
            return await _context.PharmacyBills
                .Include(b => b.Patient)
                .OrderByDescending(b => b.BillDate)
                .Select(b => new PharmacyBillOption
                {
                    Id = b.Id,
                    Label = b.BillNumber + " - " + (b.Patient != null ? b.Patient.FirstName + " " + b.Patient.LastName : "Unknown Patient")
                })
                .ToListAsync();
        }

        public class CreatePrescriptionViewModel
        {
            public PrescriptionCreateDto Prescription { get; set; } = new();
            public List<MedicineDto> Medicines { get; set; } = new();
            public List<PharmacyBillOption> PharmacyBills { get; set; } = new();
            public int? SelectedPharmacyBillId { get; set; }
            /// <summary>Reason of the doctor for continuing in spite of an alert.</summary>
            public string? OverrideReason { get; set; }
            /// <summary>Which alerts were on the page when the reason was written.</summary>
            public string? AlertsSeen { get; set; }
        }

        public class PharmacyBillOption
        {
            public int Id { get; set; }
            public string Label { get; set; } = string.Empty;
        }

        public class MedicineListViewModel
        {
            public List<MedicineDto> Medicines { get; set; } = new();
            public int CurrentPage { get; set; } = 1;
            public int PageSize { get; set; } = 10;
            public int TotalRecords { get; set; }
            public int TotalPages => (TotalRecords + PageSize - 1) / PageSize;
            public bool HasPreviousPage => CurrentPage > 1;
            public bool HasNextPage => CurrentPage < TotalPages;
            public string SearchTerm { get; set; } = string.Empty;
        }

        #endregion
    }
}
