using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

// Purpose: The pages on which a doctor or nurse opens another app for a patient, allows it to read the record, and ends the access.
namespace MedyxHMS.Controllers.Integration
{
    public sealed record AuthorizePage(SmartOffer Offer, SmartRequest Request, Patient? Patient, IReadOnlyList<Patient> Found, string? Search, bool Fixed);
    public sealed record AppsPage(Patient? Patient, IReadOnlyList<FhirApp> Apps, IReadOnlyList<FhirAppSession> Sessions, IReadOnlyDictionary<int, string> Names);

    [Authorize(Roles = ClinicalRoles.Clinicians)]
    public class ConnectedAppsController : ClinicalController
    {
        private readonly SmartAccess _smart;
        private readonly FhirService _fhir;
        private readonly IHospitalContext _hospital;
        private readonly IConfiguration _configuration;
        public ConnectedAppsController(SmartAccess smart, FhirService fhir, IHospitalContext hospital, IConfiguration configuration) { _smart = smart; _fhir = fhir; _hospital = hospital; _configuration = configuration; }

        private string FhirAddress => $"{Request.Scheme}://{Request.Host}/fhir";
        private bool IsOpen => _configuration.GetValue("Fhir:Enabled", true) && (Request.IsHttps || Request.Host.Host is "localhost" or "127.0.0.1");

        /// <summary>From here on the database shows the hospital of the app only. The person must work there.</summary>
        private bool EnterHospital(int hospitalId)
        {
            if (_hospital.AccessibleHospitals.All(h => h.Id != hospitalId)) return false;
            var scope = (HospitalContext)_hospital;
            scope.FilterEnabled = true;
            scope.ActiveHospitalId = hospitalId;
            return true;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? patientId)
        {
            var mine = _hospital.AccessibleHospitals.Select(h => h.Id).ToList();
            var now = DateTime.Now;
            var apps = !IsOpen ? new() : await Db.FhirApps.AsNoTracking().Include(a => a.FhirClient).ThenInclude(c => c.Hospital)
                .Where(a => a.LaunchUrl != "" && a.FhirClient.IsActive && a.FhirClient.ExpiresAt > now && a.FhirClient.HospitalId == _hospital.ActiveHospitalId && mine.Contains(a.FhirClient.HospitalId)).OrderBy(a => a.FhirClient.Name).ToListAsync();
            var sessions = await _smart.OpenSessionsAsync(Me.Id);
            var ids = sessions.Select(s => s.PatientId).ToList();
            var names = await Db.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FirstName} {p.LastName}, {p.PatientId}");
            return View(new AppsPage(patientId is { } id ? await _fhir.VisiblePatientAsync(id) : null, apps, sessions, names));
        }

        /// <summary>Opens an app for a patient. The app gets a sealed note, not the number of the patient.</summary>
        [HttpGet]
        public async Task<IActionResult> Start(int id, int patientId)
        {
            var now = DateTime.Now;
            var app = await Db.FhirApps.AsNoTracking().Include(a => a.FhirClient).FirstOrDefaultAsync(a => a.Id == id && a.LaunchUrl != "" && a.FhirClient.IsActive && a.FhirClient.ExpiresAt > now);
            if (!IsOpen || app == null || !EnterHospital(app.FhirClient.HospitalId)) throw new ClinicalException("This app cannot be opened.");
            if (await _fhir.VisiblePatientAsync(patientId) == null) throw new ClinicalException("This patient's record is not given to other apps: it is confidential, or the patient has no visit at this hospital.");
            return Redirect(QueryHelpers.AddQueryString(app.LaunchUrl, new Dictionary<string, string?> { ["iss"] = FhirAddress, ["launch"] = _smart.NewLaunch(app.FhirClientId, patientId, Me.Id) }));
        }

        [HttpPost]
        public Task<IActionResult> End(int id) => Do(async () =>
        {
            if (!await _smart.EndOwnAsync(id, Me.Id)) throw new ClinicalException("This access has already ended.");
        }, "The app can no longer read the record.");

        /// <summary>An app asks for access. The person sees who asks for what, chooses the patient and decides.</summary>
        [HttpGet]
        public async Task<IActionResult> Authorize([FromQuery] SmartRequest request, int? patientId, string? q)
        {
            if (!IsOpen) return NotFound();
            try
            {
                var offer = await OfferAsync(request);
                var patient = (offer.PatientId ?? patientId) is { } id ? await _fhir.VisiblePatientAsync(id) : null;
                if (offer.PatientId != null && patient == null) throw new SmartException("access_denied", "The record of this patient cannot be given");
                return View(new AuthorizePage(offer, request, patient, patient == null ? await _fhir.FindPatientsAsync(q) : Array.Empty<Patient>(), q, offer.PatientId != null));
            }
            catch (SmartException ex) { return Refuse(request, ex); }
        }

        [HttpPost]
        public async Task<IActionResult> Decide([FromForm] SmartRequest request, int patientId, bool allow, [FromServices] UserManager<ApplicationUser> users)
        {
            if (!IsOpen) return NotFound();
            try
            {
                // Everything is checked again: the form came back from the browser.
                var offer = await OfferAsync(request);
                if (!allow) throw new SmartException("access_denied", "The person refused");
                if (offer.PatientId != null && offer.PatientId != patientId || await _fhir.VisiblePatientAsync(patientId) == null) throw new SmartException("access_denied", "The record of this patient cannot be given");
                var user = await users.FindByIdAsync(Me.Id) ?? throw new SmartException("", "Your account was not found.");
                return HandOver(offer.Client.Name, request, ("code", await _smart.AllowAsync(offer, request, patientId, user)));
            }
            catch (SmartException ex) { return Refuse(request, ex); }
        }

        private async Task<SmartOffer> OfferAsync(SmartRequest request)
        {
            var offer = await _smart.CheckAsync(request, FhirAddress, Me.Id);
            return EnterHospital(offer.Client.HospitalId) ? offer : throw new SmartException("access_denied", "The person does not work at the hospital of this app");
        }

        private IActionResult Refuse(SmartRequest request, SmartException problem)
        {
            if (problem.Error.Length > 0) return HandOver("", request, ("error", problem.Error), ("error_description", problem.Message));
            Response.StatusCode = 400;
            return View("Refused", problem.Message);
        }

        /// <summary>A page of our own sends the person on: a redirect after a form would be stopped by our rule that forms go to this site only.</summary>
        private IActionResult HandOver(string name, SmartRequest request, params (string Name, string Value)[] values)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            var address = QueryHelpers.AddQueryString(request.Redirect_uri!, values.Append(("state", request.State ?? "")).Where(v => v.Item2.Length > 0).Select(v => KeyValuePair.Create(v.Item1, (string?)v.Item2)));
            return View("HandOver", (name, address));
        }
    }
}
