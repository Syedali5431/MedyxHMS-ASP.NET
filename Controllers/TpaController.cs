using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin,Staff,Doctor,Receptionist")]
    public class TpaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _audit;
        private readonly MedyxHMS.Services.Clinical.OperationsService _operations;

        public TpaController(ApplicationDbContext context, IAuditService audit, MedyxHMS.Services.Clinical.OperationsService operations)
        {
            _context = context;
            _audit = audit;
            _operations = operations;
        }

        // ── TPA Providers ─────────────────────────────────────────

        public async Task<IActionResult> Index()
        {
            var providers = await _context.TpaProviders
                .OrderBy(p => p.Name)
                .ToListAsync();
            return View(providers);
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Create()
        {
            return View(new TpaProvider());
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Create(TpaProvider model)
        {
            if (!ModelState.IsValid) return View(model);

            _context.TpaProviders.Add(model);
            await _context.SaveChangesAsync();
            await _audit.LogActivityAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
                "CREATE", "TpaProvider", model.Id.ToString(), null, model.Name);
            TempData["SuccessMessage"] = "TPA provider added.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.TpaProvider))]
        public async Task<IActionResult> Edit(int id)
        {
            var provider = await _context.TpaProviders.FindAsync(id);
            if (provider == null) return NotFound();
            return View(provider);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.TpaProvider))]
        public async Task<IActionResult> Edit(int id, TpaProvider model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);

            if (!await _context.TpaProviders.AnyAsync(p => p.Id == model.Id)) return NotFound();
            _context.TpaProviders.Update(model);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "TPA provider updated.";
            return RedirectToAction(nameof(Index));
        }

        // ── TPA Claims ────────────────────────────────────────────

        public async Task<IActionResult> Claims()
        {
            var claims = await _context.TpaClaims
                .Include(c => c.TpaProvider)
                .Include(c => c.Patient)
                .OrderByDescending(c => c.ClaimDate)
                .ToListAsync();
            return View(claims);
        }

        public async Task<IActionResult> CreateClaim()
        {
            ViewBag.Providers = await _context.TpaProviders.Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
            ViewBag.Patients = await HttpContext.PatientChoicesAsync();
            ViewBag.Bills = await _context.Bills.OrderByDescending(b => b.CreatedDate).Take(200).ToListAsync();
            return View(new TpaClaim { ClaimDate = DateTime.Today });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateClaim(TpaClaim model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Providers = await _context.TpaProviders.Where(p => p.IsActive).ToListAsync();
                ViewBag.Patients = await HttpContext.PatientChoicesAsync();
                ViewBag.Bills = await _context.Bills.OrderByDescending(b => b.CreatedDate).Take(200).ToListAsync();
                return View(model);
            }

            var bill = model.BillId == null ? null : await _context.Bills.AsNoTracking().FirstOrDefaultAsync(b => b.Id == model.BillId);
            var refusal = !await _context.TpaProviders.AnyAsync(p => p.Id == model.TpaProviderId && p.IsActive) ? "Choose the insurer."
                : model.ClaimedAmount <= 0 ? "Enter the claimed amount."
                : model.BillId != null && bill?.PatientId != model.PatientId ? "The bill belongs to another patient."
                : bill != null && model.ClaimedAmount > bill.TotalAmount ? "The claim is higher than the bill."
                : !string.IsNullOrWhiteSpace(model.ClaimNumber) && await _context.TpaClaims.IgnoreQueryFilters().AnyAsync(c => c.ClaimNumber == model.ClaimNumber) ? "This claim number exists already." : null;
            if (refusal != null)
            {
                TempData["ErrorMessage"] = refusal;
                return RedirectToAction(nameof(CreateClaim));
            }
            // A new claim starts at the beginning. Approval and payment have their own steps with their own checks.
            model = new TpaClaim { TpaProviderId = model.TpaProviderId, PatientId = model.PatientId, BillId = model.BillId, ClaimNumber = model.ClaimNumber, ClaimedAmount = model.ClaimedAmount, ClaimDate = model.ClaimDate, Remarks = model.Remarks };

            if (string.IsNullOrWhiteSpace(model.ClaimNumber))
                model.ClaimNumber = $"TPA-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

            _context.TpaClaims.Add(model);
            await _context.SaveChangesAsync();
            await _audit.LogActivityAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
                "CREATE", "TpaClaim", model.Id.ToString(), null,
                $"Claim {model.ClaimNumber}, Patient {model.PatientId}");
            TempData["SuccessMessage"] = "TPA claim created.";
            return RedirectToAction(nameof(Claims));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateClaimStatus(int id, string status, decimal? approvedAmount, decimal? settledAmount)
        {
            // The same steps and amount limits as on the claim page: Pending, Submitted, Approved, Settled.
            try
            {
                await _operations.MoveClaimAsync(id, status, status == "Settled" ? settledAmount : approvedAmount, "Changed on the claims list");
                TempData["SuccessMessage"] = "Claim status updated.";
            }
            catch (MedyxHMS.Services.Clinical.ClinicalException ex)
            {
                TempData["ErrorMessage"] = ex.ForUser();
            }
            return RedirectToAction(nameof(Claims));
        }
    }
}
