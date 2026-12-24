using MedyxHMS.Extensions;
using MedyxHMS.DTOs;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

// Purpose: Contains application code for BillsController and its related runtime behavior.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal")]
    [Authorize(Roles = "Patient")]
    [Route("PatientPortal/[controller]/[action]")]
    public class BillsController : Controller
    {
        private readonly IPatientPortalService _patientPortalService;
        private readonly IExportService _exportService;
        private readonly OnlinePaymentService _payments;

        public BillsController(IPatientPortalService patientPortalService, IExportService exportService, OnlinePaymentService payments)
        {
            _patientPortalService = patientPortalService;
            _exportService = exportService;
            _payments = payments;
        }

        // GET: /PatientPortal/Bills/Index
        [HttpGet, HttpGet("/PatientPortal/Bills")]
        public async Task<IActionResult> Index(string filter = "all", int page = 1, int pageSize = 10)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var bills = await _patientPortalService.GetPatientBillsAsync(patientId.Value.ToString(), filter);

                var viewModel = new PatientPortalBillsViewModel
                {
                    Filter = filter,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = bills.Count(),
                    Bills = bills
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(b => new PatientPortalBillDto
                        {
                            Id = b.Id.ToString(),
                            BillNumber = b.BillNumber,
                            BillDate = b.BillDate,
                            TotalAmount = b.TotalAmount,
                            PaidAmount = b.PaidAmount,
                            Status = b.Status,
                            DueDate = b.DueDate
                        })
                        .ToList()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error loading bills: {ex.ForUser()}";
                return View(new PatientPortalBillsViewModel());
            }
        }

        // GET: /PatientPortal/Bills/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            var bill = await _patientPortalService.GetBillDetailsAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            // Verify patient owns this bill
            if (bill.PatientId != patientId.Value)
            {
                return Forbid();
            }

            var viewModel = new PatientPortalBillDetailsViewModel
            {
                Bill = new PatientPortalBillDto
                {
                    Id = bill.Id.ToString(),
                    BillNumber = bill.BillNumber,
                    BillDate = bill.BillDate,
                    TotalAmount = bill.TotalAmount,
                    PaidAmount = bill.PaidAmount,
                    Status = bill.Status,
                    DueDate = bill.DueDate,
                    Items = bill.BillItems?.Select(bi => new PatientPortalBillItemDto
                    {
                        Description = bi.Description,
                        Amount = bi.Amount,
                        Category = bi.ItemType
                    }).ToList() ?? new(),
                    Payments = bill.Payments?.Select(p => new PatientPortalPaymentDto
                    {
                        Id = p.Id.ToString(),
                        PaymentDate = p.PaymentDate,
                        Amount = p.Amount,
                        PaymentMethod = p.PaymentMethod,
                        TransactionId = p.TransactionId,
                        Status = p.Status
                    }).ToList() ?? new()
                }
            };

            return View(viewModel);
        }

        private async Task<MedyxHMS.Models.Bill?> OwnBillAsync(string? id)
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            var bill = patientId.HasValue && !string.IsNullOrEmpty(id) ? await _patientPortalService.GetBillDetailsAsync(id) : null;
            return bill?.PatientId == patientId ? bill : null;
        }

        // GET: /PatientPortal/Bills/Pay/5
        public async Task<IActionResult> Pay(string id)
        {
            var bill = await OwnBillAsync(id);
            if (bill == null || !bill.CanPay) return NotFound();
            ViewBag.Gateway = await _payments.PortalGatewayAsync();
            ViewBag.Currency = await _payments.CurrencyAsync();
            return View(new PatientPortalPaymentViewModel { BillId = id, BillAmount = bill.TotalAmount, PendingAmount = bill.PendingAmount, PaymentAmount = bill.PendingAmount });
        }

        /// <summary>Hands over to the page of the payment provider. Card details are entered there and never here.</summary>
        [HttpPost, ActionName("Pay"), ValidateAntiForgeryToken]
        public async Task<IActionResult> StartPayment(string id)
        {
            var bill = await OwnBillAsync(id);
            if (bill == null) return NotFound();
            try
            {
                var (_, next) = await _payments.StartAsync(bill, await _payments.PortalGatewayAsync() ?? "", "Portal", $"{Request.Scheme}://{Request.Host}");
                return BillingController.ToProvider(this, next);
            }
            catch (ClinicalException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        /// <summary>What became of a payment. An open one is asked about again.</summary>
        [HttpGet("{reference}")]
        public async Task<IActionResult> Payment(string reference)
        {
            var order = await _payments.FindAsync(reference);
            if (order == null || await OwnBillAsync(order.BillId.ToString()) == null) return NotFound();
            if (order.Status == MedyxHMS.Models.PaymentOrder.Started) await _payments.CheckAsync(order);
            return View(order);
        }

        /// <summary>All online payments of the patient.</summary>
        [HttpGet]
        public async Task<IActionResult> Payments()
        {
            var patientId = await ResolveCurrentPatientIdAsync();
            return patientId.HasValue ? View(await _payments.ForPatientAsync(patientId.Value)) : LocalRedirect("/PatientPortal/Account/Login");
        }

        // GET: /PatientPortal/Bills/Download/5
        [HttpGet]
        public async Task<IActionResult> Download(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
            {
                return LocalRedirect("/PatientPortal/Account/Login");
            }

            try
            {
                var bill = await _patientPortalService.GetBillDetailsAsync(id);
                if (bill == null || bill.PatientId != patientId.Value)
                {
                    return Forbid();
                }

                // Same invoice as at the billing counter (letterhead and logo, items, payments, balance).
                var bytes = _exportService.BuildReportPdf(_exportService.InvoiceDocument(bill));
                var safeBillNumber = string.IsNullOrWhiteSpace(bill.BillNumber) ? id : bill.BillNumber;
                return File(bytes, "application/pdf", $"invoice_{safeBillNumber}.pdf");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error downloading bill: {ex.ForUser()}";
                return RedirectToAction("Details", new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Export(string format = "csv", string filter = "all")
        {
            format = (format ?? "csv").Trim().ToLowerInvariant();
            if (format != "csv" && format != "pdf" && format != "excel")
                return BadRequest("Only CSV, Excel, and PDF exports are supported.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return LocalRedirect("/PatientPortal/Account/Login");

            var patientId = await ResolveCurrentPatientIdAsync();
            if (!patientId.HasValue)
                return LocalRedirect("/PatientPortal/Account/Login");

            var bills = await _patientPortalService.GetPatientBillsAsync(patientId.Value.ToString(), filter);
            var headers = new[] { "Bill #", "Bill Date", "Due Date", "Total", "Paid", "Status" };
            var rows = bills.Select(b => (IReadOnlyList<string>)new[]
            {
                b.BillNumber ?? string.Empty,
                b.BillDate.ToString("yyyy-MM-dd"),
                b.DueDate.ToString("yyyy-MM-dd"),
                b.TotalAmount.ToString("0.00"),
                b.PaidAmount.ToString("0.00"),
                b.Status ?? string.Empty
            }).ToList();

            var title = "Patient Bills Export";
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if (format == "excel")
            {
                var bytes = _exportService.BuildExcel(title, headers, rows);
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"patient_bills_{stamp}.xlsx");
            }

            if (format == "csv")
            {
                var bytes = _exportService.BuildCsv(title, headers, rows);
                return File(bytes, "text/csv", $"patient_bills_{stamp}.csv");
            }

            var pdfBytes = _exportService.BuildPdfTable(title, headers, rows);
            return File(pdfBytes, "application/pdf", $"patient_bills_{stamp}.pdf");
        }

        private async Task<int?> ResolveCurrentPatientIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var patient = await _patientPortalService.GetPatientByUserIdAsync(userId);
            return patient?.Id;
        }
    }
}
