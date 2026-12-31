using System.Security.Claims;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Permissions = MedyxHMS.Services.Interfaces.IAuthorizationService;

// Purpose: Pages of the waiting list for appointments. The rules live in WaitingListService. Saving waits for other bookings,
// so that a free time cannot be given away twice.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = WaitingListService.Users)]
    [OneAtATime(OneAtATimeAttribute.Appointments)]
    public class WaitingListController : ClinicalController
    {
        private readonly WaitingListService _list;
        private readonly PatientSmsService _sms;
        public WaitingListController(WaitingListService list, PatientSmsService sms)
        {
            _list = list;
            _sms = sms;
        }

        // The same permissions as for the appointments themselves.
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var permission = context.RouteData.Values["action"]?.ToString() switch { nameof(Index) or nameof(Details) => "ViewAppointments", nameof(Create) => "AddAppointments", _ => "EditAppointments" };
            var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(user) || !await HttpContext.RequestServices.GetRequiredService<Permissions>().HasPermissionAsync(user, permission)) { context.Result = Forbid(); return; }
            await base.OnActionExecutionAsync(context, next);
        }

        private async Task ChoicesAsync()
        {
            ViewBag.Departments = await Db.Departments.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync();
            ViewBag.Doctors = await Db.Doctors.AsNoTracking().Include(d => d.Department).Where(d => d.IsActive).OrderBy(d => d.FirstName).ThenBy(d => d.LastName).ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? departmentId, int? doctorId, string? urgency, string? show)
        {
            var closed = show == "closed";
            var query = Db.WaitingListEntries.AsNoTracking().Include(e => e.Patient).Include(e => e.Department).Include(e => e.Doctor).Include(e => e.Offers)
                .Where(e => closed ? e.Status == WaitingListEntry.Booked || e.Status == WaitingListEntry.Removed : e.Status == WaitingListEntry.Waiting || e.Status == WaitingListEntry.Offered);
            if (departmentId > 0) query = query.Where(e => e.DepartmentId == departmentId);
            if (doctorId > 0) query = query.Where(e => e.DoctorId == doctorId || e.DoctorId == null && Db.Doctors.Any(d => d.Id == doctorId && d.DepartmentId == e.DepartmentId));
            if (WaitingListEntry.Urgencies.Contains(urgency)) query = query.Where(e => e.Urgency == urgency);
            (ViewBag.Closed, ViewBag.DepartmentId, ViewBag.DoctorId, ViewBag.Urgency) = (closed, departmentId, doctorId, urgency);
            await ChoicesAsync();
            return View(closed ? await query.OrderByDescending(e => e.ClosedAt).Take(200).ToListAsync() : WaitingListService.InOrder(await query.ToListAsync()).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var entry = await Db.WaitingListEntries.AsNoTracking().Include(e => e.Patient).Include(e => e.Department).Include(e => e.Doctor).Include(e => e.Appointment).Include(e => e.Events).Include(e => e.Offers).ThenInclude(o => o.Doctor).FirstOrDefaultAsync(e => e.Id == id);
            if (entry == null) return NotFound();
            // An appointment made in the ordinary way often means that the wait is over.
            ViewBag.Others = await Db.Appointments.AsNoTracking().Include(a => a.Doctor).Where(a => a.PatientId == entry.PatientId && a.AppointmentDate >= DateTime.Today && a.Status != "Cancelled" && a.Doctor.DepartmentId == entry.DepartmentId && a.Id != entry.AppointmentId).OrderBy(a => a.AppointmentDate).Take(5).ToListAsync();
            ViewBag.NoSms = await _sms.WhyNotAsync(entry.PatientId);
            return View(entry);
        }

        private async Task<IActionResult> FormAsync(WaitingListInput input, WaitingListEntry? entry = null)
        {
            await ChoicesAsync();
            ViewBag.Entry = entry;
            ViewBag.Patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PatientId);
            return View("Edit", input);
        }

        [HttpGet]
        public Task<IActionResult> Create(int? patientId) => FormAsync(new WaitingListInput { PatientId = patientId ?? 0, Urgency = "Routine" });

        [HttpPost]
        public async Task<IActionResult> Create(WaitingListInput input)
        {
            try
            {
                var entry = await _list.AddAsync(input);
                TempData["SuccessMessage"] = "The patient is on the waiting list.";
                return RedirectToAction(nameof(Details), new { id = entry.Id });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await FormAsync(input);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var entry = await Db.WaitingListEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (entry == null) return NotFound();
            if (!entry.IsOpen) return RedirectToAction(nameof(Details), new { id });
            return await FormAsync(new WaitingListInput { PatientId = entry.PatientId, DepartmentId = entry.DepartmentId, DoctorId = entry.DoctorId, Urgency = entry.Urgency, SeeBy = entry.SeeBy, Reason = entry.Reason, Availability = entry.Availability, ShortNotice = entry.ShortNotice }, entry);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, long seen, WaitingListInput input)
        {
            try
            {
                await _list.ChangeAsync(id, seen, input);
                TempData["SuccessMessage"] = "Saved.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                var entry = await Db.WaitingListEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
                if (entry == null) return NotFound();
                input.PatientId = entry.PatientId;
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await FormAsync(input, entry);
            }
        }

        [HttpPost]
        public Task<IActionResult> Remove(int id, string? reason) => Do(() => _list.RemoveAsync(id, reason), "The patient was taken off the list.");

        [HttpPost]
        public Task<IActionResult> Return(int id, string? reason) => Do(() => _list.ReturnAsync(id, reason), "The patient is on the list again, with the old date.");

        // ── Free times ──
        [HttpGet]
        public async Task<IActionResult> Free()
        {
            await ChoicesAsync();
            ViewBag.Open = await Db.WaitingListOffers.AsNoTracking().Include(o => o.Doctor).Include(o => o.WaitingListEntry).ThenInclude(e => e.Patient).Where(o => o.Status == WaitingListOffer.Open).OrderBy(o => o.AnswerBy).ToListAsync();
            return View(await _list.FreeTimesAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Offer(int doctorId, DateTime startsAt)
        {
            if (startsAt <= DateTime.Now || startsAt > DateTime.Now.AddYears(1))
            {
                TempData["ErrorMessage"] = "Choose a time in the future, at most one year from now.";
                return RedirectToAction(nameof(Free));
            }
            ViewBag.Doctor = await Db.Doctors.AsNoTracking().Include(d => d.Department).FirstOrDefaultAsync(d => d.Id == doctorId && d.IsActive);
            if (ViewBag.Doctor == null) return NotFound();
            ViewBag.StartsAt = startsAt;
            ViewBag.Taken = await AppointmentSlots.WhyTakenAsync(Db, doctorId, startsAt, startsAt.TimeOfDay);
            ViewBag.AnswerBy = WaitingListService.UsualAnswerBy(startsAt, DateTime.Now);
            return View(await _list.CandidatesAsync(doctorId, startsAt));
        }

        [HttpPost]
        public async Task<IActionResult> Offer(int entryId, int doctorId, DateTime startsAt, DateTime? answerBy, string? passedOver)
        {
            TempData["SuccessMessage"] = await _list.OfferAsync(entryId, doctorId, startsAt, answerBy, passedOver);
            return RedirectToAction(nameof(Details), new { id = entryId });
        }

        /// <summary>The answer the patient gave on the phone or at the desk.</summary>
        [HttpPost]
        public Task<IActionResult> Answer(int offerId, bool accepted, string? note) => Do(() => _list.AnswerAsync(offerId, accepted, note), accepted ? "The appointment is booked." : "Written down. The patient keeps the place on the list.");

        [HttpPost]
        public async Task<IActionResult> Withdraw(int offerId, string? reason)
        {
            TempData["SuccessMessage"] = await _list.WithdrawAsync(offerId, reason);
            return Back();
        }

        [HttpPost]
        public async Task<IActionResult> SmsChoice(int patientId, bool allowed)
        {
            if (!await Db.Patients.AnyAsync(p => p.Id == patientId)) return NotFound();
            if (await _sms.SaveChoiceAsync(patientId, allowed, "Told the staff", Me.Name))
                await HttpContext.RequestServices.GetRequiredService<ClinicalStore>().AuditAsync("SMS_CHOICE", nameof(Patient), patientId, allowed ? "Agrees to SMS about appointments" : "No SMS about appointments");
            TempData["SuccessMessage"] = allowed ? "The patient agrees to SMS about appointments." : "The patient gets no SMS about appointments.";
            return Back();
        }
    }
}
