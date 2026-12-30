using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Purpose: Patient portal "Video Visits": the patient's own video consultations, the waiting room and released summaries.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal"), Authorize(Roles = "Patient"), AutoValidateAntiforgeryToken, Route("PatientPortal/[controller]/[action]"), PortalPart(MedyxHMS.Models.PortalAccess.Appointments, SamePerson = false)]
    public class VideoVisitsController : Controller
    {
        private readonly TelemedicineService _video;
        private readonly PortalPerson _person;
        public VideoVisitsController(TelemedicineService video, PortalPerson person) => (_video, _person) = (video, person);

        public override async Task OnActionExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
        {
            var carer = await _person.ActingAsync();
            _video.CarerFor = carer?.PatientId;
            // The summary is a part of the record, not of the appointment.
            ViewBag.NoSummary = carer is { MayRecords: false };
            await base.OnActionExecutionAsync(context, next);
        }

        [HttpGet, HttpGet("/PatientPortal/VideoVisits")]
        public async Task<IActionResult> Index() => View(await _video.ListForPatientAsync());

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            if (await _video.ForPatientAsync(id) is not { } visit) return NotFound();
            (ViewBag.State, ViewBag.Window) = (await _video.StateAsync(visit.Session), await _video.WindowAsync(visit.Session));
            return View(visit);
        }

        [HttpPost("{id:int}")]
        public async Task<IActionResult> Agree(int id, bool agreed)
        {
            try { await _video.GiveConsentAsync(id, agreed); TempData["SuccessMessage"] = "Thank you. Your agreement was saved."; }
            catch (ClinicalException ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>Waiting room and room in one. For an outside platform the visit page with the link is shown again.</summary>
        [HttpPost("{id:int}")]
        public async Task<IActionResult> Enter(int id)
        {
            try
            {
                if (await _video.ArriveAsync(id) is not { } visit) return NotFound();
                return visit.Session.Platform == TelemedicineService.BuiltIn ? RedirectToAction(nameof(Room), new { id }) : RedirectToAction(nameof(Details), new { id });
            }
            catch (ClinicalException ex) { TempData["ErrorMessage"] = ex.Message; return RedirectToAction(nameof(Details), new { id }); }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Room(int id)
        {
            if (await _video.ForPatientAsync(id) is not { } visit) return NotFound();
            if (visit.Session.Platform != TelemedicineService.BuiltIn || visit.PatientArrivedAt == null || await _video.StateAsync(visit.Session) != "open") return RedirectToAction(nameof(Details), new { id });
            return View(visit);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Servers(int id) => await _video.ForPatientAsync(id) == null ? NotFound() : Json(await _video.IceServersAsync());

        [HttpPost]
        public async Task<IActionResult> Poll(int id, long after) => await _video.PollAsync(id, VideoRooms.Patient, after) is { } state ? Json(state) : NotFound();

        [HttpPost, RequestSizeLimit(200_000)]
        public async Task<IActionResult> Signal(int id, string? data) => await _video.SignalAsync(id, VideoRooms.Patient, data) ? NoContent() : BadRequest();

        [HttpPost]
        public async Task<IActionResult> Problem(int id) { await _video.ReportProblemAsync(id, VideoRooms.Patient); return NoContent(); }

        [HttpPost]
        public async Task<IActionResult> Leave(int id) { await _video.LeaveAsync(id); return NoContent(); }
    }
}
