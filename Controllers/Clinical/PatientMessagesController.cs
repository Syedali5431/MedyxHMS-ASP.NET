using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: The hospital side of the patient portal: messages of patients, and the access of parents and carers.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = PatientMessageService.Users)]
    public class PatientMessagesController : ClinicalController
    {
        private readonly PatientMessageService _messages;
        public PatientMessagesController(PatientMessageService messages) => _messages = messages;

        [HttpGet]
        public async Task<IActionResult> Index(string? show, string? topic, int? patientId)
        {
            var (rows, confidential) = await _messages.ListAsync(show, topic, patientId);
            (ViewBag.Show, ViewBag.Topic, ViewBag.PatientId, ViewBag.Confidential) = (show, topic, patientId, confidential);
            ViewBag.Topics = PatientMessageService.Topics.Where(t => _messages.MayRead(t.Name)).ToList();
            ViewBag.Limit = DateTime.Now.AddHours(-await _messages.HoursAsync());
            return View(rows);
        }

        [HttpGet]
        public Task<IActionResult> Conversation(int id) => ShowAsync(id, null);

        private async Task<IActionResult> ShowAsync(int id, string? draft)
        {
            var talk = await _messages.OpenAsync(id);
            (ViewBag.MayAnswer, ViewBag.NoAnswer, ViewBag.Draft) = (_messages.MayAnswer(talk.Topic), await _messages.WhyNoAnswerAsync(talk), draft);
            return View("Conversation", talk);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? patientId)
        {
            ViewBag.Patient = patientId > 0 ? await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId && p.IsActive) : null;
            ViewBag.People = patientId > 0 ? await _messages.ReachableAsync(patientId.Value) : new List<(string UserId, string Name, bool Carer)>();
            ViewBag.Topics = PatientMessageService.Topics.Where(t => _messages.MayAnswer(t.Name)).ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(int patientId, string? toUserId, string? topic, string? subject, string? body)
        {
            var id = await _messages.StartAsync(patientId, toUserId, topic, subject, body);
            TempData["SuccessMessage"] = "The message was sent.";
            return RedirectToAction(nameof(Conversation), new { id });
        }

        /// <summary>A refused answer keeps its text: nobody should write it twice.</summary>
        [HttpPost]
        public async Task<IActionResult> Answer(int id, int seen, string? body)
        {
            try
            {
                await _messages.AnswerAsync(id, seen, body);
                TempData["SuccessMessage"] = "The answer was sent.";
            }
            catch (ClinicalException ex) when (ex is not ChartRestrictedException)
            {
                Db.ChangeTracker.Clear();
                TempData["ErrorMessage"] = ex.Message;
                return await ShowAsync(id, body);
            }
            return RedirectToAction(nameof(Conversation), new { id });
        }

        [HttpPost]
        public Task<IActionResult> Note(int id, string? body) => Do(() => _messages.NoteAsync(id, body), "The note was saved. The patient does not see it.", $"/PatientMessages/Conversation/{id}");
        [HttpPost]
        public Task<IActionResult> Take(int id, bool take) => Do(() => _messages.TakeAsync(id, take), take ? "You look after this conversation." : "Given back.", $"/PatientMessages/Conversation/{id}");
        [HttpPost]
        public Task<IActionResult> PassOn(int id, string? topic, string? reason) => Do(() => _messages.PassOnAsync(id, topic, reason), "The conversation was passed on.", "/PatientMessages");
        [HttpPost]
        public Task<IActionResult> Close(int id, int seen, string? reason) => Do(() => _messages.CloseAsync(id, seen, reason), "The conversation is finished.", "/PatientMessages");
        [HttpPost]
        public Task<IActionResult> Reopen(int id) => Do(() => _messages.ReopenAsync(id), "The conversation is open again.", $"/PatientMessages/Conversation/{id}");
    }

    [Authorize(Roles = PortalAccessService.Ending)]
    public class PortalAccessController : ClinicalController
    {
        private readonly PortalAccessService _access;
        public PortalAccessController(PortalAccessService access) => _access = access;

        [HttpGet]
        public async Task<IActionResult> Index(int? patientId, string? show)
        {
            var query = Db.PortalAccesses.AsNoTracking().Include(a => a.Patient).AsQueryable();
            if (patientId > 0) query = query.Where(a => a.PatientId == patientId);
            query = show == "all" ? query : query.Where(a => a.EndedAt == null && a.EndsAt > DateTime.Now);
            var rows = await query.OrderBy(a => a.EndsAt).Take(500).ToListAsync();
            var state = new Dictionary<int, string?>();
            foreach (var a in rows) state[a.Id] = await _access.WhyNotAsync(a);
            (ViewBag.State, ViewBag.Show, ViewBag.PatientId, ViewBag.Age, ViewBag.Months) = (state, show, patientId, await _access.AgeLimitAsync(), await _access.MonthsAsync());
            var messages = HttpContext.RequestServices.GetRequiredService<PatientMessageService>();
            (ViewBag.Hours, ViewBag.Emergency) = (await messages.HoursAsync(), await messages.EmergencyNumberAsync());
            return View(rows);
        }

        private async Task<IActionResult> FormAsync(PortalAccessInput input)
        {
            ViewBag.Patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PatientId);
            ViewBag.Carer = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.CarerPatientId);
            (ViewBag.Age, ViewBag.Months) = (await _access.AgeLimitAsync(), await _access.MonthsAsync());
            return View("Create", input);
        }

        [HttpGet, Authorize(Roles = PortalAccessService.Granting)]
        public Task<IActionResult> Create(int? patientId) => FormAsync(new PortalAccessInput { PatientId = patientId ?? 0 });

        [HttpPost, Authorize(Roles = PortalAccessService.Granting)]
        public async Task<IActionResult> Create(PortalAccessInput input)
        {
            try
            {
                await _access.GrantAsync(input);
                TempData["SuccessMessage"] = "The access works now.";
                return RedirectToAction(nameof(Index), new { patientId = input.PatientId });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await FormAsync(input);
            }
        }

        [HttpPost]
        public Task<IActionResult> End(int id, string? reason) => Do(() => _access.EndAsync(id, reason), "The access has ended.");

        [HttpPost, Authorize(Roles = PortalAccessService.Granting)]
        public Task<IActionResult> Rules(int age, int months, int hours, string? emergency) => Do(() => _access.SaveRulesAsync(age, months, hours, emergency), "Saved.");
    }
}
