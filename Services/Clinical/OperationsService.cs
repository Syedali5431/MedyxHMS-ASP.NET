using System.Globalization;
using System.Text.Json;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Rules of the operational extensions: bed reservations, theatre team, laboratory quality control and analyser
// import, imaging workflow with PACS lookup, claim progress, infection surveillance and specialist cases.
namespace MedyxHMS.Services.Clinical
{
    public sealed record ImportLine(int Line, string Accession, bool Ok, string Message);

    public class OperationsService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly ILabService _lab;
        private readonly IBillingService _billing;
        private readonly IHttpClientFactory _http;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public OperationsService(ClinicalStore store, ChartService chart, ILabService lab, IBillingService billing, IHttpClientFactory http)
        {
            _store = store;
            _chart = chart;
            _lab = lab;
            _billing = billing;
            _http = http;
            _db = store.Db;
        }

        // ── Beds ─────────────────────────────────────────────────
        public async Task ReserveBedAsync(int bedId, int patientId, DateTime until, string? reason)
        {
            if (!User.IsManager && !User.IsClinician) throw new ClinicalException("Only clinical staff and administrators can reserve a bed.");
            var bed = await _db.Beds.FirstOrDefaultAsync(b => b.Id == bedId && b.IsActive) ?? throw new ClinicalException("The bed was not found.");
            if (bed.Status != "Available") throw new ClinicalException($"Bed {bed.BedNumber} is not free (it is {bed.Status.ToLowerInvariant()}).");
            if (bed.RequiresAdminApproval && !User.IsManager) throw new ClinicalException("This bed needs an administrator's approval.");
            if (!await _db.Patients.AnyAsync(p => p.Id == patientId)) throw new ClinicalException("Choose the patient.");
            if (until <= DateTime.Now || until > DateTime.Now.AddDays(7)) throw new ClinicalException("A bed can be reserved for up to seven days.");
            if (await _db.BedReservations.AnyAsync(r => r.PatientId == patientId && r.Status == "Active")) throw new ClinicalException("This patient already has a reserved bed.");
            _db.BedReservations.Add(new BedReservation { BedId = bedId, PatientId = patientId, ReservedUntil = until, Reason = ClinicalStore.Required(reason, "A reason", 300), CreatedBy = User.Name });
            bed.Status = "Reserved";
            bed.LastUpdated = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("RESERVE", "Bed", bedId, $"Patient {patientId} until {until:yyyy-MM-dd HH:mm}");
        }

        public async Task EndReservationAsync(int id)
        {
            if (!User.IsManager && !User.IsClinician) throw new ClinicalException("Only clinical staff and administrators can do this.");
            var reservation = await _db.BedReservations.Include(r => r.Bed).FirstOrDefaultAsync(r => r.Id == id && r.Status == "Active") ?? throw new ClinicalException("The reservation is no longer active.");
            Release(reservation, "Cancelled");
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CANCEL", "BedReservation", id, "");
        }

        public async Task<int> ExpireReservationsAsync()
        {
            var now = DateTime.Now;
            var expired = await _db.BedReservations.Include(r => r.Bed).Where(r => r.Status == "Active" && r.ReservedUntil < now).ToListAsync();
            foreach (var reservation in expired) Release(reservation, "Expired");
            await _db.SaveChangesAsync();
            return expired.Count;
        }

        private static void Release(BedReservation reservation, string status)
        {
            reservation.Status = status;
            if (reservation.Bed.Status == "Reserved") { reservation.Bed.Status = "Available"; reservation.Bed.LastUpdated = DateTime.Now; }
        }

        // ── Theatre team ─────────────────────────────────────────
        public async Task AddTeamMemberAsync(int scheduleId, string? role, string? name)
        {
            if (!User.IsManager && !User.IsClinician) throw new ClinicalException("Only clinical staff can change the theatre team.");
            var schedule = await _db.OTSchedules.FirstOrDefaultAsync(s => s.Id == scheduleId) ?? throw new ClinicalException("The operation was not found.");
            if (schedule.Status is "Completed" or "Cancelled") throw new ClinicalException("The operation is closed.");
            _db.SurgicalTeamMembers.Add(new SurgicalTeamMember { OTScheduleId = scheduleId, TeamRole = ClinicalStore.OneOf(role, "Role", SurgicalTeamMember.Roles), Name = ClinicalStore.Required(name, "Name", 200) });
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "SurgicalTeam", scheduleId, $"{role}: {name}");
        }

        public async Task RemoveTeamMemberAsync(int id)
        {
            if (!User.IsManager && !User.IsClinician) throw new ClinicalException("Only clinical staff can change the theatre team.");
            var member = await _db.SurgicalTeamMembers.Include(m => m.OTSchedule).FirstOrDefaultAsync(m => m.Id == id) ?? throw new ClinicalException("The team member was not found.");
            if (member.OTSchedule.Status is "Completed" or "Cancelled") throw new ClinicalException("The operation is closed.");
            _db.SurgicalTeamMembers.Remove(member);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "SurgicalTeam", member.OTScheduleId, $"Removed {member.TeamRole}: {member.Name}");
        }

        // ── Laboratory quality control ───────────────────────────
        private void RequireLaboratory()
        {
            if (!User.IsInRole("LabTechnician") && !User.IsInRole("Pathologist") && !User.IsManager) throw new ClinicalException("Only laboratory staff can do this.");
        }

        public static string QcOutcome(decimal z) => Math.Abs(z) > 3 ? "Rejected" : Math.Abs(z) > 2 ? "Warning" : "In control";

        public async Task<string> AddQcRunAsync(LabQcRun input)
        {
            RequireLaboratory();
            if (!await _db.LabTests.AnyAsync(t => t.Id == input.LabTestId)) throw new ClinicalException("Choose the laboratory test.");
            if (input.StandardDeviation <= 0) throw new ClinicalException("The standard deviation must be more than zero.");
            var run = new LabQcRun
            {
                LabTestId = input.LabTestId, ControlLevel = ClinicalStore.Required(input.ControlLevel, "Control level", 40), LotNumber = ClinicalStore.Required(input.LotNumber, "Lot number", 60),
                TargetMean = input.TargetMean, StandardDeviation = input.StandardDeviation, MeasuredValue = input.MeasuredValue, Analyser = ClinicalStore.Cut(input.Analyser, 100),
                CorrectiveAction = ClinicalStore.Cut(input.CorrectiveAction, 1000), PerformedBy = User.Name
            };
            run.Outcome = QcOutcome(run.ZScore);
            if (run.Outcome == "Rejected" && run.CorrectiveAction.Length == 0) throw new ClinicalException($"This run is {run.ZScore} SD from the target and is rejected. Enter the corrective action.");
            _db.LabQcRuns.Add(run);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "LabQcRun", run.Id, $"Test {run.LabTestId}, {run.Outcome} ({run.ZScore} SD)");
            return run.Outcome;
        }

        /// <summary>
        /// Reads results exported by an analyser: one line per sample, "accession,value[,interpretation]". Imported values stay
        /// "In Progress" until laboratory staff check and complete them, so a wrong file never releases a result.
        /// </summary>
        public async Task<List<ImportLine>> ImportAnalyserAsync(string content)
        {
            RequireLaboratory();
            var report = new List<ImportLine>();
            var lines = content.Replace("\r", "").Split('\n');
            if (lines.Length > 2000) throw new ClinicalException("The file has more than 2000 lines. Split it.");
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || (i == 0 && line.StartsWith("accession", StringComparison.OrdinalIgnoreCase))) continue;
                var parts = line.Split(',');
                var accession = parts[0].Trim().Trim('"');
                void Add(bool ok, string message) => report.Add(new(i + 1, accession, ok, message));
                if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1])) { Add(false, "No value on this line."); continue; }
                var result = await _db.LabResults.FirstOrDefaultAsync(r => r.AccessionNumber == accession);
                if (result == null) { Add(false, "No sample with this accession number."); continue; }
                if (result.SampleStatus != "Received") { Add(false, $"The sample is not received (it is {result.SampleStatus.ToLowerInvariant()})."); continue; }
                if (result.SignedOffAt != null || result.Status is "Completed" or "Cancelled") { Add(false, $"The result is already {result.Status.ToLowerInvariant()}."); continue; }
                var qc = await _db.LabQcRuns.Where(q => q.LabTestId == result.LabTestId).OrderByDescending(q => q.RunAt).Select(q => q.Outcome).FirstOrDefaultAsync();
                if (qc == "Rejected") { Add(false, "The last quality control of this test was rejected. Repeat the control first."); continue; }
                await _lab.UpdateLabResultAsync(new LabResult
                {
                    Id = result.Id, ResultValue = ClinicalStore.Cut(parts[1].Trim('"', ' '), 500), Interpretation = parts.Length > 2 ? ClinicalStore.Cut(parts[2].Trim('"', ' '), 100) : result.Interpretation,
                    Status = "In Progress", Notes = result.Notes, PerformedBy = result.PerformedBy
                });
                Add(true, "Imported. Check and complete the result.");
            }
            await _store.AuditAsync("IMPORT", "LabResult", "analyser", $"{report.Count(r => r.Ok)} imported, {report.Count(r => !r.Ok)} not imported");
            return report;
        }

        // ── Imaging ──────────────────────────────────────────────
        private void RequireRadiology()
        {
            if (!User.IsInRole("Radiologist") && !User.IsManager && !User.IsInRole("Staff")) throw new ClinicalException("Only radiology staff can do this.");
        }

        private async Task<ImagingStudy> StudyAsync(int resultId)
        {
            var result = await _db.RadiologyResults.FirstOrDefaultAsync(r => r.Id == resultId) ?? throw new ClinicalException("The imaging order was not found.");
            var study = await _db.ImagingStudies.Include(s => s.RadiologyResult).FirstOrDefaultAsync(s => s.RadiologyResultId == resultId);
            if (study == null) _db.ImagingStudies.Add(study = new ImagingStudy { RadiologyResultId = resultId, RadiologyResult = result, HospitalId = result.HospitalId });
            study.UpdatedAt = DateTime.Now;
            study.UpdatedBy = User.Name;
            return study;
        }

        public async Task ScheduleImagingAsync(int resultId, DateTime at, string? room)
        {
            RequireRadiology();
            var study = await StudyAsync(resultId);
            if (study.RadiologyResult.Status is "Completed" or "Cancelled") throw new ClinicalException("This order is closed.");
            if (at < DateTime.Now.AddMinutes(-5)) throw new ClinicalException("Choose a time in the future.");
            var place = ClinicalStore.Required(room, "Room", 60);
            if (await _db.ImagingStudies.AnyAsync(s => s.RadiologyResultId != resultId && s.Room == place && s.ScheduledAt == at)) throw new ClinicalException($"{place} is already booked at this time.");
            study.ScheduledAt = at;
            study.Room = place;
            study.WorkflowStatus = "Scheduled";
            await _db.SaveChangesAsync();
            await _store.AuditAsync("SCHEDULE", "ImagingStudy", study.Id, $"{place}, {at:yyyy-MM-dd HH:mm}");
        }

        public async Task MoveImagingAsync(int resultId, string? step)
        {
            RequireRadiology();
            var study = await StudyAsync(resultId);
            var next = ClinicalStore.OneOf(step, "Step", "Arrived", "In progress", "Images acquired");
            if (study.AuthorisedAt != null) throw new ClinicalException("The report is authorised.");
            if (study.RadiologyResult.Status == "Cancelled") throw new ClinicalException("This order is cancelled.");
            if (Array.IndexOf(ImagingStudy.Steps, next) <= Array.IndexOf(ImagingStudy.Steps, study.WorkflowStatus)) throw new ClinicalException($"The examination is already at \"{study.WorkflowStatus}\".");
            study.WorkflowStatus = next;
            if (next == "In progress" && study.RadiologyResult.Status == "Ordered") study.RadiologyResult.Status = "In Progress";
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "ImagingStudy", study.Id, next);
        }

        /// <summary>Final authorisation of the report by a radiologist.</summary>
        public async Task AuthoriseReportAsync(int resultId)
        {
            if (!User.IsInRole("Radiologist")) throw new ClinicalException("Only a radiologist can authorise a report.");
            var study = await StudyAsync(resultId);
            if (study.RadiologyResult.Status != "Completed" || string.IsNullOrWhiteSpace(study.RadiologyResult.Findings)) throw new ClinicalException("Enter the findings and complete the report first.");
            if (study.AuthorisedAt != null) throw new ClinicalException("This report is already authorised.");
            study.WorkflowStatus = "Authorised";
            study.AuthorisedAt = DateTime.Now;
            study.AuthorisedBy = User.Name;
            study.RadiologyResult.VerifiedBy = User.Name;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("AUTHORISE", "ImagingStudy", study.Id, "");
        }

        /// <summary>Finds the study in the PACS by accession (order) number through DICOMweb, or saves the identifier typed in.</summary>
        public async Task<string> LinkStudyAsync(int resultId, string? typedUid)
        {
            RequireRadiology();
            var study = await StudyAsync(resultId);
            var uid = typedUid?.Trim() ?? "";
            if (uid.Length == 0)
            {
                if (!string.Equals(await _store.SettingAsync("Pacs:Enabled"), "true", StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("No PACS is connected. Type the Study Instance UID, or ask an administrator to connect the PACS.");
                var address = await _store.SettingAsync("Pacs:DicomWebUrl");
                if (!Uri.TryCreate(address.TrimEnd('/') + "/studies?AccessionNumber=" + Uri.EscapeDataString(study.RadiologyResult.OrderNumber) + "&limit=2", UriKind.Absolute, out var query) || query.Scheme is not ("https" or "http"))
                    throw new ClinicalException("The PACS address in the settings is not valid.");
                uid = await FindStudyAsync(query);
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(uid, @"^[0-9]+(\.[0-9]+)+$") || uid.Length > 64) throw new ClinicalException("This is not a valid Study Instance UID (numbers separated by dots).");
            study.StudyInstanceUid = uid;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("LINK", "ImagingStudy", study.Id, uid);
            return uid;
        }

        private async Task<string> FindStudyAsync(Uri query)
        {
            try
            {
                using var client = _http.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                using var request = new HttpRequestMessage(HttpMethod.Get, query);
                request.Headers.Accept.ParseAdd("application/dicom+json");
                using var response = await client.SendAsync(request);
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent) throw new ClinicalException("The PACS has no study for this order yet.");
                response.EnsureSuccessStatusCode();
                return ReadStudyUid(await response.Content.ReadAsStringAsync());
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                throw new ClinicalException("The PACS did not answer. Try again later or type the Study Instance UID.");
            }
        }

        /// <summary>Reads (0020,000D) from a QIDO-RS answer; exactly one study must match.</summary>
        public static string ReadStudyUid(string json)
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() == 0) throw new ClinicalException("The PACS has no study for this order yet.");
            if (document.RootElement.GetArrayLength() > 1) throw new ClinicalException("The PACS has more than one study for this order. Type the right Study Instance UID.");
            return document.RootElement[0].TryGetProperty("0020000D", out var tag) && tag.TryGetProperty("Value", out var value) && value.GetArrayLength() > 0
                ? value[0].GetString() ?? "" : throw new ClinicalException("The PACS answer contains no Study Instance UID.");
        }

        public async Task<string?> ViewerUrlAsync(string studyUid)
        {
            var template = await _store.SettingAsync("Pacs:ViewerUrlTemplate");
            if (studyUid.Length == 0 || !template.Contains("{StudyUid}")) return null;
            return Uri.TryCreate(template.Replace("{StudyUid}", Uri.EscapeDataString(studyUid)), UriKind.Absolute, out var url) && url.Scheme is "https" or "http" ? url.ToString() : null;
        }

        // ── Insurance claims ─────────────────────────────────────
        public static readonly Dictionary<string, string[]> ClaimSteps = new()
        {
            ["Pending"] = new[] { "Submitted", "Cancelled" },
            ["Submitted"] = new[] { "Under review", "Approved", "Rejected" },
            ["Under review"] = new[] { "Approved", "Rejected" },
            ["Rejected"] = new[] { "Submitted", "Cancelled" },
            ["Approved"] = new[] { "Settled" },
            ["Settled"] = Array.Empty<string>(),
            ["Cancelled"] = Array.Empty<string>(),
        };

        public async Task MoveClaimAsync(int id, string? status, decimal? amount, string? details)
        {
            var claim = await _db.TpaClaims.FirstOrDefaultAsync(c => c.Id == id) ?? throw new ClinicalException("The claim was not found.");
            var next = ClinicalStore.OneOf(status, "Status", ClaimSteps.Keys.ToArray());
            if (!ClaimSteps.GetValueOrDefault(claim.Status, Array.Empty<string>()).Contains(next)) throw new ClinicalException($"A claim that is {claim.Status.ToLowerInvariant()} cannot become {next.ToLowerInvariant()}.");
            var note = ClinicalStore.Cut(details, 1000);
            if (next is "Rejected" or "Cancelled") note = ClinicalStore.Required(details, "The reason", 1000);
            if (next == "Submitted" && claim.Status == "Rejected") note = ClinicalStore.Required(details, "What was corrected", 1000);
            if (next is "Approved" or "Settled")
            {
                var limit = next == "Approved" ? claim.ClaimedAmount : claim.ApprovedAmount ?? claim.ClaimedAmount;
                if (amount is null or <= 0 || amount > limit) throw new ClinicalException($"Enter an amount from 0.01 to {limit:N2}.");
                if (next == "Approved") claim.ApprovedAmount = amount;
                else { claim.SettledAmount = amount; claim.SettlementDate = DateTime.Now; }
            }
            claim.Status = next;
            _db.TpaClaimEvents.Add(new TpaClaimEvent { TpaClaimId = id, Status = next, Amount = next is "Approved" or "Settled" ? amount : null, Details = note, UserName = User.Name });
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "TpaClaim", id, $"{claim.ClaimNumber}: {next} {amount}");
        }

        // ── Infection surveillance ───────────────────────────────
        public async Task ReportInfectionAsync(InfectionCase input)
        {
            User.RequireClinician();
            await _chart.RequireAccessAsync(input.PatientId);
            if (input.DetectedOn.Date > DateTime.Today) throw new ClinicalException("The date cannot be in the future.");
            var infection = new InfectionCase
            {
                PatientId = input.PatientId, InfectionType = ClinicalStore.OneOf(input.InfectionType, "Infection type", InfectionCase.InfectionTypes), Organism = ClinicalStore.Cut(input.Organism, 200), DetectedOn = input.DetectedOn,
                Origin = ClinicalStore.OneOf(input.Origin, "Origin", "Hospital acquired", "Present on arrival", "Under investigation"), IsolationRequired = input.IsolationRequired, Notes = ClinicalStore.Cut(input.Notes, 2000), ReportedBy = User.Name
            };
            _db.InfectionCases.Add(infection);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "InfectionCase", infection.Id, infection.InfectionType);
            if (infection.IsolationRequired) await _store.NotifyCareTeamAsync(infection.PatientId, "Isolation needed", "A patient in your care needs isolation. Open Infection Surveillance to read it.", "Clinical", "InfectionCase", infection.Id);
        }

        public async Task UpdateInfectionAsync(int id, string? origin, string? organism, bool close)
        {
            User.RequireClinician();
            var infection = await _db.InfectionCases.FirstOrDefaultAsync(i => i.Id == id) ?? throw new ClinicalException("The case was not found.");
            if (infection.Status == "Closed") throw new ClinicalException("This case is closed.");
            infection.Origin = ClinicalStore.OneOf(origin, "Origin", "Hospital acquired", "Present on arrival", "Under investigation");
            infection.Organism = ClinicalStore.Cut(organism, 200);
            if (close)
            {
                if (infection.Origin == "Under investigation") throw new ClinicalException("Decide the origin before closing the case.");
                infection.Status = "Closed";
                infection.ClosedOn = DateTime.Now;
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "InfectionCase", id, $"{infection.Origin}, {infection.Status}");
        }

        // ── Specialist cases ─────────────────────────────────────
        public async Task<int> OpenCaseAsync(string? specialty, int patientId, int? doctorId, string? reason, DateTime? nextReview)
        {
            User.RequireClinician();
            var definition = SpecialtyCatalog.Find(specialty) ?? throw new ClinicalException("Choose a service.");
            await _chart.RequireAccessAsync(patientId);
            if (await _db.SpecialtyCases.AnyAsync(c => c.PatientId == patientId && c.Specialty == definition.Key && c.Status == "Active")) throw new ClinicalException($"This patient already has an active {definition.Name} case.");
            if (doctorId.HasValue && !await _db.Doctors.AnyAsync(d => d.Id == doctorId && d.IsActive)) throw new ClinicalException("Choose the lead clinician.");
            if (nextReview < DateTime.Today) throw new ClinicalException("The next review is in the past.");
            var item = new SpecialtyCase { Specialty = definition.Key, PatientId = patientId, DoctorId = doctorId, Reason = ClinicalStore.Required(reason, "Diagnosis or reason", 300), NextReviewOn = nextReview, CreatedBy = User.Name };
            await _store.AddNumberedAsync(item, "SPC", (c, n) => c.CaseNumber = n, c => c.Id);
            await _store.AuditAsync("CREATE", "SpecialtyCase", item.Id, $"{item.CaseNumber}: {definition.Name}, patient {patientId}");
            return item.Id;
        }

        private async Task<SpecialtyCase> CaseAsync(int id)
        {
            var item = await _db.SpecialtyCases.FirstOrDefaultAsync(c => c.Id == id) ?? throw new ClinicalException("The case was not found.");
            await _chart.RequireAccessAsync(item.PatientId);
            if (item.Status != "Active") throw new ClinicalException("This case is closed.");
            return item;
        }

        public async Task UpdateCaseAsync(int id, DateTime? nextReview, bool close, string? summary)
        {
            User.RequireClinician();
            var item = await CaseAsync(id);
            if (close)
            {
                User.RequireDoctor("close a case");
                item.CloseSummary = ClinicalStore.Required(summary, "A closing summary", 1000);
                item.Status = "Closed";
                item.ClosedOn = DateTime.Now;
                item.NextReviewOn = null;
            }
            else
            {
                if (nextReview < DateTime.Today) throw new ClinicalException("The next review is in the past.");
                item.NextReviewOn = nextReview;
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync(close ? "CLOSE" : "UPDATE", "SpecialtyCase", id, close ? item.CloseSummary : $"Next review {nextReview:yyyy-MM-dd}");
        }

        /// <summary>Adds a charge for the case to the patient's bills.</summary>
        public async Task ChargeCaseAsync(int id, string? description, decimal amount)
        {
            if (!User.IsClinician && !User.IsManager) throw new ClinicalException("You cannot add a charge.");
            var item = await CaseAsync(id);
            if (amount is <= 0 or > 10_000_000) throw new ClinicalException("Enter an amount above zero.");
            var text = ClinicalStore.Required(description, "What the charge is for", 200);
            var bill = await _billing.CreateBillAsync(new Bill
            {
                PatientId = item.PatientId, HospitalId = item.HospitalId, BillDate = DateTime.Now, DueDate = DateTime.Today.AddDays(7), TotalAmount = amount, BillType = "Specialist", CreatedBy = User.Name,
                Notes = $"Specialist case {item.CaseNumber}", BillItems = new List<BillItem> { new() { ItemName = text, ItemType = "Service", Quantity = 1, UnitPrice = amount, TotalPrice = amount, Description = item.CaseNumber } }
            });
            await _store.AuditAsync("CHARGE", "SpecialtyCase", id, $"{bill.BillNumber}: {text}, {amount.ToString(CultureInfo.InvariantCulture)}");
        }
    }
}
