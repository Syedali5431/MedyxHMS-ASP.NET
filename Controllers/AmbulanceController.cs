using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MedyxHMS.Controllers
{
    // Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).
    [Authorize(Roles = AppRoles.Staff)]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Ambulances)]
    public class AmbulanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _audit;

        public AmbulanceController(ApplicationDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        // ── Vehicles ──────────────────────────────────────────────

        public async Task<IActionResult> Index()
        {
            var vehicles = await _context.AmbulanceVehicles
                .OrderBy(v => v.VehicleNumber)
                .ToListAsync();
            return View(vehicles);
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Create()
        {
            return View(new AmbulanceVehicle());
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Create(AmbulanceVehicle vehicle)
        {
            await CheckNumberAsync(vehicle);
            if (!ModelState.IsValid) return View(vehicle);

            vehicle.Id = 0; // the database gives the number, whatever the form says
            _context.AmbulanceVehicles.Add(vehicle);
            await _context.SaveChangesAsync();
            await _audit.LogActivityAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
                "CREATE", "AmbulanceVehicle", vehicle.Id.ToString(), null, vehicle.VehicleNumber);
            TempData["SuccessMessage"] = "Vehicle added.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Registration numbers are unique across all hospitals of the group.</summary>
        private async Task CheckNumberAsync(AmbulanceVehicle vehicle)
        {
            var number = vehicle.VehicleNumber = vehicle.VehicleNumber?.Trim() ?? string.Empty;
            if (number.Length is 0 or > 50) ModelState.AddModelError(nameof(AmbulanceVehicle.VehicleNumber), "Enter the vehicle number (up to 50 characters).");
            else if (await _context.AmbulanceVehicles.IgnoreQueryFilters().AnyAsync(v => v.VehicleNumber == number && v.Id != vehicle.Id))
                ModelState.AddModelError(nameof(AmbulanceVehicle.VehicleNumber), "This vehicle number is already registered (in this or another hospital of the group).");
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.AmbulanceVehicle))]
        public async Task<IActionResult> Edit(int id)
        {
            var vehicle = await _context.AmbulanceVehicles.FindAsync(id);
            if (vehicle == null) return NotFound();
            return View(vehicle);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        [MedyxHMS.Extensions.OpenedVersion(typeof(MedyxHMS.Models.AmbulanceVehicle))]
        public async Task<IActionResult> Edit(int id, AmbulanceVehicle vehicle)
        {
            if (id != vehicle.Id) return BadRequest();
            await CheckNumberAsync(vehicle);
            if (!ModelState.IsValid) return View(vehicle);

            if (!await _context.AmbulanceVehicles.AnyAsync(v => v.Id == id)) return NotFound(); // of another hospital
            _context.AmbulanceVehicles.Update(vehicle);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Vehicle updated.";
            return RedirectToAction(nameof(Index));
        }

        // ── Dispatches ────────────────────────────────────────────

        public async Task<IActionResult> Dispatches(DateTime? from = null, DateTime? to = null, int? vehicleId = null)
        {
            var query = _context.AmbulanceDispatches
                .Include(d => d.AmbulanceVehicle)
                .Include(d => d.Patient)
                .AsQueryable();

            if (from.HasValue)
                query = query.Where(d => d.DispatchTime >= from.Value);
            if (to.HasValue)
                query = query.Where(d => d.DispatchTime <= to.Value.AddDays(1).AddTicks(-1));
            if (vehicleId.HasValue)
                query = query.Where(d => d.AmbulanceVehicleId == vehicleId.Value);

            ViewBag.FromDate = from?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = to?.ToString("yyyy-MM-dd");
            ViewBag.VehicleId = vehicleId;
            ViewBag.Vehicles = await _context.AmbulanceVehicles.OrderBy(v => v.VehicleNumber).ToListAsync();

            var dispatches = await query
                .OrderByDescending(d => d.DispatchTime)
                .ToListAsync();
            return View(dispatches);
        }

        public async Task<IActionResult> Dispatch()
        {
            ViewBag.Vehicles = await _context.AmbulanceVehicles
                .Where(v => v.Status == "Available")
                .OrderBy(v => v.VehicleNumber)
                .ToListAsync();
            ViewBag.Patients = await HttpContext.PatientChoicesAsync();
            return View(new AmbulanceDispatch { DispatchTime = DateTime.Now });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Dispatch(AmbulanceDispatch model)
        {
            var vehicle = await _context.AmbulanceVehicles.FirstOrDefaultAsync(v => v.Id == model.AmbulanceVehicleId);
            if (vehicle == null) ModelState.AddModelError(nameof(model.AmbulanceVehicleId), "Choose a vehicle.");
            else if (vehicle.Status != "Available") ModelState.AddModelError(nameof(model.AmbulanceVehicleId), $"{vehicle.VehicleNumber} is not available at the moment. Choose another vehicle.");
            if (!ModelState.IsValid)
            {
                ViewBag.Vehicles = await _context.AmbulanceVehicles
                    .Where(v => v.Status == "Available").ToListAsync();
                ViewBag.Patients = await HttpContext.PatientChoicesAsync();
                return View(model);
            }

            model.Id = 0;
            model.Status = "Dispatched";
            _context.AmbulanceDispatches.Add(model);

            vehicle!.Status = "Dispatched";

            await _context.SaveChangesAsync();
            await _audit.LogActivityAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
                "DISPATCH", "AmbulanceDispatch", model.Id.ToString(), null,
                $"Vehicle {model.AmbulanceVehicleId} → {model.PickupAddress}");
            TempData["SuccessMessage"] = "Ambulance dispatched.";
            return RedirectToAction(nameof(Dispatches));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReturned(int id)
        {
            var dispatch = await _context.AmbulanceDispatches
                .Include(d => d.AmbulanceVehicle)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (dispatch == null) return NotFound();

            dispatch.Status = "Returned";
            dispatch.ReturnTime = DateTime.Now;
            if (dispatch.AmbulanceVehicle != null)
                dispatch.AmbulanceVehicle.Status = "Available";

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Ambulance marked as returned.";
            return RedirectToAction(nameof(Dispatches));
        }
    }
}
