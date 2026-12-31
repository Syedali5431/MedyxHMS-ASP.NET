using System.Security.Claims;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Patient portal "Messages" with the hospital, and "People": whose record is open and who else may open the own one.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal"), Authorize(Roles = "Patient"), AutoValidateAntiforgeryToken, Route("PatientPortal/[controller]/[action]"), PortalPart(PortalAccess.Messages)]
    public class MessagesController : Controller
    {
        private readonly PatientMessageService _messages;
        private readonly PortalPerson _person;
        private readonly IHospitalContext _hospitals;
        public MessagesController(PatientMessageService messages, PortalPerson person, IHospitalContext hospitals)
        {
            _messages = messages;
            _person = person;
            _hospitals = hospitals;
        }

        private async Task NoticeAsync() => (ViewBag.Emergency, ViewBag.Hours, ViewBag.Hospitals) = (await _messages.EmergencyNumberAsync(), await _messages.HoursAsync(), _hospitals.AllHospitals.Where(h => h.IsActive).ToList());

        [HttpGet, HttpGet("/PatientPortal/Messages")]
        public async Task<IActionResult> Index()
        {
            if (await _person.PatientIdAsync() is not { } patient) return NotFound();
            await NoticeAsync();
            return View(await _messages.OwnListAsync(_person.UserId, patient));
        }

        [HttpGet("{id:int}")]
        public Task<IActionResult> Conversation(int id) => ShowAsync(id, null);

        private async Task<IActionResult> ShowAsync(int id, string? draft)
        {
            if (await _person.PatientIdAsync() is not { } patient) return NotFound();
            await NoticeAsync();
            ViewBag.Draft = draft;
            if (await _messages.OwnOneAsync(_person.UserId, patient, id) is { } talk) return View("Conversation", talk);
            // A notice about another person leads here while a different record is open.
            TempData["WarningMessage"] = "This conversation is not part of the record that is open now. If it is about another person, choose the person first.";
            return LocalRedirect(PortalPartAttribute.Home);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await NoticeAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(int? hospitalId, string? topic, string? subject, string? body, bool noEmergency)
        {
            if (await _person.PatientIdAsync() is not { } patient) return NotFound();
            try
            {
                var open = _hospitals.AllHospitals.Where(h => h.IsActive).ToList();
                if (open.Count > 1 && open.All(h => h.Id != hospitalId)) throw new ClinicalException("Choose the hospital.");
                var talk = await _messages.AskAsync(_person.UserId, patient, await _person.ActingAsync(), open.Count > 1 ? hospitalId : _hospitals.DefaultHospitalId, topic, subject, body, noEmergency);
                TempData["SuccessMessage"] = "Your message was sent.";
                return RedirectToAction(nameof(Conversation), new { id = talk.Id });
            }
            catch (ClinicalException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                (ViewBag.HospitalId, ViewBag.Topic, ViewBag.Subject, ViewBag.Body) = (hospitalId, topic, subject, body);
                await NoticeAsync();
                return View();
            }
        }

        [HttpPost("{id:int}")]
        public async Task<IActionResult> Write(int id, string? body)
        {
            if (await _person.PatientIdAsync() is not { } patient) return NotFound();
            try
            {
                await _messages.WriteAsync(_person.UserId, patient, id, body);
                TempData["SuccessMessage"] = "Your message was sent.";
            }
            catch (ClinicalException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return await ShowAsync(id, body);
            }
            return RedirectToAction(nameof(Conversation), new { id });
        }
    }

    /// <summary>Has no PortalPart: this page must open for the own account and for another person alike.</summary>
    [Area("PatientPortal"), Authorize(Roles = "Patient"), AutoValidateAntiforgeryToken, Route("PatientPortal/[controller]/[action]")]
    public class PeopleController : Controller
    {
        private readonly PortalPerson _person;
        private readonly PortalAccessService _access;
        public PeopleController(PortalPerson person, PortalAccessService access)
        {
            _person = person;
            _access = access;
        }

        [HttpGet, HttpGet("/PatientPortal/People")]
        public async Task<IActionResult> Index()
        {
            ViewBag.Acting = await _person.ActingAsync();
            ViewBag.Others = await _access.OfPatientAccountAsync(_person.UserId);
            return View(await _person.PeopleAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Open(int id)
        {
            if (!await _person.OpenAsync(id)) TempData["ErrorMessage"] = "This access does not work any more. Please ask the hospital.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Back()
        {
            _person.Back();
            TempData["SuccessMessage"] = "You see your own record again.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> End(int id)
        {
            try
            {
                await _access.EndAsync(id, null, _person.UserId);
                TempData["SuccessMessage"] = "The access has ended.";
            }
            catch (ClinicalException ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction(nameof(Index));
        }
    }
}
