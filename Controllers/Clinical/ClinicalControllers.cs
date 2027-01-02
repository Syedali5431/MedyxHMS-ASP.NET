using MedyxHMS.Extensions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of the patient chart, orders, eMAR, results and decision support. The rules live in Services/Clinical.
namespace MedyxHMS.Controllers
{
    /// <summary>
    /// Turns the messages of the clinical services into page messages, and sends the user to the emergency-access page when a
    /// chart is confidential. Every POST is checked against cross-site request forgery.
    /// </summary>
    [AutoValidateAntiforgeryToken]
    public abstract class ClinicalController : Controller
    {
        protected ApplicationDbContext Db => HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        protected ClinicalUser Me => HttpContext.RequestServices.GetRequiredService<ClinicalUser>();

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executed = await next();
            if (executed.ExceptionHandled || executed.Exception is not ClinicalException problem) return;
            executed.ExceptionHandled = true;
            if (problem is ChartRestrictedException restricted)
            {
                executed.Result = RedirectToAction("EmergencyAccess", "ClinicalChart", new { id = restricted.PatientId });
                return;
            }
            TempData["ErrorMessage"] = problem.Message;
            executed.Result = HttpMethods.IsPost(Request.Method) ? Back() : RedirectToAction("Index");
        }

        /// <summary>Runs the work, then returns to the page the user came from (or the given page) with a message.</summary>
        protected async Task<IActionResult> Do(Func<Task> work, string success, string? url = null)
        {
            await work();
            TempData["SuccessMessage"] = success;
            return url == null ? Back() : LocalRedirect(url);
        }

        /// <summary>The page the form was on. Only addresses of this application are followed.</summary>
        protected IActionResult Back()
        {
            var target = Request.HasFormContentType ? Request.Form["returnUrl"].ToString() : "";
            if (target.Length == 0 && Uri.TryCreate(Request.Headers.Referer, UriKind.Absolute, out var referer) && referer.Authority == Request.Host.Value)
                target = referer.PathAndQuery;
            return Url.IsLocalUrl(target) ? LocalRedirect(target) : RedirectToAction("Index");
        }

        protected Task<List<Doctor>> DoctorsAsync() => Db.Doctors.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.FirstName).ToListAsync();
        protected Task<List<Bed>> FreeBedsAsync() => Db.Beds.AsNoTracking().Include(b => b.Ward).Where(b => b.IsActive && b.Status == "Available").OrderBy(b => b.Ward.Name).ThenBy(b => b.BedNumber).ToListAsync();
    }

    /// <summary>Search used by the patient pickers: name, patient number or phone, at most 15 matches.</summary>
    [Authorize(Roles = AppRoles.Staff)]
    public class PatientLookupController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PatientLookupController(ApplicationDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Index(string? q)
        {
            var term = q?.Trim() ?? "";
            if (term.Length < 2) return Json(Array.Empty<object>());
            var found = await _db.Patients.AsNoTracking()
                .Where(p => p.IsActive && ((p.FirstName + " " + p.LastName).Contains(term) || p.PatientId.Contains(term) || p.Phone.Contains(term)
                    || _db.PatientMerges.Any(m => m.KeptPatientId == p.Id && m.UndoneAt == null && m.RemovedNumber.Contains(term))))
                .OrderBy(p => p.PatientId == term ? 0 : p.PatientId.StartsWith(term) ? 1 : 2).ThenBy(p => p.FirstName).ThenBy(p => p.LastName).Take(15) // the exact number first
                .Select(p => new { p.Id, p.PatientId, p.FirstName, p.LastName, p.DateOfBirth, p.Gender }).ToListAsync();
            return Json(found.Select(p => new { id = p.Id, text = $"{p.FirstName} {p.LastName}", detail = $"{p.PatientId} · {p.DateOfBirth:dd-MMM-yyyy} · {p.Gender}" }));
        }
    }

    // ── Chart ────────────────────────────────────────────────────
    [Authorize(Roles = ClinicalRoles.ChartReaders)]
    public class ClinicalChartController : ClinicalController
    {
        private readonly ChartService _chart;
        private readonly EarlyWarningService _warning;
        private readonly DraftService _drafts;
        public ClinicalChartController(ChartService chart, EarlyWarningService warning, DraftService drafts)
        {
            _drafts = drafts;
            _chart = chart;
            _warning = warning;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Patients in hospital now, so the usual chart is one click away.
            ViewBag.Inpatients = await Db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Bed).ThenInclude(b => b.Ward).Include(a => a.Doctor)
                .Where(a => a.Status == "Admitted").OrderBy(a => a.Bed.Ward.Name).ThenBy(a => a.Bed.BedNumber).ToListAsync();
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Chart(int id)
        {
            if (await PatientIdentityService.KeptIdAsync(Db, id) is { } kept) return RedirectToAction(nameof(Chart), new { id = kept });
            return View(await _chart.GetAsync(id));
        }

        [HttpGet]
        public async Task<IActionResult> EmergencyAccess(int id)
        {
            var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            return patient == null ? NotFound() : View(patient);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> EmergencyAccess(int id, string? reason) =>
            Do(() => _chart.GrantEmergencyAccessAsync(id, reason), "Emergency access is open for a limited time. The administrators have been informed.", Url.Action("Chart", new { id }));

        [HttpGet, Authorize(Roles = AppRoles.Managers)]
        public async Task<IActionResult> AccessReview() =>
            View(await Db.EmergencyAccessGrants.AsNoTracking().Include(g => g.Patient).OrderBy(g => g.ReviewedAt != null).ThenByDescending(g => g.GrantedAt).Take(200).ToListAsync());

        [HttpPost, Authorize(Roles = AppRoles.Managers)]
        public Task<IActionResult> ReviewAccess(int id, string? notes) => Do(() => _chart.ReviewEmergencyAccessAsync(id, notes), "Review saved.");

        [HttpPost]
        public Task<IActionResult> Restrict(int patientId, bool restrict, string? reason) =>
            Do(() => _chart.SetRestrictionAsync(patientId, restrict, reason), restrict ? "The chart is now confidential." : "The chart is open to clinical staff again.");

        [HttpPost]
        public Task<IActionResult> AddAllergy(int patientId, string? substance, string? allergyType, string? reaction, string? severity, string? responsible, bool fromRegistration) =>
            Do(() => _chart.AddAllergyAsync(patientId, substance, allergyType, reaction, severity, responsible, fromRegistration), "Allergy recorded.");

        [HttpPost]
        public Task<IActionResult> UpdateAllergy(int id, string? reaction, string? severity) => Do(() => _chart.UpdateAllergyAsync(id, reaction, severity), "Allergy changed. It needs to be verified again.");

        [HttpPost]
        public Task<IActionResult> VerifyAllergy(int id, string? status, string? basis) => Do(() => _chart.VerifyAllergyAsync(id, status, basis), "Verification saved.");

        [HttpPost]
        public Task<IActionResult> AllergyStatus(int id, string? status, string? reason) => Do(() => _chart.SetAllergyStatusAsync(id, status, reason), "Allergy updated.");

        [HttpPost]
        public Task<IActionResult> AddProblem(int patientId, string? description, string? code, string? codeSystem, DateTime? onset, string? notes) =>
            Do(() => _chart.AddProblemAsync(patientId, description, code, codeSystem, onset, notes), "Problem added.");

        [HttpPost]
        public Task<IActionResult> ProblemStatus(int id, string? status) => Do(() => _chart.SetProblemStatusAsync(id, status), "Problem updated.");

        [HttpPost]
        public Task<IActionResult> AddHistory(int patientId, string? category, string? description, string? when) =>
            Do(() => _chart.AddHistoryAsync(patientId, category, description, when), "History added.");

        [HttpPost]
        public Task<IActionResult> AddImmunization(int patientId, string? vaccine, string? dose, DateTime givenOn, string? batch, string? site, DateTime? nextDue) =>
            Do(() => _chart.AddImmunizationAsync(patientId, vaccine, dose, givenOn, batch, site, nextDue), "Immunisation recorded.");

        [HttpPost]
        public Task<IActionResult> InError(string kind, int id) => Do(() => _chart.MarkInErrorAsync(kind, id), "Marked as entered in error.");

        [HttpPost]
        public async Task<IActionResult> AddVitals(VitalSign vitals)
        {
            // The patient and encounter are checked by the service; only the ranges of the measurements matter here.
            var invalid = ModelState.Where(e => e.Value?.Errors.Count > 0 && !e.Key.StartsWith("Patient")).SelectMany(e => e.Value!.Errors).FirstOrDefault();
            if (invalid != null) throw new ClinicalException(invalid.ErrorMessage);
            var alerts = await _chart.AddVitalsAsync(vitals);
            var score = (await _warning.ForVitalsAsync(new[] { vitals.Id })).Values.FirstOrDefault();
            var text = "Observations saved." + (alerts > 0 ? $" {alerts} value(s) are outside the hospital's limits: the care team has been alerted." : "");
            if (score != null) text += $" Early warning score {(score.IsComplete ? "" : "at least ")}{score.Total}: {score.StepName}. {score.Instruction}" + (score.IsComplete ? "" : $" Not measured: {score.Missing}.");
            TempData[alerts > 0 || score is { } s && (s.AnswerMinutes > 0 || !s.IsComplete) ? "WarningMessage" : "SuccessMessage"] = ClinicalStore.Cut(text, 1500);
            return Back();
        }

        [HttpPost]
        public Task<IActionResult> StrikeVitals(int id, string? reason) => Do(() => _chart.StrikeOutVitalsAsync(id, reason), "Observation struck out.");

        [HttpPost]
        public Task<IActionResult> AddConsent(int patientId, string? consentType, string? decision, string? givenBy, string? details, DateTime? validUntil) =>
            Do(() => _chart.AddConsentAsync(patientId, consentType, decision, givenBy, details, validUntil), "Consent recorded.");

        [HttpPost]
        public Task<IActionResult> AddNote(int patientId, string? encounterType, int? encounterId, string? noteType, string? title, string? body, int? draftId) =>
            Do(async () => await _drafts.SavedAsync(draftId, patientId, nameof(ClinicalNote), await _chart.AddNoteAsync(patientId, encounterType, encounterId, noteType, title, body), body), "Note saved.");

        [HttpGet]
        public async Task<IActionResult> Note(int id) => View(await _chart.NoteVersionsAsync(id));

        [HttpPost]
        public async Task<IActionResult> AmendNote(int id, string? title, string? body, string? reason)
        {
            var newId = await _chart.AmendNoteAsync(id, title, body, reason);
            TempData["SuccessMessage"] = "A new version was saved. The earlier text is kept below.";
            return RedirectToAction(nameof(Note), new { id = newId });
        }

        [HttpGet]
        public async Task<IActionResult> Form(string key, int patientId, string? encounterType, int? encounterId, int? scheduleId, int? amendId, string? returnUrl)
        {
            var form = ClinicalFormCatalog.Find(key);
            if (form == null) return NotFound();
            await _chart.RequireAccessAsync(patientId);
            if (!_chart.CanComplete(form)) throw new ClinicalException($"This form is completed by: {string.Join(", ", form.Roles)}.");
            var answers = new Dictionary<string, string>();
            if (amendId.HasValue)
            {
                var entry = (await _chart.FormVersionsAsync(amendId.Value)).First();
                if (entry.PatientId != patientId || entry.FormKey != key) return NotFound();
                answers = ChartService.Answers(entry);
                amendId = entry.Id;
            }
            return View(new FormPage(form, patientId, encounterType ?? EncounterTypes.Chart, encounterId, scheduleId, amendId, Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Chart", new { id = patientId })!, answers, null));
        }

        [HttpPost]
        public async Task<IActionResult> SaveForm(string key, int patientId, string? encounterType, int? encounterId, int? scheduleId, int? amendId, string? reason, string? returnUrl)
        {
            var form = ClinicalFormCatalog.Find(key);
            if (form == null) return NotFound();
            var answers = form.Fields.ToDictionary(f => f.Key, f => (string?)Request.Form["f_" + f.Key].ToString());
            try
            {
                await _chart.SaveFormAsync(key, patientId, encounterType, encounterId, scheduleId, amendId, reason, answers);
            }
            catch (ClinicalException ex) when (ex is not ChartRestrictedException)
            {
                // Show the form again with everything that was typed.
                return View("Form", new FormPage(form, patientId, encounterType ?? EncounterTypes.Chart, encounterId, scheduleId, amendId, Url.IsLocalUrl(returnUrl) ? returnUrl! : "/ClinicalChart", answers.ToDictionary(a => a.Key, a => a.Value ?? ""), ex.ForUser()));
            }
            TempData["SuccessMessage"] = $"{form.Title} saved.";
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Chart), new { id = patientId });
        }

        [HttpGet]
        public async Task<IActionResult> FormEntry(int id) => View(await _chart.FormVersionsAsync(id));
    }

    public sealed record FormPage(FormDefinition Form, int PatientId, string EncounterType, int? EncounterId, int? ScheduleId, int? AmendId, string ReturnUrl, Dictionary<string, string> Answers, string? Error);

    // ── Orders ───────────────────────────────────────────────────
    [Authorize(Roles = ClinicalRoles.Results + ",Pharmacist")]
    public class OrdersController : ClinicalController
    {
        private readonly OrderService _orders;
        private readonly ChartService _chart;
        public OrdersController(OrderService orders, ChartService chart)
        {
            _orders = orders;
            _chart = chart;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status = "open", string? type = null, int? patientId = null)
        {
            var query = Db.ClinicalOrders.AsNoTracking().Include(o => o.Patient).AsQueryable();
            query = status switch
            {
                "waiting" => query.Where(o => o.Status == ClinicalOrder.AwaitingAuthorisation),
                "closed" => query.Where(o => o.Status == ClinicalOrder.Completed || o.Status == ClinicalOrder.Cancelled || o.Status == ClinicalOrder.Rejected),
                _ => query.Where(o => o.Status == ClinicalOrder.AwaitingAuthorisation || o.Status == ClinicalOrder.Authorised || o.Status == ClinicalOrder.InProgress)
            };
            if (!string.IsNullOrEmpty(type)) query = query.Where(o => o.OrderType == type);
            if (patientId.HasValue) query = query.Where(o => o.PatientId == patientId);
            ViewBag.Status = status;
            ViewBag.Type = type;
            ViewBag.Waiting = await Db.ClinicalOrders.CountAsync(o => o.Status == ClinicalOrder.AwaitingAuthorisation);
            return View(await query.OrderBy(o => o.Priority == "STAT" ? 0 : o.Priority == "Urgent" ? 1 : 2).ThenByDescending(o => o.OrderedAt).Take(300).ToListAsync());
        }

        private async Task<IActionResult> CreateViewAsync(OrderRequest request, IReadOnlyList<CheckFinding>? findings = null)
        {
            if (request.PatientId > 0) await _chart.RequireAccessAsync(request.PatientId);
            ViewBag.LabTests = await Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.RadiologyTests = await Db.RadiologyTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.Medicines = await Db.Medicines.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync();
            ViewBag.Findings = findings;
            ViewBag.DoseLimits = await Db.DoseLimits.Where(l => l.Status == DoseLimit.Approved).Select(l => l.Substance).Distinct().CountAsync();
            return View("Create", request);
        }

        [HttpGet, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Create(int? patientId, string? encounterType, int? encounterId, string? orderType, int? medicineId, string? dose, string? route, string? frequency, string? clinicalReason) =>
            CreateViewAsync(new OrderRequest { PatientId = patientId ?? 0, EncounterType = encounterType ?? EncounterTypes.Chart, EncounterId = encounterId, OrderType = orderType ?? ClinicalOrder.Laboratory, MedicineId = medicineId, Dose = dose, Route = route, Frequency = frequency, ClinicalReason = clinicalReason, StartAt = DateTime.Now });

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Create(OrderRequest request)
        {
            try
            {
                if (request.PatientId <= 0) throw new ClinicalException("Choose the patient.");
                var order = await _orders.PlaceAsync(request);
                TempData["SuccessMessage"] = order.Status == ClinicalOrder.AwaitingAuthorisation ? $"Order {order.OrderNumber} was sent to the doctor for authorisation." : $"Order {order.OrderNumber} was placed.";
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }
            catch (ClinicalException ex) when (ex is not ChartRestrictedException)
            {
                ModelState.AddModelError("", ex.ForUser());
                return await CreateViewAsync(request, (ex as OverrideNeededException)?.Findings);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await Db.ClinicalOrders.AsNoTracking().Include(o => o.Patient).Include(o => o.Events).Include(o => o.LabResult!).ThenInclude(r => r.LabTest).Include(o => o.RadiologyResult).Include(o => o.MedicationOrder).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            await _chart.RequireAccessAsync(order.PatientId);
            ViewBag.Alerts = order.MedicationOrderId == null ? new List<ClinicalAlert>() : await Db.ClinicalAlerts.AsNoTracking().Where(a => a.SourceType == "MedicationOrder" && a.SourceId == order.MedicationOrderId).OrderBy(a => a.Id).ToListAsync();
            ViewBag.SetUse = await Db.OrderSetUseLines.AsNoTracking().Include(l => l.OrderSetUse).ThenInclude(u => u.OrderSetVersion).FirstOrDefaultAsync(l => l.ClinicalOrderId == id);
            return View(order);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Authorise(int id) => Do(() => _orders.AuthoriseAsync(id), "Order authorised.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Reject(int id, string? reason) => Do(() => _orders.RejectAsync(id, reason), "Order rejected.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Cancel(int id, string? reason) => Do(() => _orders.CancelAsync(id, reason), "Order cancelled.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Complete(int id, string? outcome) => Do(() => _orders.CompleteProcedureAsync(id, outcome), "Procedure completed.");
    }

    // ── eMAR ─────────────────────────────────────────────────────
    [Authorize(Roles = ClinicalRoles.Ward + ",Pharmacist")]
    public class EmarController : ClinicalController
    {
        private readonly MedicationAdministrationService _medicines;
        private readonly ControlledMedicineService _controlled;
        public EmarController(MedicationAdministrationService medicines, ControlledMedicineService controlled)
        {
            _medicines = medicines;
            _controlled = controlled;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.ToVerify = await Db.MedicationOrders.AsNoTracking().Include(o => o.Patient).Where(o => o.Status == MedicationOrder.Active && o.PharmacistVerifiedAt == null).OrderBy(o => o.OrderedAt).Take(200).ToListAsync();
            return View(await _medicines.DueListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Chart(int id, DateTime? day)
        {
            var orders = await _medicines.OrdersAsync(id);
            var date = (day ?? DateTime.Today).Date;
            ViewBag.PatientId = id;
            ViewBag.Day = date;
            ViewBag.Controlled = await _controlled.SourcesAsync(orders.Where(o => o.Status == MedicationOrder.Active).ToList(), id);
            ViewBag.Slots = MedicationAdministrationService.DaySlots(orders, date, DateTime.Now, await _medicines.WindowMinutesAsync());
            return View(orders);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Record(ChartDoseRequest request) => Do(() => _medicines.ChartAsync(request), "Dose recorded.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Stop(int id, string? reason) => Do(() => _medicines.StopAsync(id, reason), "Medicine stopped.");

        [HttpPost, Authorize(Roles = "Pharmacist")]
        public Task<IActionResult> Verify(int id) => Do(() => _medicines.PharmacistVerifyAsync(id), "Order checked.");

        /// <summary>Wristband and dose labels with barcodes for bedside scanning.</summary>
        [HttpGet]
        public async Task<IActionResult> Labels(int id)
        {
            var orders = await _medicines.OrdersAsync(id);
            ViewBag.Patient = await Db.Patients.AsNoTracking().FirstAsync(p => p.Id == id);
            return View(orders.Where(o => o.Status == MedicationOrder.Active).ToList());
        }
    }

    // ── Results ──────────────────────────────────────────────────
    [Authorize(Roles = ClinicalRoles.Results)]
    public class ResultsController : ClinicalController
    {
        private readonly ResultReviewService _results;
        public ResultsController(ResultReviewService results) => _results = results;

        [HttpGet]
        public async Task<IActionResult> Index(string? show = "waiting", int? patientId = null)
        {
            await _results.SyncAsync();
            var query = Db.ResultReviews.AsNoTracking().Include(r => r.Patient).Include(r => r.LabResult!).ThenInclude(r => r.LabTest).Include(r => r.RadiologyResult!).ThenInclude(r => r.RadiologyTest).AsQueryable();
            ViewBag.CriticalWaiting = await Db.ResultReviews.CountAsync(r => r.IsCritical && r.Status == ResultReview.AwaitingReview);
            query = show switch
            {
                "critical" => query.Where(r => r.IsCritical && r.Status == ResultReview.AwaitingReview),
                "reviewed" => query.Where(r => r.Status == ResultReview.Acknowledged),
                _ => query.Where(r => r.Status == ResultReview.AwaitingReview)
            };
            if (patientId.HasValue) query = query.Where(r => r.PatientId == patientId);
            // Confidential charts are listed without content; opening them needs access.
            ViewBag.Restricted = (await Db.PatientRestrictions.Where(r => r.IsActive).Select(r => r.PatientId).ToListAsync()).ToHashSet();
            ViewBag.Show = show;
            return View(await query.OrderByDescending(r => r.IsCritical && r.Status == ResultReview.AwaitingReview).ThenByDescending(r => r.CreatedAt).Take(300).ToListAsync());
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Acknowledge(int id, string? actionTaken) => Do(() => _results.AcknowledgeAsync(id, actionTaken), "Result reviewed.");
    }

    // ── Alerts and rules ─────────────────────────────────────────
    [Authorize(Roles = ClinicalRoles.Ward + ",Pharmacist")]
    public class DecisionSupportController : ClinicalController
    {
        private readonly DecisionSupportService _support;
        private readonly RuleGovernanceService _rules;
        public DecisionSupportController(DecisionSupportService support, RuleGovernanceService rules)
        {
            _support = support;
            _rules = rules;
        }

        [HttpGet]
        public async Task<IActionResult> Index(bool answered = false)
        {
            ViewBag.Answered = answered;
            ViewBag.Restricted = (await Db.PatientRestrictions.Where(r => r.IsActive).Select(r => r.PatientId).ToListAsync()).ToHashSet();
            return View(await Db.ClinicalAlerts.AsNoTracking().Include(a => a.Patient).Where(a => answered ? a.Status != ClinicalAlert.Open : a.Status == ClinicalAlert.Open)
                .OrderBy(a => a.Severity == "Critical" ? 0 : a.Severity == "Warning" ? 1 : 2).ThenByDescending(a => a.RaisedAt).Take(300).ToListAsync());
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Answer(int id, string? note) => Do(() => _support.AnswerAlertAsync(id, note), "Alert answered.");

        [HttpGet]
        public async Task<IActionResult> Rules()
        {
            ViewBag.LabTests = await LabTestsAsync();
            ViewBag.Versions = (await Db.ClinicalRuleVersions.AsNoTracking().ToListAsync()).ToLookup(v => v.ClinicalRuleId);
            ViewBag.Reference = await Db.MedicineReferenceSets.AsNoTracking().Where(s => s.Status == MedicineReferenceSet.Active).OrderBy(s => s.Name).ToListAsync();
            return View(await Db.ClinicalRules.AsNoTracking().Include(r => r.LabTest).OrderByDescending(r => r.IsActive).ThenBy(r => r.RuleType).ThenBy(r => r.Name).ToListAsync());
        }

        private Task<List<LabTest>> LabTestsAsync() => Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();

        /// <summary>One rule with its versions, tests and history.</summary>
        [HttpGet]
        public async Task<IActionResult> Rule(int id)
        {
            var rule = await Db.ClinicalRules.AsNoTracking().Include(r => r.LabTest).FirstOrDefaultAsync(r => r.Id == id);
            if (rule == null) return NotFound();
            ViewBag.LabTests = await LabTestsAsync();
            ViewBag.Versions = await Db.ClinicalRuleVersions.AsNoTracking().Include(v => v.Tests).Where(v => v.ClinicalRuleId == id).OrderByDescending(v => v.VersionNumber).ToListAsync();
            ViewBag.Events = await Db.ClinicalRuleEvents.AsNoTracking().Where(e => e.ClinicalRuleId == id).OrderByDescending(e => e.Id).Take(200).ToListAsync();
            return View(rule);
        }

        private const string RuleFields = "RuleType,Name,TermA,TermB,LabTestId,LowLimit,HighLimit,Severity,Message,SourceReference";
        private const string RuleEditors = "SuperAdmin,Admin,Doctor";

        [HttpPost, Authorize(Roles = RuleEditors)]
        public async Task<IActionResult> AddRule([Bind(RuleFields)] ClinicalRule rule)
        {
            var added = await _rules.AddAsync(rule);
            TempData["SuccessMessage"] = "Rule saved as a draft. Test it below. It takes effect after another doctor has approved it.";
            return RedirectToAction(nameof(Rule), new { id = added.Id });
        }

        [HttpPost, Authorize(Roles = RuleEditors)]
        public Task<IActionResult> AddVersion(int id, [Bind(RuleFields)] ClinicalRule rule, string? reason) => Do(() => _rules.AddVersionAsync(id, rule, reason), "New version saved as a draft.");

        [HttpPost, Authorize(Roles = RuleEditors)]
        public async Task<IActionResult> TestRule(int versionId, string? scenario, string? ordered, string? current, decimal? value, bool expectAlert)
        {
            var passed = await _rules.RunTestAsync(versionId, scenario, ordered, current, value, expectAlert);
            TempData[passed ? "SuccessMessage" : "ErrorMessage"] = passed ? "Test passed: the rule answered as expected." : "Test failed: the rule did not answer as expected. Correct the rule or the scenario.";
            return Back();
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> ApproveRule(RuleDecision decision) => Do(() => _rules.ApproveAsync(decision), "Version approved. It is in force from its effective date.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RejectRule(int versionId, string? note) => Do(() => _rules.RejectAsync(versionId, note), "Version rejected.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RollBackRule(int versionId, string? reason) => Do(() => _rules.RollBackAsync(versionId, reason), "The earlier version is in force again.");

        [HttpPost, Authorize(Roles = RuleEditors)]
        public Task<IActionResult> SwitchRule(int id, bool on, string? reason) => Do(() => _rules.SwitchAsync(id, on, reason), on ? "Rule switched on." : "Rule switched off.");
    }

    // ── Medicine reference ───────────────────────────────────────
    [Authorize(Roles = "SuperAdmin,Admin,Doctor,Pharmacist")]
    public class MedicineReferenceController : ClinicalController
    {
        private readonly MedicineReferenceService _reference;
        public MedicineReferenceController(MedicineReferenceService reference) => _reference = reference;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var medicines = Db.Medicines.IgnoreQueryFilters().Where(m => m.IsActive);
            ViewBag.Medicines = await medicines.CountAsync();
            ViewBag.Linked = await Db.MedicineLinks.CountAsync(l => medicines.Any(m => m.Id == l.MedicineId)
                && Db.MedicineReferenceItems.Any(i => i.Code == l.Code && i.CodeSystem == l.CodeSystem && i.MedicineReferenceSet.Status == MedicineReferenceSet.Active));
            return View(await Db.MedicineReferenceSets.AsNoTracking().OrderBy(s => s.Name).ThenByDescending(s => s.ImportedAt).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, string? q)
        {
            var set = await Db.MedicineReferenceSets.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (set == null) return NotFound();
            var term = q?.Trim().ToLowerInvariant() ?? "";
            ViewBag.Term = term;
            ViewBag.Items = await Db.MedicineReferenceItems.AsNoTracking().Where(i => i.MedicineReferenceSetId == id && (term == "" || i.Name.Contains(term) || i.Ingredients.Contains(term) || i.Classes.Contains(term) || i.Code == term)).OrderBy(i => i.Name).Take(100).ToListAsync();
            ViewBag.Facts = await Db.MedicineReferenceFacts.AsNoTracking().Where(f => f.MedicineReferenceSetId == id && (term == "" || f.SubjectA.Contains(term) || f.SubjectB.Contains(term))).OrderBy(f => f.FactType).ThenBy(f => f.SubjectA).Take(100).ToListAsync();
            return View(set);
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Pharmacist"), RequestSizeLimit(MedicineReferenceService.MaxBytes + 100_000), RequestFormLimits(MultipartBodyLengthLimit = MedicineReferenceService.MaxBytes + 100_000)]
        public Task<IActionResult> Import(IFormFile? file, bool licenceConfirmed) => Do(async () =>
        {
            if (file == null) throw new ClinicalException("Choose a file.");
            await using var stream = file.OpenReadStream();
            await _reference.ImportAsync(stream, licenceConfirmed);
        }, "The reference was imported. It has no effect until it is approved and put in use.");

        [HttpPost, Authorize(Roles = "Doctor,Pharmacist")]
        public Task<IActionResult> Approve(int id, string? authority, DateTime? reviewOn, string? note) => Do(() => _reference.ApproveAsync(id, authority, reviewOn, note), "Edition approved.");

        [HttpPost, Authorize(Roles = "Doctor,Pharmacist")]
        public Task<IActionResult> Activate(int id) => Do(() => _reference.ActivateAsync(id), "This edition is now in use.");

        [HttpPost, Authorize(Roles = "Doctor,Pharmacist")]
        public Task<IActionResult> Retire(int id, string? reason) => Do(() => _reference.RetireAsync(id, reason), "This edition is no longer in use.");

        /// <summary>The hospital's medicines and the reference entry a pharmacist has confirmed for each.</summary>
        [HttpGet]
        public async Task<IActionResult> Links(string? q, bool open = false)
        {
            var term = q?.Trim() ?? "";
            ViewBag.Term = term;
            ViewBag.Open = open;
            var links = await Db.MedicineLinks.AsNoTracking().ToDictionaryAsync(l => l.MedicineId);
            var codes = links.Values.Select(l => l.Code).Distinct().ToList();
            ViewBag.Links = links;
            ViewBag.Names = (await Db.MedicineReferenceItems.AsNoTracking().Where(i => i.MedicineReferenceSet.Status == MedicineReferenceSet.Active && codes.Contains(i.Code)).ToListAsync())
                .GroupBy(i => (i.CodeSystem + "|" + i.Code).ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First().Name);
            return View(await Db.Medicines.AsNoTracking().Where(m => m.IsActive && (term == "" || m.Name.Contains(term) || m.GenericName.Contains(term)) && (!open || !Db.MedicineLinks.Any(l => l.MedicineId == m.Id)))
                .OrderBy(m => m.Name).Take(200).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Search(string? q) => (q?.Trim().Length ?? 0) < 2 ? Json(Array.Empty<object>())
            : Json((await _reference.SearchAsync(q!.Trim().ToLowerInvariant())).Select(i => new { i.CodeSystem, i.Code, i.Name, ingredients = i.Ingredients.Replace("|", ", ") }));

        [HttpPost, Authorize(Roles = "Pharmacist")]
        public Task<IActionResult> Link(int medicineId, string? codeSystem, string? code) => Do(() => _reference.LinkAsync(medicineId, codeSystem, code), "Medicine linked.");

        [HttpPost, Authorize(Roles = "Pharmacist")]
        public Task<IActionResult> Unlink(int medicineId) => Do(() => _reference.UnlinkAsync(medicineId), "Link removed.");
    }
}
