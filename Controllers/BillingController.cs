using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

// Purpose: Contains application code for BillingController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Accountant,Receptionist")] // aligned with seeded receptionist billing permissions
    public class BillingController : Controller
    {
        private readonly IBillingService _billingService;
        private readonly IExportService _exportService;
        private readonly ApplicationDbContext _db;
        private readonly IPaymentGatewayService _gatewayService;
        private readonly OnlinePaymentService _payments;

        public BillingController(IBillingService billingService, IExportService exportService, ApplicationDbContext db, IPaymentGatewayService gatewayService, OnlinePaymentService payments)
        {
            _billingService = billingService;
            _exportService = exportService;
            _db = db;
            _gatewayService = gatewayService;
            _payments = payments;
        }

        public async Task<IActionResult> Index(string filter = "all", int page = 1, int pageSize = 10)
        {
            var bills = _db.Bills.AsNoTracking().Include(b => b.Patient).Include(b => b.BillItems).Include(b => b.Payments).AsSplitQuery();
            if (!string.IsNullOrEmpty(filter) && filter != "all")
                bills = bills.Where(b => b.Status == filter);
            var (billList, info) = await bills.OrderByDescending(b => b.CreatedDate).ThenByDescending(b => b.Id).PageAsync(page, pageSize);

            var viewModel = new BillViewModel
            {
                CurrentPage = info.Page,
                PageSize = info.Size,
                TotalRecords = info.Total,
                Filter = filter,
                Bills = billList.Select(b => new DTOs.BillDto
                {
                    Id = b.Id.ToString(),
                    HospitalId = b.HospitalId,
                    BillNumber = b.BillNumber,
                    PatientId = b.PatientId,
                    PatientName = b.Patient != null ? $"{b.Patient.FirstName} {b.Patient.LastName}" : "Unknown",
                    AppointmentId = b.AppointmentId,
                    BillDate = b.BillDate,
                    DueDate = b.DueDate,
                    TotalAmount = b.TotalAmount,
                    PaidAmount = b.PaidAmount,
                    Status = b.Status,
                    Notes = b.Notes,
                    CreatedDate = b.CreatedDate,
                    UpdatedDate = b.UpdatedDate,
                    Items = b.BillItems?.Select(i => new DTOs.BillItemDto
                    {
                        Id = i.Id.ToString(),
                        BillId = i.BillId.ToString(),
                        Description = i.ItemName,
                        ItemType = i.ItemType,
                        Quantity = (int)i.Quantity,
                        UnitPrice = i.UnitPrice,
                        Amount = i.TotalPrice,
                        Category = i.ItemType,
                        CreatedDate = i.CreatedDate
                    }).ToList() ?? new List<DTOs.BillItemDto>(),
                    Payments = b.Payments?.Select(p => new DTOs.PaymentDto
                    {
                        Id = p.Id.ToString(),
                        BillId = p.BillId.ToString(),
                        PatientId = b.PatientId,
                        Amount = p.Amount,
                        PaymentDate = p.PaymentDate,
                        PaymentMethod = p.PaymentMethod,
                        TransactionId = p.TransactionId,
                        GatewayReference = p.PaymentGateway,
                        Status = p.Status,
                        Notes = p.Notes,
                        CreatedDate = p.PaymentDate
                    }).ToList() ?? new List<DTOs.PaymentDto>()
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Export(string format = "csv", string filter = "all")
        {
            format = (format ?? "csv").Trim().ToLowerInvariant();
            if (format != "csv" && format != "pdf")
                return BadRequest("Only CSV and PDF exports are supported.");

            var bills = await _billingService.GetAllBillsAsync();
            if (!string.IsNullOrEmpty(filter) && filter != "all")
                bills = bills.Where(b => string.Equals(b.Status, filter, StringComparison.OrdinalIgnoreCase));

            var headers = new[] { "Bill #", "Patient", "Bill Date", "Due Date", "Total", "Paid", "Pending", "Status" };
            var rows = bills
                .OrderByDescending(b => b.CreatedDate)
                .Select(b => (IReadOnlyList<string>)new[]
                {
                    b.BillNumber ?? string.Empty,
                    b.Patient != null ? (b.Patient.FirstName + " " + b.Patient.LastName).Trim() : "Unknown",
                    b.BillDate.ToString("yyyy-MM-dd"),
                    b.DueDate.ToString("yyyy-MM-dd"),
                    b.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture),
                    b.PaidAmount.ToString("0.00", CultureInfo.InvariantCulture),
                    (b.TotalAmount - b.PaidAmount).ToString("0.00", CultureInfo.InvariantCulture),
                    b.Status ?? string.Empty
                }).ToList();

            var title = "Billing Overview Export";
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if (format == "csv")
            {
                var bytes = _exportService.BuildCsv(title, headers, rows);
                return File(bytes, "text/csv", $"billing_{stamp}.csv");
            }

            var pdfBytes = _exportService.BuildPdfTable(title, headers, rows);
            return File(pdfBytes, "application/pdf", $"billing_{stamp}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReceipt(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
                return NotFound();

            // Invoice with the hospital letterhead and logo: patient, items, payments and the balance.
            var pdfBytes = _exportService.BuildReportPdf(_exportService.InvoiceDocument(bill));
            var safeBillNumber = string.IsNullOrWhiteSpace(bill.BillNumber) ? bill.Id.ToString(CultureInfo.InvariantCulture) : bill.BillNumber;
            return File(pdfBytes, "application/pdf", $"invoice_{safeBillNumber}.pdf");
        }

        // GET: /Billing/ThermalReceipt/5 – bill receipt for 80 mm / 58 mm receipt printers (?w=58 for 58 mm rolls).
        [HttpGet]
        public async Task<IActionResult> ThermalReceipt(int id, int? w, [FromServices] IReceiptPrintService receiptPrint)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
                return NotFound();

            var vm = await receiptPrint.CreateAsync("Bill Receipt", bill.HospitalId, w, User.Identity?.Name);
            vm.HighlightLabel = "Bill No.";
            vm.Highlight = string.IsNullOrWhiteSpace(bill.BillNumber) ? bill.Id.ToString(CultureInfo.InvariantCulture) : bill.BillNumber;
            vm.Lines.Add(new ReceiptLine("Date", bill.BillDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture)));
            vm.Lines.Add(new ReceiptLine("Patient", bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}".Trim() : "Unknown"));
            if (!string.IsNullOrWhiteSpace(bill.Patient?.PatientId)) vm.Lines.Add(new ReceiptLine("Patient ID", bill.Patient!.PatientId));
            if (!string.IsNullOrWhiteSpace(bill.BillType)) vm.Lines.Add(new ReceiptLine("Type", bill.BillType));
            vm.Lines.Add(new ReceiptLine("Status", string.IsNullOrWhiteSpace(bill.Status) ? "-" : bill.Status));

            vm.Items = (bill.BillItems ?? new List<BillItem>()).OrderBy(i => i.Id).Select(i => new ReceiptItem
            {
                Description = string.IsNullOrWhiteSpace(i.ItemName) ? (string.IsNullOrWhiteSpace(i.Description) ? i.ItemType : i.Description) : i.ItemName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Amount = i.TotalPrice
            }).ToList();

            var paid = bill.PaidAmount;
            vm.Totals.Add(new ReceiptTotal("Total", bill.TotalAmount, emphasis: true));
            vm.Totals.Add(new ReceiptTotal("Paid", paid));
            vm.Totals.Add(new ReceiptTotal("Balance due", Math.Max(0, bill.TotalAmount - paid), emphasis: true));

            foreach (var payment in (bill.Payments ?? new List<Payment>()).OrderBy(p => p.PaymentDate))
            {
                vm.FooterLines.Add(new ReceiptLine($"{payment.PaymentDate.ToString("dd-MMM", CultureInfo.InvariantCulture)} {payment.PaymentMethod}".Trim(),
                    vm.Settings.FormatMoney(payment.Amount)));
            }

            vm.BackUrl = Url.Action(nameof(Details), new { id });
            return View("ThermalReceipt", vm);
        }

        // GET: /Billing/ThermalPaymentReceipt/5 – receipt for one payment (thermal printer).
        [HttpGet]
        public async Task<IActionResult> ThermalPaymentReceipt(int id, int? w, [FromServices] IReceiptPrintService receiptPrint)
        {
            var payment = await _db.Payments
                .Include(p => p.Bill).ThenInclude(b => b.Patient)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (payment == null || payment.Bill == null)
                return NotFound();

            var bill = payment.Bill;
            var vm = await receiptPrint.CreateAsync("Payment Receipt", bill.HospitalId, w, User.Identity?.Name);
            vm.HighlightLabel = "Receipt No.";
            vm.Highlight = $"RCPT-{payment.Id:D6}";
            vm.Lines.Add(new ReceiptLine("Date", payment.PaymentDate.ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture)));
            vm.Lines.Add(new ReceiptLine("Bill No.", string.IsNullOrWhiteSpace(bill.BillNumber) ? bill.Id.ToString(CultureInfo.InvariantCulture) : bill.BillNumber));
            vm.Lines.Add(new ReceiptLine("Patient", bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}".Trim() : "Unknown"));
            if (!string.IsNullOrWhiteSpace(bill.Patient?.PatientId)) vm.Lines.Add(new ReceiptLine("Patient ID", bill.Patient!.PatientId));
            vm.Lines.Add(new ReceiptLine("Method", string.IsNullOrWhiteSpace(payment.PaymentMethod) ? "-" : payment.PaymentMethod));
            if (!string.IsNullOrWhiteSpace(payment.TransactionId)) vm.Lines.Add(new ReceiptLine("Txn ID", payment.TransactionId));
            vm.Lines.Add(new ReceiptLine("Status", string.IsNullOrWhiteSpace(payment.Status) ? "-" : payment.Status));

            vm.Totals.Add(new ReceiptTotal("Amount paid", payment.Amount, emphasis: true));
            vm.Totals.Add(new ReceiptTotal("Bill total", bill.TotalAmount));
            vm.Totals.Add(new ReceiptTotal("Balance due", Math.Max(0, bill.TotalAmount - bill.PaidAmount)));

            vm.BackUrl = Url.Action(nameof(Details), new { id = bill.Id });
            return View("ThermalReceipt", vm);
        }

        public async Task<IActionResult> Details(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
                return NotFound();

            var viewModel = new BillDetailsViewModel
            {
                Bill = new DTOs.BillDto
                {
                    Id = bill.Id.ToString(),
                    BillNumber = bill.BillNumber,
                    PatientId = bill.PatientId,
                    PatientName = bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}" : "Unknown",
                    AppointmentId = bill.AppointmentId,
                    BillDate = bill.BillDate,
                    DueDate = bill.DueDate,
                    TotalAmount = bill.TotalAmount,
                    PaidAmount = bill.PaidAmount,
                    Status = bill.Status,
                    Notes = bill.Notes,
                    CreatedDate = bill.CreatedDate,
                    UpdatedDate = bill.UpdatedDate,
                    Items = bill.BillItems?.Select(i => new DTOs.BillItemDto
                    {
                        Id = i.Id.ToString(),
                        BillId = i.BillId.ToString(),
                        Description = i.ItemName,
                        ItemType = i.ItemType,
                        Quantity = (int)i.Quantity,
                        UnitPrice = i.UnitPrice,
                        Amount = i.TotalPrice,
                        Category = i.ItemType,
                        CreatedDate = i.CreatedDate
                    }).ToList() ?? new List<DTOs.BillItemDto>(),
                    Payments = bill.Payments?.Select(p => new DTOs.PaymentDto
                    {
                        Id = p.Id.ToString(),
                        BillId = p.BillId.ToString(),
                        PatientId = bill.PatientId,
                        Amount = p.Amount,
                        PaymentDate = p.PaymentDate,
                        PaymentMethod = p.PaymentMethod,
                        TransactionId = p.TransactionId,
                        GatewayReference = p.PaymentGateway,
                        Status = p.Status,
                        Notes = p.Notes,
                        CreatedDate = p.PaymentDate
                    }).ToList() ?? new List<DTOs.PaymentDto>()
                },
                Patient = bill.Patient != null ? new DTOs.PatientPortalDto
                {
                    Id = bill.Patient.Id.ToString(),
                    PatientId = bill.Patient.PatientId,
                    FirstName = bill.Patient.FirstName,
                    LastName = bill.Patient.LastName,
                    Email = bill.Patient.Email,
                    Phone = bill.Patient.Phone
                } : null,
                PaymentHistory = bill.Payments?.Select(p => new DTOs.PaymentDto
                {
                    Id = p.Id.ToString(),
                    BillId = p.BillId.ToString(),
                    PatientId = bill.PatientId,
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate,
                    PaymentMethod = p.PaymentMethod,
                    TransactionId = p.TransactionId,
                    GatewayReference = p.PaymentGateway,
                    Status = p.Status,
                    Notes = p.Notes,
                    CreatedDate = p.PaymentDate
                }).ToList() ?? new List<DTOs.PaymentDto>()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Create()
        {
            var viewModel = new CreateBillViewModel();
            await LoadPatientsAsync();
            return View(viewModel);
        }

        private async Task LoadPatientsAsync()
        {
            ViewBag.Patients = await HttpContext.PatientChoicesAsync();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBillViewModel viewModel)
        {
            // The patient (and appointment) are typed in as numbers: unknown ids get a message instead of a database error.
            if (viewModel.Bill != null && ModelState.IsValid)
            {
                if (viewModel.Bill.PatientId <= 0)
                {
                    ModelState.AddModelError("Bill.PatientId", "Choose the patient.");
                }
                else if (!await _db.Patients.AnyAsync(p => p.Id == viewModel.Bill.PatientId))
                {
                    ModelState.AddModelError("Bill.PatientId", "No patient has this ID. Check the patient ID.");
                }
                else if (viewModel.Bill.AppointmentId.HasValue
                         && !await _db.Appointments.AnyAsync(a => a.Id == viewModel.Bill.AppointmentId.Value && a.PatientId == viewModel.Bill.PatientId))
                {
                    ModelState.AddModelError("Bill.AppointmentId", "This appointment does not exist or belongs to another patient.");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadPatientsAsync();
                return View(viewModel);
            }

            var bill = new Bill
            {
                PatientId = viewModel.Bill.PatientId,
                BillDate = viewModel.Bill.BillDate,
                DueDate = viewModel.Bill.DueDate ?? viewModel.Bill.BillDate.AddDays(30),
                AppointmentId = viewModel.Bill.AppointmentId,
                Notes = viewModel.Bill.Notes,
                TotalAmount = viewModel.LineItems.Sum(i => i.Amount),
                PaidAmount = 0,
                PendingAmount = viewModel.LineItems.Sum(i => i.Amount),
                Status = "Unpaid",
                CreatedDate = DateTime.Now,
                BillItems = viewModel.LineItems.Select(i => new BillItem
                {
                    ItemName = i.Description,
                    ItemType = i.ItemType,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.Amount,
                    Description = i.Description,
                    CreatedDate = DateTime.Now
                }).ToList()
            };

            var createdBill = await _billingService.CreateBillAsync(bill);
            if (createdBill == null)
            {
                ModelState.AddModelError(string.Empty, "Unable to create bill. Please try again.");
                await LoadPatientsAsync();
                return View(viewModel);
            }

            return RedirectToAction(nameof(Details), new { id = createdBill.Id });
        }

        public async Task<IActionResult> Pay(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null)
                return NotFound();

            var viewModel = new PaymentViewModel
            {
                BillId = bill.Id.ToString(),
                BillAmount = bill.TotalAmount,
                PendingAmount = bill.PendingAmount,
                Amount = bill.PendingAmount,
                BillNumber = bill.BillNumber,
                PatientName = bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}" : "Unknown"
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(PaymentViewModel viewModel)
        {
            // Only a bill of the own hospital, and never more than is owed.
            var bill = int.TryParse(viewModel.BillId, out var billId) ? await _db.Bills.AsNoTracking().Include(b => b.Patient).FirstOrDefaultAsync(b => b.Id == billId) : null;
            if (bill == null) return NotFound();
            var owed = bill.TotalAmount - bill.PaidAmount;
            (viewModel.BillNumber, viewModel.BillAmount, viewModel.PendingAmount, viewModel.PatientName) = (bill.BillNumber, bill.TotalAmount, owed, $"{bill.Patient?.FirstName} {bill.Patient?.LastName}".Trim());
            if (owed <= 0) ModelState.AddModelError(nameof(viewModel.Amount), "This bill is already paid.");
            else if (viewModel.Amount > owed) ModelState.AddModelError(nameof(viewModel.Amount), $"Only {owed:N2} is owed on this bill.");
            if (!ModelState.IsValid) return View(viewModel);

            var payment = new Payment
            {
                BillId = billId,
                Amount = viewModel.Amount,
                PaymentMethod = viewModel.PaymentMethod,
                TransactionId = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                PaymentGateway = "Internal",
                Status = "Completed",
                Notes = viewModel.Notes,
                PaymentDate = DateTime.Now,
                ProcessedBy = User.Identity?.Name ?? "System"
            };

            var success = await _billingService.ProcessPaymentAsync(payment, notMoreThanOwed: true);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Payment processing failed. Please try again.");
                return View(viewModel);
            }

            await HttpContext.RequestServices.GetRequiredService<IAuditService>().LogActivityAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, "PAYMENT", "Bill", billId.ToString(), $"Paid before: {bill.PaidAmount:N2} of {bill.TotalAmount:N2}", $"{payment.Amount:N2} {payment.PaymentMethod}, payment {payment.Id}");
            return RedirectToAction(nameof(Details), new { id = billId });
        }

        // â”€â”€ Payment Gateway Settings â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet]
        public async Task<IActionResult> GatewaySettings()
        {
            var vm = new PaymentGatewaySettingsViewModel
            {
                ActiveGateway             = await GetGwSetting("Payment:ActiveGateway") ?? "none",
                Currency                  = await _payments.CurrencyAsync(),
                HasWebhookSecret          = (await _db.Settings.AsNoTracking().Where(x => x.Key.EndsWith(":WebhookSecret")).ToListAsync()).Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => x.Key.Split(':')[1].ToLowerInvariant()).ToList(),
                PayPalClientId            = await GetGwSetting("Payment:PayPal:ClientId") ?? string.Empty,
                PayPalTestMode            = (await GetGwSetting("Payment:PayPal:TestMode")) != "false",
                HasSavedPayPalClientSecret = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:PayPal:ClientSecret")),
                StripePublishableKey      = await GetGwSetting("Payment:Stripe:PublishableKey") ?? string.Empty,
                StripeTestMode            = (await GetGwSetting("Payment:Stripe:TestMode")) != "false",
                HasSavedStripeSecretKey   = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Stripe:SecretKey")),
                PayUMerchantKey           = await GetGwSetting("Payment:PayU:MerchantKey") ?? string.Empty,
                HasSavedPayUSalt          = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:PayU:Salt")),
                CCAvenueMerchantId        = await GetGwSetting("Payment:CCAvenue:MerchantId") ?? string.Empty,
                CCAvenueAccessCode        = await GetGwSetting("Payment:CCAvenue:AccessCode") ?? string.Empty,
                HasSavedCCAvenueWorkingKey = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:CCAvenue:WorkingKey")),
                InstamojoApiKey           = await GetGwSetting("Payment:Instamojo:ApiKey") ?? string.Empty,
                InstamojoTestMode         = (await GetGwSetting("Payment:Instamojo:TestMode")) != "false",
                HasSavedInstamojoAuthToken = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Instamojo:AuthToken")),
                PaystackPublicKey         = await GetGwSetting("Payment:Paystack:PublicKey") ?? string.Empty,
                HasSavedPaystackSecretKey = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Paystack:SecretKey")),
                RazorpayKeyId             = await GetGwSetting("Payment:Razorpay:KeyId") ?? string.Empty,
                RazorpayTestMode          = (await GetGwSetting("Payment:Razorpay:TestMode")) != "false",
                HasSavedRazorpayKeySecret = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Razorpay:KeySecret")),
                PaytmMerchantId           = await GetGwSetting("Payment:Paytm:MerchantId") ?? string.Empty,
                PaytmTestMode             = (await GetGwSetting("Payment:Paytm:TestMode")) != "false",
                HasSavedPaytmMerchantKey  = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Paytm:MerchantKey")),
                MidtransClientKey         = await GetGwSetting("Payment:Midtrans:ClientKey") ?? string.Empty,
                MidtransTestMode          = (await GetGwSetting("Payment:Midtrans:TestMode")) != "false",
                HasSavedMidtransServerKey = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Midtrans:ServerKey")),
                PesapalConsumerKey        = await GetGwSetting("Payment:Pesapal:ConsumerKey") ?? string.Empty,
                PesapalTestMode           = (await GetGwSetting("Payment:Pesapal:TestMode")) != "false",
                HasSavedPesapalConsumerSecret = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Pesapal:ConsumerSecret")),
                FlutterwavePublicKey      = await GetGwSetting("Payment:Flutterwave:PublicKey") ?? string.Empty,
                FlutterwaveTestMode       = (await GetGwSetting("Payment:Flutterwave:TestMode")) != "false",
                HasSavedFlutterwaveSecretKey = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Flutterwave:SecretKey")),
                IPayAfricaMerchantId      = await GetGwSetting("Payment:IPayAfrica:MerchantId") ?? string.Empty,
                HasSavedIPayAfricaHashKey = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:IPayAfrica:HashKey")),
                JazzCashMerchantId        = await GetGwSetting("Payment:JazzCash:MerchantId") ?? string.Empty,
                JazzCashTestMode          = (await GetGwSetting("Payment:JazzCash:TestMode")) != "false",
                HasSavedJazzCashPassword  = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:JazzCash:Password")),
                BillplzCollectionId       = await GetGwSetting("Payment:Billplz:CollectionId") ?? string.Empty,
                HasSavedBillplzApiKey     = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Billplz:ApiKey")),
                SSLCommerzStoreId         = await GetGwSetting("Payment:SSLCommerz:StoreId") ?? string.Empty,
                SSLCommerzTestMode        = (await GetGwSetting("Payment:SSLCommerz:TestMode")) != "false",
                HasSavedSSLCommerzStorePassword = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:SSLCommerz:StorePassword")),
                WalkingmClientId          = await GetGwSetting("Payment:Walkingm:ClientId") ?? string.Empty,
                HasSavedWalkingmClientSecret = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:Walkingm:ClientSecret")),
                EasyPaisaMerchantId       = await GetGwSetting("Payment:EasyPaisa:MerchantId") ?? string.Empty,
                EasyPaisaTestMode         = (await GetGwSetting("Payment:EasyPaisa:TestMode")) != "false",
                HasSavedEasyPaisaHashKey  = !string.IsNullOrWhiteSpace(await GetGwSetting("Payment:EasyPaisa:HashKey")),
            };
            return View(vm);
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GatewaySettings(PaymentGatewaySettingsViewModel vm)
        {
            await UpsertGwSetting("Payment:ActiveGateway", vm.ActiveGateway ?? "none");

            // PayPal
            await UpsertGwSetting("Payment:PayPal:ClientId", vm.PayPalClientId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.PayPalClientSecret))
                await UpsertGwSetting("Payment:PayPal:ClientSecret", vm.PayPalClientSecret);
            await UpsertGwSetting("Payment:PayPal:TestMode", vm.PayPalTestMode ? "true" : "false");

            // Stripe
            await UpsertGwSetting("Payment:Stripe:PublishableKey", vm.StripePublishableKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.StripeSecretKey))
                await UpsertGwSetting("Payment:Stripe:SecretKey", vm.StripeSecretKey);
            await UpsertGwSetting("Payment:Stripe:TestMode", vm.StripeTestMode ? "true" : "false");

            // Secrets with which the messages of the provider's server are checked, and the currency
            foreach (var (key, value) in new[] { ("Stripe", vm.StripeWebhookSecret), ("Razorpay", vm.RazorpayWebhookSecret), ("Flutterwave", vm.FlutterwaveWebhookSecret) })
                if (!string.IsNullOrWhiteSpace(value)) await UpsertGwSetting($"Payment:{key}:WebhookSecret", value.Trim());
            if (System.Text.RegularExpressions.Regex.IsMatch(vm.Currency ?? "", "^[A-Za-z]{3}$")) await UpsertGwSetting("Payment:Currency", vm.Currency!.ToUpperInvariant());

            // PayU
            await UpsertGwSetting("Payment:PayU:MerchantKey", vm.PayUMerchantKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.PayUSalt))
                await UpsertGwSetting("Payment:PayU:Salt", vm.PayUSalt);

            // CCAvenue
            await UpsertGwSetting("Payment:CCAvenue:MerchantId", vm.CCAvenueMerchantId ?? string.Empty);
            await UpsertGwSetting("Payment:CCAvenue:AccessCode", vm.CCAvenueAccessCode ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.CCAvenueWorkingKey))
                await UpsertGwSetting("Payment:CCAvenue:WorkingKey", vm.CCAvenueWorkingKey);

            // Instamojo
            await UpsertGwSetting("Payment:Instamojo:ApiKey", vm.InstamojoApiKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.InstamojoAuthToken))
                await UpsertGwSetting("Payment:Instamojo:AuthToken", vm.InstamojoAuthToken);
            await UpsertGwSetting("Payment:Instamojo:TestMode", vm.InstamojoTestMode ? "true" : "false");

            // Paystack
            await UpsertGwSetting("Payment:Paystack:PublicKey", vm.PaystackPublicKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.PaystackSecretKey))
                await UpsertGwSetting("Payment:Paystack:SecretKey", vm.PaystackSecretKey);

            // Razorpay
            await UpsertGwSetting("Payment:Razorpay:KeyId", vm.RazorpayKeyId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.RazorpayKeySecret))
                await UpsertGwSetting("Payment:Razorpay:KeySecret", vm.RazorpayKeySecret);
            await UpsertGwSetting("Payment:Razorpay:TestMode", vm.RazorpayTestMode ? "true" : "false");

            // Paytm
            await UpsertGwSetting("Payment:Paytm:MerchantId", vm.PaytmMerchantId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.PaytmMerchantKey))
                await UpsertGwSetting("Payment:Paytm:MerchantKey", vm.PaytmMerchantKey);
            await UpsertGwSetting("Payment:Paytm:TestMode", vm.PaytmTestMode ? "true" : "false");

            // Midtrans
            await UpsertGwSetting("Payment:Midtrans:ClientKey", vm.MidtransClientKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.MidtransServerKey))
                await UpsertGwSetting("Payment:Midtrans:ServerKey", vm.MidtransServerKey);
            await UpsertGwSetting("Payment:Midtrans:TestMode", vm.MidtransTestMode ? "true" : "false");

            // Pesapal
            await UpsertGwSetting("Payment:Pesapal:ConsumerKey", vm.PesapalConsumerKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.PesapalConsumerSecret))
                await UpsertGwSetting("Payment:Pesapal:ConsumerSecret", vm.PesapalConsumerSecret);
            await UpsertGwSetting("Payment:Pesapal:TestMode", vm.PesapalTestMode ? "true" : "false");

            // Flutterwave
            await UpsertGwSetting("Payment:Flutterwave:PublicKey", vm.FlutterwavePublicKey ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.FlutterwaveSecretKey))
                await UpsertGwSetting("Payment:Flutterwave:SecretKey", vm.FlutterwaveSecretKey);
            await UpsertGwSetting("Payment:Flutterwave:TestMode", vm.FlutterwaveTestMode ? "true" : "false");

            // iPay Africa
            await UpsertGwSetting("Payment:IPayAfrica:MerchantId", vm.IPayAfricaMerchantId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.IPayAfricaHashKey))
                await UpsertGwSetting("Payment:IPayAfrica:HashKey", vm.IPayAfricaHashKey);

            // JazzCash
            await UpsertGwSetting("Payment:JazzCash:MerchantId", vm.JazzCashMerchantId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.JazzCashPassword))
                await UpsertGwSetting("Payment:JazzCash:Password", vm.JazzCashPassword);
            await UpsertGwSetting("Payment:JazzCash:TestMode", vm.JazzCashTestMode ? "true" : "false");

            // Billplz
            await UpsertGwSetting("Payment:Billplz:CollectionId", vm.BillplzCollectionId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.BillplzApiKey))
                await UpsertGwSetting("Payment:Billplz:ApiKey", vm.BillplzApiKey);

            // SSLCommerz
            await UpsertGwSetting("Payment:SSLCommerz:StoreId", vm.SSLCommerzStoreId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.SSLCommerzStorePassword))
                await UpsertGwSetting("Payment:SSLCommerz:StorePassword", vm.SSLCommerzStorePassword);
            await UpsertGwSetting("Payment:SSLCommerz:TestMode", vm.SSLCommerzTestMode ? "true" : "false");

            // Walkingm
            await UpsertGwSetting("Payment:Walkingm:ClientId", vm.WalkingmClientId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.WalkingmClientSecret))
                await UpsertGwSetting("Payment:Walkingm:ClientSecret", vm.WalkingmClientSecret);

            // EasyPaisa
            await UpsertGwSetting("Payment:EasyPaisa:MerchantId", vm.EasyPaisaMerchantId ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(vm.EasyPaisaHashKey))
                await UpsertGwSetting("Payment:EasyPaisa:HashKey", vm.EasyPaisaHashKey);
            await UpsertGwSetting("Payment:EasyPaisa:TestMode", vm.EasyPaisaTestMode ? "true" : "false");

            TempData["SuccessMessage"] = "Payment gateway settings saved successfully.";
            return RedirectToAction(nameof(GatewaySettings));
        }

        // ── Online payment ───────────────────────────────────────────────────────

        /// <summary>Shows what will be paid and with which provider. Nothing starts before the button is pressed.</summary>
        [HttpGet]
        public async Task<IActionResult> Checkout(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null) return NotFound();
            var gateway = (await GetGwSetting("Payment:ActiveGateway") ?? "none").ToLowerInvariant();
            if (gateway == "none" || !await _gatewayService.IsSetUpAsync(gateway))
            {
                TempData["ErrorMessage"] = "Online payment is not set up. An administrator can do this under Billing > Payment gateway settings.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ViewBag.Gateway = gateway;
            ViewBag.Currency = await _payments.CurrencyAsync();
            return View(bill);
        }

        [HttpPost, ValidateAntiForgeryToken, ActionName("Checkout")]
        public async Task<IActionResult> StartCheckout(int id)
        {
            var bill = await _billingService.GetBillByIdAsync(id);
            if (bill == null) return NotFound();
            try
            {
                var (_, next) = await _payments.StartAsync(bill, await GetGwSetting("Payment:ActiveGateway") ?? "none", "Counter", $"{Request.Scheme}://{Request.Host}");
                return ToProvider(this, next);
            }
            catch (ClinicalException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        /// <summary>The page that hands over to the provider. A redirect would be stopped by our own rule that forms go to this site only.</summary>
        public static IActionResult ToProvider(Controller controller, PaymentGatewayResult next)
        {
            var target = new Uri(next.PostUrl ?? next.RedirectUrl!);
            if (next.PostUrl != null)
            {
                var policy = controller.Response.Headers.ContentSecurityPolicy.ToString();
                controller.Response.Headers.ContentSecurityPolicy = policy.Replace("form-action 'self'", $"form-action 'self' {target.GetLeftPart(UriPartial.Authority)}");
            }
            return controller.View("~/Views/Billing/ToProvider.cshtml", next);
        }

        /// <summary>The browser comes back from the provider. Its word alone books nothing.</summary>
        [AcceptVerbs("GET", "POST")]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken] // some providers post back; the service checks the proof of the provider
        public async Task<IActionResult> GatewayReturn(int id, string? gateway, string? order)
        {
            var form = Request.HasFormContentType ? Request.Form : FormCollection.Empty;
            var payment = await _payments.ReturnAsync(order, (gateway ?? "").ToLowerInvariant(), Request.Query, form);
            if (payment == null) return RedirectToAction("Index", "Home");
            if (payment.Channel == "Portal") return LocalRedirect($"/PatientPortal/Bills/Payment/{payment.Reference}");
            TempData[payment.Status switch { PaymentOrder.Paid => "SuccessMessage", PaymentOrder.Started => "WarningMessage", _ => "ErrorMessage" }] =
                payment.Status switch { PaymentOrder.Paid => "Payment received.", PaymentOrder.Started => "The payment is not confirmed yet. It is checked again automatically.", _ => payment.Message };
            return RedirectToAction(nameof(Details), new { id = payment.BillId });
        }

        /// <summary>The provider's server reports a payment.</summary>
        [AcceptVerbs("GET", "POST")]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [RequestSizeLimit(262_144)]
        public async Task<IActionResult> GatewayCallback(string? gateway)
        {
            Request.EnableBuffering();
            string body;
            using (var reader = new StreamReader(Request.Body, leaveOpen: true)) body = await reader.ReadToEndAsync();
            Request.Body.Position = 0;
            var form = Request.HasFormContentType ? await Request.ReadFormAsync() : FormCollection.Empty;
            return await _payments.NotifiedAsync((gateway ?? "").ToLowerInvariant(), Request.Headers, Request.Query, form, body) ? Ok() : BadRequest();
        }

        // ── Reconciliation of online payments ────────────────────────────────────
        private const string Office = "Admin,SuperAdmin,Accountant";

        [HttpGet, Authorize(Roles = Office)]
        public async Task<IActionResult> OnlinePayments(string? status, DateTime? from, DateTime? to)
        {
            await FillOnlineAsync(status, from, to);
            return View(new List<StatementLine>());
        }

        private async Task FillOnlineAsync(string? status, DateTime? from, DateTime? to)
        {
            var (start, end) = ((from ?? DateTime.Today.AddDays(-30)).Date, (to ?? DateTime.Today).Date);
            var orders = await _db.PaymentOrders.AsNoTracking().Include(o => o.Bill).ThenInclude(b => b.Patient).Where(o => o.StartedAt >= start && o.StartedAt < end.AddDays(1)).OrderByDescending(o => o.Id).Take(1000).ToListAsync();
            // What needs a person is shown whatever the dates say.
            ViewBag.Review = await _db.PaymentOrders.AsNoTracking().Include(o => o.Bill).ThenInclude(b => b.Patient).Where(o => o.Status == PaymentOrder.Review).OrderBy(o => o.Id).ToListAsync();
            (ViewBag.All, ViewBag.Status, ViewBag.From, ViewBag.To) = (orders, status, start, end);
            ViewBag.Orders = string.IsNullOrEmpty(status) ? orders : orders.Where(o => o.Status == status).ToList();
        }

        private async Task<IActionResult> OfficeAsync(Func<Task> work, string done)
        {
            try { await work(); TempData["SuccessMessage"] = done; }
            catch (ClinicalException ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction(nameof(OnlinePayments));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Office)]
        public Task<IActionResult> CheckPayment(int id) => OfficeAsync(async () => await _payments.CheckAsync(await _db.PaymentOrders.FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The payment was not found.")), "The provider was asked. The list shows the result.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Office)]
        public Task<IActionResult> DecidePayment(int id, bool book, string? reason) => OfficeAsync(() => _payments.DecideAsync(id, book, reason), book ? "The payment is on the bill." : "The refund was noted.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Office)]
        public Task<IActionResult> RefundPayment(int id, decimal amount, string? providerReference, string? reason) => OfficeAsync(() => _payments.RecordRefundAsync(id, amount, providerReference, reason), "The refund was recorded on the bill.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Office), RequestSizeLimit(3_000_000)]
        public async Task<IActionResult> ComparePayments(string? gateway, DateTime from, DateTime to, IFormFile? file)
        {
            var lines = new List<StatementLine>();
            try
            {
                if (file == null || file.Length == 0) throw new ClinicalException("Choose the file of the provider.");
                using var reader = new StreamReader(file.OpenReadStream());
                lines = await _payments.CompareAsync((gateway ?? "").ToLowerInvariant(), from, to, await reader.ReadToEndAsync());
            }
            catch (ClinicalException ex) { ModelState.AddModelError("", ex.Message); }
            await FillOnlineAsync(null, from, to);
            return View(nameof(OnlinePayments), lines);
        }

        // ── Charges for laboratory tests and imaging ─────────────────────────────
        [HttpGet, Authorize(Roles = TestChargeService.Office)]
        public async Task<IActionResult> TestCharges(DateTime? from, DateTime? to, [FromServices] TestChargeService charges)
        {
            var (start, end) = ((from ?? DateTime.Today.AddDays(-7)).Date, (to ?? DateTime.Today).Date);
            var list = await charges.ListAsync(start, end);
            (ViewBag.From, ViewBag.To, ViewBag.On, ViewBag.Prices) = (start, end, await charges.IsOnAsync(), await charges.PricesTodayAsync(list));
            return View(list);
        }

        private async Task<IActionResult> ChargeAsync(Func<Task> work, string done)
        {
            try { await work(); TempData["SuccessMessage"] = done; }
            catch (ClinicalException ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction(nameof(TestCharges));
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = TestChargeService.Office)]
        public Task<IActionResult> PriceTest(int id, decimal amount, [FromServices] TestChargeService charges) => ChargeAsync(() => charges.PriceAsync(id, amount), "The test is on the bill.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = TestChargeService.Office)]
        public Task<IActionResult> WaiveTest(int id, string? reason, [FromServices] TestChargeService charges) => ChargeAsync(() => charges.WaiveAsync(id, reason), "The test is not charged.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = TestChargeService.Office)]
        public Task<IActionResult> SettleTest(int id, string? method, string? reason, [FromServices] TestChargeService charges) => ChargeAsync(() => charges.SettleAsync(id, method, reason), "The test is off the bill and the money given back is recorded.");

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        public Task<IActionResult> SwitchTestCharges(bool on, [FromServices] TestChargeService charges) => ChargeAsync(() => charges.SwitchAsync(on), on ? "Ordered tests go on the bill by themselves." : "Ordered tests are no longer put on a bill by themselves.");

        private async Task<string?> GetGwSetting(string key)
        {
            var s = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key);
            return s?.Value;
        }

        private async Task UpsertGwSetting(string key, string value)
        {
            var s = await _db.Settings.FirstOrDefaultAsync(x => x.Key == key);
            if (s == null)
            {
                _db.Settings.Add(new Setting
                {
                    Key = key, Value = value, Type = "string",
                    Category = "Payment", Description = $"Payment gateway setting: {key}",
                    CreatedDate = DateTime.Now,
                    ModifiedBy = User?.Identity?.Name ?? string.Empty
                });
            }
            else
            {
                s.Value = value;
                s.ModifiedDate = DateTime.Now;
                s.ModifiedBy = User?.Identity?.Name ?? string.Empty;
            }
            await _db.SaveChangesAsync();
        }
    }
}
