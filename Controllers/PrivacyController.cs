using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Privacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedyxHMS.Controllers
{
    public sealed record PrivacyPage(List<PrivacyRequest> Requests, List<DataBreach> Breaches, PrivacyContact Contact);
    public sealed record PrivacyContact(string HospitalName, string ContactName, string Email, string Phone, string OwnText, bool OnlineAssistant);

    /// <summary>Privacy: requests of patients, the register of data breaches and the contact shown in the privacy policy.</summary>
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class PrivacyController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAuditService _audit;

        public PrivacyController(ApplicationDbContext db, IAuditService audit)
        {
            _db = db;
            _audit = audit;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        public static async Task<PrivacyContact> ContactAsync(ApplicationDbContext db, IConfiguration configuration)
        {
            var values = await db.Settings.AsNoTracking().Where(s => s.Category == "Privacy").ToDictionaryAsync(s => s.Key, s => s.Value ?? "");
            var hospital = await db.Hospitals.IgnoreQueryFilters().AsNoTracking().OrderByDescending(h => h.IsDefault).ThenBy(h => h.Id).FirstOrDefaultAsync();
            string Value(string key, string? other) => values.GetValueOrDefault("Privacy:" + key) is { Length: > 0 } v ? v : other ?? "";
            return new PrivacyContact(hospital?.Name ?? "the hospital", Value("ContactName", "Privacy contact"), Value("ContactEmail", hospital?.Email), Value("ContactPhone", hospital?.Phone),
                Value("PolicyText", ""), configuration.GetValue<bool>("OpenAI:Enabled"));
        }

        public async Task<IActionResult> Index() => View(new PrivacyPage(
            (await _db.PrivacyRequests.AsNoTracking().Include(r => r.Patient).OrderByDescending(r => r.ReceivedAt).Take(200).ToListAsync()).OrderBy(r => !r.IsOpen).ThenBy(r => r.IsOpen ? r.DueAt : DateTime.MaxValue).ToList(),
            await _db.DataBreaches.AsNoTracking().OrderBy(b => b.ClosedAt != null).ThenByDescending(b => b.FoundAt).Take(200).ToListAsync(),
            await ContactAsync(_db, HttpContext.RequestServices.GetRequiredService<IConfiguration>())));

        [HttpPost]
        public async Task<IActionResult> Answer(int id, string status, string? answer)
        {
            var request = await _db.PrivacyRequests.Include(r => r.Patient).FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return NotFound();
            answer = (answer ?? "").Trim();
            if (!PrivacyRequest.Statuses.Contains(status) || answer.Length > 3000 || (status is "Answered" or "Refused with reasons" && answer.Length == 0))
            {
                TempData["ErrorMessage"] = "Choose a status and write the answer for the patient (a refusal needs its reasons).";
                return RedirectToAction(nameof(Index));
            }
            request.Status = status;
            request.Answer = answer;
            request.AnsweredBy = User.Identity?.Name ?? "";
            request.AnsweredAt = request.IsOpen ? null : DateTime.Now;
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(UserId, "PRIVACY_REQUEST_" + (request.IsOpen ? "UPDATED" : "ANSWERED"), nameof(PrivacyRequest), id.ToString(), null, status);
            if (!request.IsOpen && request.Patient.UserId != null)
                await HttpContext.RequestServices.GetRequiredService<ISystemNotificationService>().CreateForUserAsync(request.Patient.UserId, "Your privacy request was answered",
                    "Open Settings, then Privacy, to read the answer.", "Privacy", nameof(PrivacyRequest), id.ToString(), request.PatientId);
            TempData["SuccessMessage"] = "Saved.";
            return RedirectToAction(nameof(Index));
        }

        // Everything the hospital holds about the patient of a request, for the person who answers it.
        [HttpPost]
        public async Task<IActionResult> CopyOfRecord(int id)
        {
            var request = await _db.PrivacyRequests.AsNoTracking().Include(r => r.Patient).FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return NotFound();
            var file = await HttpContext.RequestServices.GetRequiredService<PatientDataService>().CopyOfRecordAsync(request.PatientId, everything: true);
            await _audit.LogActivityAsync(UserId, "PATIENT_DATA_EXPORTED", nameof(Patient), request.PatientId.ToString(), null, $"For privacy request {id}");
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Patient record {request.Patient.PatientId}.xlsx");
        }

        public async Task<IActionResult> Breach(int? id)
        {
            var breach = id == null ? new DataBreach() : await _db.DataBreaches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
            return breach == null ? NotFound() : View(breach);
        }

        [HttpPost]
        public async Task<IActionResult> Breach(DataBreach model, bool close = false)
        {
            if (!DataBreach.HarmChoices.Contains(model.Harm)) ModelState.AddModelError(nameof(model.Harm), "Choose an assessment from the list.");
            if (model.FoundAt > DateTime.Now.AddMinutes(5)) ModelState.AddModelError(nameof(model.FoundAt), "This date is in the future.");
            if (model.Harm != DataBreach.HarmChoices[0] && string.IsNullOrWhiteSpace(model.Reasons)) ModelState.AddModelError(nameof(model.Reasons), "Write down the reasons for the assessment.");
            if (close && (model.Harm == DataBreach.HarmChoices[0] || model.MustTell)) ModelState.AddModelError("", "It can be closed when the assessment is made and, if serious harm is likely, the regulator and the people concerned have been told.");
            if (!ModelState.IsValid) return View(model);

            var row = model.Id == 0 ? new DataBreach { RecordedBy = User.Identity?.Name ?? "" } : await _db.DataBreaches.FirstOrDefaultAsync(b => b.Id == model.Id);
            if (row == null) return NotFound();
            if (row.ClosedAt != null) return Forbid();
            if (model.Id == 0) _db.DataBreaches.Add(row);
            (row.Title, row.FoundAt, row.Description, row.DataInvolved, row.PeopleConcerned, row.Containment, row.Harm, row.Reasons, row.RegulatorToldAt, row.PeopleToldAt, row.Prevention) =
                (model.Title, model.FoundAt, model.Description, model.DataInvolved ?? "", model.PeopleConcerned, model.Containment ?? "", model.Harm, model.Reasons ?? "", model.RegulatorToldAt, model.PeopleToldAt, model.Prevention ?? "");
            if (close) row.ClosedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(UserId, close ? "DATA_BREACH_CLOSED" : "DATA_BREACH_RECORDED", nameof(DataBreach), row.Id.ToString(), null, row.Harm);
            TempData["SuccessMessage"] = "Saved.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Contact(string? contactName, string? contactEmail, string? contactPhone, string? policyText)
        {
            foreach (var (key, value, max) in new[] { ("ContactName", contactName, 150), ("ContactEmail", contactEmail, 200), ("ContactPhone", contactPhone, 50), ("PolicyText", policyText, 20000) })
            {
                var text = (value ?? "").Trim();
                if (text.Length > max) text = text[..max];
                var name = "Privacy:" + key;
                var row = await _db.Settings.FirstOrDefaultAsync(s => s.Key == name);
                if (row == null) _db.Settings.Add(row = new Setting { Key = name, Type = "string", Category = "Privacy", Description = "Shown in the privacy policy", CreatedDate = DateTime.Now });
                (row.Value, row.ModifiedDate, row.ModifiedBy) = (text, DateTime.Now, User.Identity?.Name ?? "");
            }
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(UserId, "PRIVACY_POLICY_UPDATED", nameof(Setting), "Privacy");
            TempData["SuccessMessage"] = "Saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}
