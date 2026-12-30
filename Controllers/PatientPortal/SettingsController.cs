using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Privacy;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Purpose: The patient's settings: phone, notices, two-step sign-in, privacy policy, copy of the record and privacy requests.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal")]
    [Authorize(Roles = "Patient")]
    [Route("PatientPortal/[controller]/[action]")]
    [MedyxHMS.Services.Clinical.PortalPart()]
    public class SettingsController : Controller
    {
        private readonly IPatientPortalService _patientPortalService;
        private readonly ApplicationDbContext _db;
        private readonly PatientDataService _data;
        private readonly IAuditService _audit;

        public SettingsController(IPatientPortalService patientPortalService, ApplicationDbContext db, PatientDataService data, IAuditService audit)
        {
            _patientPortalService = patientPortalService;
            _db = db;
            _data = data;
            _audit = audit;
        }

        private MedyxHMS.Services.Clinical.PatientSmsService Sms => HttpContext.RequestServices.GetRequiredService<MedyxHMS.Services.Clinical.PatientSmsService>();
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // GET: /PatientPortal/Settings/Index
        [HttpGet, HttpGet("/PatientPortal/Settings")]
        public async Task<IActionResult> Index()
        {
            var patient = await _patientPortalService.GetPatientByUserIdAsync(UserId);
            if (patient == null) return NotFound();
            return View(new PatientPortalSettingsViewModel
            {
                Patient = new PatientPortalDto { Id = patient.Id.ToString(), Email = patient.Email, Phone = patient.Phone, ProfileImagePath = patient.ProfileImagePath },
                Notices = await _data.PreferencesAsync(UserId),
                Sms = (await Sms.ChoiceAsync(patient.Id))?.Allowed == true
            });
        }

        // POST: /PatientPortal/Settings/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(PatientPortalSettingsViewModel viewModel)
        {
            var patient = await _patientPortalService.GetPatientByUserIdAsync(UserId);
            if (patient == null) return NotFound();
            try
            {
                var phone = (viewModel.Patient?.Phone ?? string.Empty).Trim();
                if (phone.Length > 20 || !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[0-9+() \-]*$"))
                {
                    TempData["ErrorMessage"] = "Enter the phone number with digits, spaces, + ( ) or - only.";
                    return RedirectToAction("Index");
                }
                if (patient.Phone != phone)
                {
                    patient.Phone = phone;
                    await _patientPortalService.UpdatePatientProfileAsync(patient);
                }
                await _data.SavePreferencesAsync(UserId, viewModel.Notices);
                // An empty box of a patient who was never asked is no answer.
                if ((viewModel.Sms || await Sms.ChoiceAsync(patient.Id) != null) && await Sms.SaveChoiceAsync(patient.Id, viewModel.Sms, "Patient portal", "Patient (portal)"))
                    await _audit.LogActivityAsync(UserId, "SMS_CHOICE", nameof(Patient), patient.Id.ToString(), null, viewModel.Sms ? "Agrees to SMS about appointments" : "No SMS about appointments");
                TempData["SuccessMessage"] = "Settings updated successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error updating settings: {ex.ForUser()}";
            }
            return RedirectToAction("Index");
        }

        // GET: /PatientPortal/Settings/Privacy
        [HttpGet]
        public async Task<IActionResult> Privacy()
        {
            ViewBag.Requests = await _db.PrivacyRequests.AsNoTracking().Where(r => r.Patient.UserId == UserId).OrderByDescending(r => r.ReceivedAt).Take(20).ToListAsync();
            return View(await PrivacyController.ContactAsync(_db, HttpContext.RequestServices.GetRequiredService<IConfiguration>()));
        }

        // POST: /PatientPortal/Settings/AskPrivacy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AskPrivacy(string kind, string details)
        {
            var patientId = await _db.Patients.Where(p => p.UserId == UserId).Select(p => p.Id).FirstOrDefaultAsync();
            if (patientId == 0) return NotFound();
            details = (details ?? string.Empty).Trim();
            if (!PrivacyRequest.Kinds.Contains(kind) || details.Length is < 5 or > 3000)
                TempData["ErrorMessage"] = "Choose what you need and describe it in a few words.";
            else if (await _db.PrivacyRequests.CountAsync(r => r.PatientId == patientId && (r.Status == "New" || r.Status == "In progress")) >= 5)
                TempData["ErrorMessage"] = "You have five open requests already. Please wait for an answer, or call the hospital.";
            else
            {
                var request = new PrivacyRequest { PatientId = patientId, Kind = kind, Details = details };
                _db.PrivacyRequests.Add(request);
                await _db.SaveChangesAsync();
                await _audit.LogActivityAsync(UserId, "PRIVACY_REQUEST_CREATED", nameof(PrivacyRequest), request.Id.ToString(), null, kind);
                await HttpContext.RequestServices.GetRequiredService<ISystemNotificationService>()
                    .NotifyRolesAsync(new[] { "Admin", "SuperAdmin" }, "New privacy request", $"{kind}. Answer by {request.DueAt:dd MMM yyyy}.", "Privacy", nameof(PrivacyRequest), request.Id.ToString());
                TempData["SuccessMessage"] = $"Your request was sent. You will have an answer by {request.DueAt:dd MMM yyyy}.";
            }
            return RedirectToAction(nameof(Privacy));
        }

        // POST: /PatientPortal/Settings/DownloadMyInformation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadMyInformation()
        {
            var patient = await _db.Patients.AsNoTracking().Where(p => p.UserId == UserId).Select(p => new { p.Id, p.PatientId }).FirstOrDefaultAsync();
            if (patient == null) return NotFound();
            var file = await _data.CopyOfRecordAsync(patient.Id, everything: false);
            await _audit.LogActivityAsync(UserId, "PATIENT_DATA_EXPORTED", nameof(Patient), patient.Id.ToString(), null, "Downloaded by the patient");
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"My information {patient.PatientId}.xlsx");
        }

        // GET: /PatientPortal/Settings/Security
        [HttpGet]
        public async Task<IActionResult> Security()
        {
            var since = DateTime.UtcNow.AddMinutes(-30);
            var actions = new[] { "PASSWORD_CHANGE", "PASSWORD_CHANGED_FORCED", "ADMIN_PASSWORD_RESET", "PASSWORD_RESET" };
            return View(new PatientPortalSecuritySettingsViewModel
            {
                TwoFactorEnabled = await _db.Users.Where(u => u.Id == UserId).Select(u => u.MFAEnabled).FirstOrDefaultAsync(),
                LastPasswordChange = await _db.AuditLogs.Where(a => actions.Contains(a.Action) && (a.UserId == UserId || a.EntityId == UserId)).MaxAsync(a => (DateTime?)a.Timestamp),
                RecentSignIns = await _db.AuditLogs.Where(a => a.UserId == UserId && a.Action.StartsWith("LOGIN")).OrderByDescending(a => a.Timestamp).Take(10)
                    .Select(a => new SignInLine(a.Timestamp, a.Action.StartsWith("LOGIN_SUCCESS"), a.IpAddress)).ToListAsync(),
                ActiveSessions = await _db.UserSessions.CountAsync(s => s.UserId == UserId && s.IsActive && s.LastActivityUtc > since)
            });
        }

        // POST: /PatientPortal/Settings/EnableTwoFactor – the same set-up with an authenticator app as for staff.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EnableTwoFactor() => LocalRedirect("/Account/EnableMFA");

        // POST: /PatientPortal/Settings/DisableTwoFactor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisableTwoFactor(string password)
        {
            var off = await HttpContext.RequestServices.GetRequiredService<IMFAService>().DisableAsync(UserId, password ?? string.Empty);
            HttpContext.RequestServices.GetRequiredService<ISecurityPolicyService>().ForgetMfaStatus(UserId);
            TempData[off ? "SuccessMessage" : "ErrorMessage"] = off ? "Two-step sign-in is off." : "Incorrect password.";
            return RedirectToAction(nameof(Security));
        }

        // POST: /PatientPortal/Settings/SignOutEverywhere – for a lost phone or a forgotten public computer.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignOutEverywhere()
        {
            var users = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
            var signIn = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Identity.SignInManager<ApplicationUser>>();
            var user = await users.GetUserAsync(User);
            if (user == null) return NotFound();
            await users.UpdateSecurityStampAsync(user);
            await signIn.RefreshSignInAsync(user);
            var now = DateTime.UtcNow;
            var here = HttpContext.Session.Id;
            await _db.UserSessions.Where(s => s.UserId == UserId && s.IsActive && s.SessionId != here)
                .ExecuteUpdateAsync(x => x.SetProperty(s => s.IsActive, false).SetProperty(s => s.LogoutAtUtc, now));
            await _audit.LogActivityAsync(UserId, "SIGNED_OUT_EVERYWHERE", "User", UserId);
            TempData["SuccessMessage"] = "All other devices are signed out within one minute.";
            return RedirectToAction(nameof(Security));
        }
    }
}

public record SignInLine(DateTime When, bool Succeeded, string? Address);

public class PatientPortalSecuritySettingsViewModel
{
    public bool TwoFactorEnabled { get; set; }
    public DateTime? LastPasswordChange { get; set; }
    public int ActiveSessions { get; set; }
    public List<SignInLine> RecentSignIns { get; set; } = new();
}
