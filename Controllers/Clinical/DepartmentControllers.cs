using MedyxHMS.Extensions;
using System.Text;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages that extend existing departments: bed reservations and history, theatre documents, laboratory quality
// control, imaging worklist, claim progress, infection surveillance and quality indicators.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ClinicalRoles.Emergency)]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Beds)]
    public class BedFlowController : ClinicalController
    {
        private readonly OperationsService _operations;
        public BedFlowController(OperationsService operations) => _operations = operations;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await _operations.ExpireReservationsAsync();
            ViewBag.Beds = await FreeBedsAsync();
            ViewBag.Events = await Db.BedEvents.AsNoTracking().Include(e => e.Bed).ThenInclude(b => b.Ward).OrderByDescending(e => e.OccurredAt).Take(100).ToListAsync();
            ViewBag.Wards = await Db.Wards.AsNoTracking().Include(w => w.Beds).Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            return View(await Db.BedReservations.AsNoTracking().Include(r => r.Bed).ThenInclude(b => b.Ward).Include(r => r.Patient).Where(r => r.Status == "Active").OrderBy(r => r.ReservedUntil).ToListAsync());
        }

        // ── Free beds of the coming days ──
        private BedForecastService Forecasts => HttpContext.RequestServices.GetRequiredService<BedForecastService>();

        [HttpGet]
        public async Task<IActionResult> Forecast(int days = 7)
        {
            ViewBag.Days = days = days is 14 or 28 ? days : 7;
            return View(await Forecasts.ForecastAsync(days));
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Expected(int admissionId, DateTime? expectedOn, string? waitsFor) => Do(() => Forecasts.SetExpectedAsync(admissionId, expectedOn, waitsFor), "The expected day was saved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Plan(PlannedAdmissionInput input) => Do(() => Forecasts.PlanAsync(input), "The admission is planned.", "/BedFlow/Forecast");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> ClosePlan(int id, bool arrived, string? reason) => Do(() => Forecasts.ClosePlanAsync(id, arrived, reason), arrived ? "Marked as arrived." : "The planned admission was cancelled.", "/BedFlow/Forecast");

        [HttpPost, Authorize(Roles = ClinicalRoles.Ward)]
        public Task<IActionResult> Reserve(int bedId, int patientId, DateTime until, string? reason) => Do(() => _operations.ReserveBedAsync(bedId, patientId, until, reason), "Bed reserved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Ward)]
        public Task<IActionResult> EndReservation(int id) => Do(() => _operations.EndReservationAsync(id), "Reservation cancelled. The bed is free.");
    }

    [Authorize(Roles = ClinicalRoles.Ward)]
    public class TheatreRecordsController : ClinicalController
    {
        private readonly OperationsService _operations;
        private readonly ChartService _chart;
        public TheatreRecordsController(OperationsService operations, ChartService chart)
        {
            _operations = operations;
            _chart = chart;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var from = DateTime.Today.AddDays(-7);
            var schedules = await Db.OTSchedules.AsNoTracking().Include(s => s.Patient).Where(s => s.ScheduledDate >= from && s.Status != "Cancelled").OrderBy(s => s.ScheduledDate).Take(200).ToListAsync();
            var ids = schedules.Select(s => (int?)s.Id).ToList();
            ViewBag.Forms = await Db.ClinicalFormEntries.AsNoTracking().Where(f => ids.Contains(f.OTScheduleId) && f.IsCurrent).Select(f => new { f.OTScheduleId, f.FormKey }).ToListAsync()
                .ContinueWith(t => t.Result.Select(f => (f.OTScheduleId!.Value, f.FormKey)).ToHashSet());
            return View(schedules);
        }

        [HttpGet]
        public async Task<IActionResult> Operation(int id)
        {
            var schedule = await Db.OTSchedules.AsNoTracking().Include(s => s.Patient).Include(s => s.Theatre).FirstOrDefaultAsync(s => s.Id == id);
            if (schedule == null) return NotFound();
            await _chart.RequireAccessAsync(schedule.PatientId);
            ViewBag.Team = await Db.SurgicalTeamMembers.AsNoTracking().Where(m => m.OTScheduleId == id).OrderBy(m => m.TeamRole).ToListAsync();
            ViewBag.Forms = await Db.ClinicalFormEntries.AsNoTracking().Where(f => f.OTScheduleId == id && f.IsCurrent).OrderByDescending(f => f.WrittenAt).ToListAsync();
            ViewBag.Consents = await Db.PatientConsents.AsNoTracking().Where(c => c.PatientId == schedule.PatientId && c.ConsentType == "Surgery / procedure").OrderByDescending(c => c.RecordedAt).Take(5).ToListAsync();
            return View(schedule);
        }

        [HttpPost]
        public Task<IActionResult> AddMember(int scheduleId, string? teamRole, string? name) => Do(() => _operations.AddTeamMemberAsync(scheduleId, teamRole, name), "Team member added.");

        [HttpPost]
        public Task<IActionResult> RemoveMember(int id) => Do(() => _operations.RemoveTeamMemberAsync(id), "Team member removed.");
    }

    [Authorize(Roles = "SuperAdmin,Admin,LabTechnician,Pathologist")]
    public class LabQualityController : ClinicalController
    {
        private readonly OperationsService _operations;
        public LabQualityController(OperationsService operations) => _operations = operations;

        private async Task<IActionResult> PageAsync(List<ImportLine>? import = null)
        {
            ViewBag.Tests = await Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            ViewBag.Import = import;
            return View("Index", await Db.LabQcRuns.AsNoTracking().Include(r => r.LabTest).OrderByDescending(r => r.RunAt).Take(200).ToListAsync());
        }

        [HttpGet]
        public Task<IActionResult> Index() => PageAsync();

        [HttpPost]
        public async Task<IActionResult> AddRun([Bind("LabTestId,ControlLevel,LotNumber,TargetMean,StandardDeviation,MeasuredValue,Analyser,CorrectiveAction")] LabQcRun run)
        {
            var outcome = await _operations.AddQcRunAsync(run);
            TempData[outcome == "In control" ? "SuccessMessage" : "WarningMessage"] = $"Control run saved: {outcome.ToLowerInvariant()}.";
            return Back();
        }

        [HttpPost, RequestSizeLimit(1_000_000)]
        public async Task<IActionResult> Import(IFormFile? file)
        {
            if (file == null || file.Length == 0) throw new ClinicalException("Choose the analyser's CSV file.");
            if (file.Length > 1_000_000 || !file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("Only CSV files up to 1 MB can be imported.");
            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
            return await PageAsync(await _operations.ImportAnalyserAsync(await reader.ReadToEndAsync()));
        }
    }

    [Authorize(Roles = "SuperAdmin,Admin,Staff,Doctor,Radiologist")]
    public class ImagingController : ClinicalController
    {
        private readonly OperationsService _operations;
        private readonly ChartService _chart;
        public ImagingController(OperationsService operations, ChartService chart)
        {
            _operations = operations;
            _chart = chart;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string show = "open")
        {
            var query = Db.RadiologyResults.AsNoTracking().Include(r => r.Patient).Include(r => r.RadiologyTest).Where(r => r.Status != "Cancelled");
            var studies = await Db.ImagingStudies.AsNoTracking().ToDictionaryAsync(s => s.RadiologyResultId);
            var results = await query.OrderByDescending(r => r.OrderDate).Take(300).ToListAsync();
            ViewBag.Studies = studies;
            ViewBag.Show = show;
            return View(show == "all" ? results : results.Where(r => !studies.TryGetValue(r.Id, out var s) || s.AuthorisedAt == null).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Study(int id)
        {
            var result = await Db.RadiologyResults.AsNoTracking().Include(r => r.Patient).Include(r => r.RadiologyTest).FirstOrDefaultAsync(r => r.Id == id);
            if (result == null) return NotFound();
            await _chart.RequireAccessAsync(result.PatientId);
            var study = await Db.ImagingStudies.AsNoTracking().FirstOrDefaultAsync(s => s.RadiologyResultId == id) ?? new ImagingStudy { RadiologyResultId = id };
            ViewBag.Study = study;
            ViewBag.ViewerUrl = await _operations.ViewerUrlAsync(study.StudyInstanceUid);
            ViewBag.ShowSeries = study.StudyInstanceUid.Length > 0 && await HttpContext.RequestServices.GetRequiredService<Services.Integration.PacsService>().IsOnAsync();
            return View(result);
        }

        private async Task<string?> LinkedStudyAsync(int id)
        {
            var result = await Db.RadiologyResults.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (result == null) return null;
            await _chart.RequireAccessAsync(result.PatientId);
            var uid = await Db.ImagingStudies.AsNoTracking().Where(s => s.RadiologyResultId == id).Select(s => s.StudyInstanceUid).FirstOrDefaultAsync();
            return string.IsNullOrEmpty(uid) ? null : uid;
        }

        /// <summary>The series of the linked study. Loaded after the page, so that a slow PACS does not hold it up.</summary>
        [HttpGet]
        public async Task<IActionResult> Series(int id, [FromServices] Services.Integration.PacsService pacs)
        {
            if (await LinkedStudyAsync(id) is not { } uid) return NotFound();
            try { return PartialView("_Series", (id, await pacs.SeriesAsync(uid), "")); }
            catch (ClinicalException ex) { return PartialView("_Series", (id, new List<Services.Integration.PacsSeries>(), ex.Message)); }
        }

        [HttpGet]
        public async Task<IActionResult> Preview(int id, string? series, [FromServices] Services.Integration.PacsService pacs)
        {
            if (!Services.Integration.PacsService.IsUid(series) || await LinkedStudyAsync(id) is not { } uid) return NotFound();
            try { return await pacs.PreviewAsync(uid, series!) is { } picture ? File(picture.Content, picture.Type) : NotFound(); }
            catch (ClinicalException) { return NotFound(); }
        }

        [HttpPost]
        public Task<IActionResult> Schedule(int id, DateTime at, string? room) => Do(() => _operations.ScheduleImagingAsync(id, at, room), "Examination scheduled.");

        [HttpPost]
        public Task<IActionResult> Move(int id, string? step) => Do(() => _operations.MoveImagingAsync(id, step), "Progress saved.");

        [HttpPost, Authorize(Roles = "Radiologist")]
        public Task<IActionResult> Authorise(int id) => Do(() => _operations.AuthoriseReportAsync(id), "Report authorised.");

        [HttpPost]
        public Task<IActionResult> Link(int id, string? studyUid) => Do(() => _operations.LinkStudyAsync(id, studyUid), "Images linked.");
    }

    [Authorize(Roles = "SuperAdmin,Admin,Accountant,Staff,Receptionist")]
    public class ClaimsController : ClinicalController
    {
        private readonly OperationsService _operations;
        private readonly ClaimExchangeService _exchange;
        public ClaimsController(OperationsService operations, ClaimExchangeService exchange) => (_operations, _exchange) = (operations, exchange);

        // ── Files for insurers ───────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Exchange(int? providerId)
        {
            ViewBag.Providers = await Db.TpaProviders.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
            ViewBag.ProviderId = providerId;
            var profile = providerId == null ? null : await Db.ClaimProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.TpaProviderId == providerId);
            ViewBag.Profile = profile;
            var ready = new List<(TpaClaim, List<string>)>();
            if (profile != null) foreach (var c in await _exchange.ReadyAsync(providerId!.Value)) ready.Add((c, await _exchange.ProblemsAsync(c, profile)));
            ViewBag.Ready = ready;
            ViewBag.Responses = await Db.ClaimResponses.AsNoTracking().Include(r => r.TpaProvider).Where(r => providerId == null || r.TpaProviderId == providerId).OrderByDescending(r => r.Id).Take(20).ToListAsync();
            ViewBag.Questions = await _exchange.OpenQuestionsAsync();
            return View(await Db.ClaimBatches.AsNoTracking().Include(b => b.TpaProvider).Include(b => b.Lines).Where(b => providerId == null || b.TpaProviderId == providerId).OrderByDescending(b => b.Id).Take(50).ToListAsync());
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public Task<IActionResult> SaveProfile([Bind("TpaProviderId,Format,Separator,DateFormat,Layout,ResponseLayout,StatusWords")] ClaimProfile profile) => Do(() => _exchange.SaveProfileAsync(profile), "The layout was saved.");

        [HttpPost]
        public Task<IActionResult> CreateBatch(int providerId, int[]? claimIds) => Do(() => _exchange.CreateBatchAsync(providerId, claimIds, (claimIds ?? Array.Empty<int>()).Distinct().ToDictionary(i => i, i => (string?)Request.Form["correction_" + i].ToString())), "The file was made. Download it, send it to the insurer, then mark it as sent.");

        [HttpGet]
        public async Task<IActionResult> Download(int id)
        {
            var batch = await Db.ClaimBatches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
            if (batch == null) return NotFound();
            await HttpContext.RequestServices.GetRequiredService<ClinicalStore>().AuditAsync("DOWNLOAD", "ClaimBatch", id, batch.BatchNumber);
            return File(System.Text.Encoding.UTF8.GetBytes(batch.Content), "application/octet-stream", $"{batch.BatchNumber}.{ClaimExchangeService.Formats.First(f => f.Name == batch.Format).Extension}");
        }

        [HttpPost]
        public Task<IActionResult> MoveBatch(int id, string? step, string? note) => Do(() => _exchange.MoveBatchAsync(id, step, note), "Saved.");

        [HttpPost, RequestSizeLimit(3_000_000)]
        public async Task<IActionResult> Import(int providerId, IFormFile? file)
        {
            if (file == null || file.Length == 0) throw new ClinicalException("Choose the file of the insurer.");
            if (file.Length > 2_500_000) throw new ClinicalException("The file is too large.");
            using var reader = new StreamReader(file.OpenReadStream());
            var response = await _exchange.ImportAsync(providerId, Path.GetFileName(file.FileName), await reader.ReadToEndAsync());
            TempData[response.Problems.Length == 0 ? "SuccessMessage" : "WarningMessage"] = $"{response.Applied} of {response.Lines} lines were taken over.{(response.Problems.Length == 0 ? "" : " The others are listed under Answers.")}";
            return Back();
        }

        [HttpPost]
        public Task<IActionResult> RecordOnBill(int id) => Do(() => _exchange.RecordOnBillAsync(id), "The settlement is on the bill.");

        [HttpGet]
        public async Task<IActionResult> Index(string? status)
        {
            ViewBag.Status = status;
            var claims = await Db.TpaClaims.AsNoTracking().Include(c => c.TpaProvider).Include(c => c.Patient).OrderByDescending(c => c.ClaimDate).Take(500).ToListAsync();
            ViewBag.All = claims;
            return View(string.IsNullOrEmpty(status) ? claims : claims.Where(c => c.Status == status).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var claim = await Db.TpaClaims.AsNoTracking().Include(c => c.TpaProvider).Include(c => c.Patient).Include(c => c.Bill!).ThenInclude(b => b.BillItems).FirstOrDefaultAsync(c => c.Id == id);
            if (claim == null) return NotFound();
            ViewBag.Events = await Db.TpaClaimEvents.AsNoTracking().Where(e => e.TpaClaimId == id).OrderByDescending(e => e.OccurredAt).ToListAsync();
            return View(claim);
        }

        [HttpPost]
        public Task<IActionResult> Move(int id, string? status, decimal? amount, string? details) => Do(() => _operations.MoveClaimAsync(id, status, amount, details), "Claim updated.");
    }

    [Authorize(Roles = ClinicalRoles.Ward + ",Pathologist,LabTechnician")]
    public class InfectionControlController : ClinicalController
    {
        private readonly OperationsService _operations;
        public InfectionControlController(OperationsService operations) => _operations = operations;

        [HttpGet]
        public async Task<IActionResult> Index([FromServices] MicrobiologyService micro)
        {
            var waiting = await micro.WaitingForDecisionAsync();
            var patients = waiting.Select(i => i.CultureReport.LabResult.PatientId).ToHashSet();
            ViewBag.Waiting = waiting;
            ViewBag.OpenCases = (await Db.InfectionCases.AsNoTracking().Where(c => c.Status == "Open" && patients.Contains(c.PatientId)).ToListAsync()).ToLookup(c => c.PatientId);
            return View(await Db.InfectionCases.AsNoTracking().Include(i => i.Patient).OrderBy(i => i.Status == "Open" ? 0 : 1).ThenByDescending(i => i.DetectedOn).Take(300).ToListAsync());
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Report([Bind("PatientId,InfectionType,Organism,DetectedOn,Origin,IsolationRequired,Notes")] InfectionCase infection) => Do(() => _operations.ReportInfectionAsync(infection), "Infection reported.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Update(int id, string? origin, string? organism, bool close) => Do(() => _operations.UpdateInfectionAsync(id, origin, organism, close), close ? "Case closed." : "Case updated.");

        /// <summary>Indicators calculated from the records of a period. Every figure shows the counts behind it.</summary>
        [HttpGet, Authorize(Roles = AppRoles.Managers + ",Doctor")]
        public async Task<IActionResult> Indicators(DateTime? from, DateTime? to)
        {
            // Without dates the figures cover everything on record; the bed days then count from the first admission.
            var start = (from ?? DateRange.First).Date;
            var end = (to ?? DateTime.Today).Date.AddDays(1);
            if (end <= start) throw new ClinicalException("The end date is before the start date.");
            var now = DateTime.Now < end ? DateTime.Now : end;
            var stays = await Db.IPDAdmissions.AsNoTracking().Where(a => a.AdmissionDate < end && (a.DischargeDate == null || a.DischargeDate >= start)).Select(a => new { a.AdmissionDate, a.DischargeDate, a.Status }).ToListAsync();
            var days = stays.Where(s => s.Status == "Admitted" || s.DischargeDate != null).Sum(s => Math.Max(0, ((s.DischargeDate ?? now) < now ? s.DischargeDate ?? now : now).Subtract(s.AdmissionDate > start ? s.AdmissionDate : start).TotalDays));
            var discharged = stays.Where(s => s.DischargeDate >= start && s.DischargeDate < end).ToList();
            var beds = await Db.Beds.CountAsync(b => b.IsActive);
            var infections = await Db.InfectionCases.CountAsync(i => i.Origin == "Hospital acquired" && i.DetectedOn >= start && i.DetectedOn < end);
            var doses = await Db.MedicationAdministrations.AsNoTracking().Where(a => a.ScheduledAt >= start && a.ScheduledAt < end).GroupBy(a => a.Outcome).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            var critical = await Db.ResultReviews.AsNoTracking().Where(r => r.IsCritical && r.CreatedAt >= start && r.CreatedAt < end).Select(r => new { r.CreatedAt, r.AcknowledgedAt }).ToListAsync();
            var emergency = await Db.EmergencyVisits.AsNoTracking().Include(v => v.TriageCategory).Where(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.TriageCategoryId != null && v.SeenAt != null).ToListAsync();
            var left = await Db.EmergencyVisits.CountAsync(v => v.ArrivedAt >= start && v.ArrivedAt < end && v.Status == EmergencyVisit.LeftBeforeTreatment);
            var arrivals = await Db.EmergencyVisits.CountAsync(v => v.ArrivedAt >= start && v.ArrivedAt < end);
            var total = doses.Sum(d => d.Count);
            var missed = doses.Where(d => d.Key == "Missed").Sum(d => d.Count);
            var answered = critical.Where(c => c.AcknowledgedAt != null).Select(c => (c.AcknowledgedAt!.Value - c.CreatedAt).TotalMinutes).OrderBy(m => m).ToList();
            var bedStart = from?.Date ?? (stays.Count > 0 ? stays.Min(s => s.AdmissionDate).Date : now);
            var bedDays = beds * (now - bedStart).TotalDays;

            static string Percent(double part, double whole) => whole <= 0 ? "–" : $"{part / whole * 100:0.#} %";
            ViewBag.From = from;
            ViewBag.To = to;
            ViewBag.Incidents = await Db.QualityIncidents.AsNoTracking().Where(i => i.OccurredAt >= start && i.OccurredAt < end).GroupBy(i => i.Severity).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            return View(new List<(string Name, string Value, string Basis)>
            {
                ("Bed occupancy", Percent(days, bedDays), $"{days:0} patient days of {bedDays:0} bed days ({beds} active beds)"),
                ("Average length of stay", discharged.Count == 0 ? "–" : $"{discharged.Average(s => (s.DischargeDate!.Value - s.AdmissionDate).TotalDays):0.0} days", $"{discharged.Count} discharges"),
                ("Hospital-acquired infections", days <= 0 ? "–" : $"{infections / days * 1000:0.0} per 1000 patient days", $"{infections} cases in {days:0} patient days"),
                ("Missed doses", Percent(missed, total), $"{missed} of {total} charted scheduled doses"),
                ("Critical results answered", critical.Count == 0 ? "–" : $"{(answered.Count == 0 ? "none" : $"median {answered[answered.Count / 2]:0} min")}", $"{answered.Count} of {critical.Count} critical results answered"),
                ("Emergency patients seen in time", Percent(emergency.Count(v => v.SeenAt <= v.SeenDueAt), emergency.Count), $"{emergency.Count(v => v.SeenAt <= v.SeenDueAt)} of {emergency.Count} triaged and seen"),
                ("Left before treatment", Percent(left, arrivals), $"{left} of {arrivals} emergency arrivals"),
            });
        }
    }
}
