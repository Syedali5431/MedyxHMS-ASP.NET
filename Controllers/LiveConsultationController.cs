using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Video consultations, the staff side. Planning is for the front desk and the wards; the room itself opens
// for the doctor of the consultation only.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff")]
    public class LiveConsultationController : ClinicalController
    {
        private readonly TelemedicineService _video;
        public LiveConsultationController(TelemedicineService video) => _video = video;

        [HttpGet]
        public async Task<IActionResult> Index(string show = "open")
        {
            var query = Db.LiveConsultationSessions.AsNoTracking().Include(s => s.Patient).AsQueryable();
            // A doctor sees the own consultations.
            if (Me.IsDoctor && !Me.IsManager) query = query.Where(s => s.DoctorUserId == Me.Id);
            if (show != "all") query = query.Where(s => s.Status == "Scheduled" || s.Status == "InProgress");
            ViewBag.Show = show == "all" ? "all" : "open";
            var sessions = await (show == "all" ? query.OrderByDescending(s => s.ScheduledAt) : query.OrderBy(s => s.ScheduledAt)).Take(300).ToListAsync();
            var ids = sessions.Select(s => s.Id).ToList();
            ViewBag.Visits = await Db.VideoVisits.AsNoTracking().Where(v => ids.Contains(v.LiveConsultationSessionId)).ToDictionaryAsync(v => v.LiveConsultationSessionId);
            return View(sessions);
        }

        [HttpGet]
        public async Task<IActionResult> Schedule(int? patientId)
        {
            ViewBag.Doctors = await _video.DoctorsAsync();
            var patient = patientId == null ? null : await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId);
            var next = DateTime.Now.AddHours(1);
            return View(new LiveConsultationSession { PatientId = patient?.Id, PatientName = patient == null ? "" : $"{patient.FirstName} {patient.LastName}", DoctorUserId = Me.IsDoctor ? Me.Id : "", ScheduledAt = next.Date.AddHours(next.Hour), Platform = TelemedicineService.BuiltIn });
        }

        [HttpPost]
        public async Task<IActionResult> Schedule([Bind("PatientId,DoctorUserId,ScheduledAt,DurationMinutes,Platform,MeetingLink,MeetingId,MeetingPassword,Notes")] LiveConsultationSession model)
        {
            try
            {
                var id = await _video.ScheduleAsync(model);
                TempData["SuccessMessage"] = "The video consultation was planned. The patient sees it in the portal.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ClinicalException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                ViewBag.Doctors = await _video.DoctorsAsync();
                model.PatientName = await Db.Patients.Where(p => p.Id == model.PatientId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefaultAsync() ?? "";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var session = await Db.LiveConsultationSessions.AsNoTracking().Include(s => s.Patient).FirstOrDefaultAsync(s => s.Id == id);
            if (session == null || (Me.IsDoctor && !Me.IsManager && session.DoctorUserId != Me.Id)) return NotFound();
            ViewBag.Visit = await Db.VideoVisits.AsNoTracking().FirstOrDefaultAsync(v => v.LiveConsultationSessionId == id) ?? new VideoVisit();
            ViewBag.State = await _video.StateAsync(session);
            ViewBag.Window = await _video.WindowAsync(session);
            ViewBag.Mine = session.DoctorUserId == Me.Id;
            return View(session);
        }

        [HttpPost]
        public Task<IActionResult> UpdateStatus(int id, string? status, string? reason) => Do(() => _video.MoveAsync(id, status, reason), "The status was saved.");

        // ── The room, for the doctor of the consultation ─────────
        [HttpGet, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Room(int id)
        {
            var visit = await _video.JoinAsync(id);
            return View(visit);
        }

        [HttpGet, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Servers(int id)
        {
            await _video.ForClinicianAsync(id);
            return Json(await _video.IceServersAsync());
        }

        [HttpPost, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Poll(int id, long after) => await _video.PollAsync(id, VideoRooms.Clinician, after) is { } state ? Json(state) : NotFound();

        [HttpPost, Authorize(Roles = "Doctor"), RequestSizeLimit(200_000)]
        public async Task<IActionResult> Signal(int id, string? data) => await _video.SignalAsync(id, VideoRooms.Clinician, data) ? NoContent() : BadRequest();

        [HttpPost, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Admit(int id)
        {
            try { await _video.AdmitAsync(id); return NoContent(); }
            catch (ClinicalException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Problem(int id) { await _video.ReportProblemAsync(id, VideoRooms.Clinician); return NoContent(); }

        [HttpPost, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> Extend(int id)
        {
            try { await _video.ExtendAsync(id); return NoContent(); }
            catch (ClinicalException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost, Authorize(Roles = "Doctor")]
        public Task<IActionResult> Complete(int id, string? summary, bool release, DateTime? followUp) => Do(() => _video.CompleteAsync(id, summary, release, followUp), release ? "Saved. The patient can read the summary in the portal." : "Saved. Nothing was released to the patient.", $"/LiveConsultation/Details/{id}");
    }
}
