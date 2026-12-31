using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;

// Purpose: Cultures: the laboratory enters growth, organisms and the table of antibiotics and gives out preliminary and final
// reports; every report given out stays as it was. Infection control is told about the organisms the hospital has listed, and
// the doctor about a current medicine to which an organism is resistant. The resistance overview counts final cultures.
namespace MedyxHMS.Services.Clinical
{
    public sealed record ReleasedLine(int AntibioticId, string Antibiotic, string Group, string Result, string Mic, bool Withheld);
    public sealed record ReleasedIsolate(int IsolateId, int Number, int OrganismId, string Organism, string Quantity, string Meaning, string Comment, List<ReleasedLine> Lines);
    /// <summary>A culture report as it was given out.</summary>
    public sealed record ReleasedCulture(string Site, string Microscopy, string Growth, string Comment, string Standard, string MeaningOfI, List<ReleasedIsolate> Isolates);

    /// <summary>One line of the table of antibiotics as it was typed.</summary>
    public class SensitivityInput
    {
        public int AntibioticId { get; set; }
        public string? Result { get; set; }
        public string? Mic { get; set; }
        public bool Withheld { get; set; }
    }

    public class IsolateInput
    {
        public int Id { get; set; }
        public int MicroOrganismId { get; set; }
        public string? Quantity { get; set; }
        public string? Meaning { get; set; }
        public string? Comment { get; set; }
        public List<SensitivityInput> Lines { get; set; } = new();
    }

    /// <summary>One organism and one antibiotic in the overview of a period.</summary>
    public sealed record ResistanceLine(string Organism, int Isolates, string Group, string Antibiotic, int Sensitive, int Intermediate, int Resistant)
    {
        public int Tested => Sensitive + Intermediate + Resistant;
        public int PercentSensitive => (int)Math.Round(100.0 * Sensitive / Tested, MidpointRounding.AwayFromZero);
    }

    public sealed record ResistanceOverview(int Cultures, int WithGrowth, int Isolates, int Repeats, int Contaminations, List<ResistanceLine> Lines, List<(string Name, int Count)> Alerts, int SmallNumber);

    public class MicrobiologyService
    {
        public const string Readers = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist";
        public const string Laboratory = "LabTechnician,Pathologist";
        public const string Workers = "SuperAdmin,Admin,LabTechnician,Pathologist";
        public const string Overview = "SuperAdmin,Admin,Doctor,Pharmacist,LabTechnician,Pathologist";
        public const string Linkers = "Pharmacist,Pathologist";
        public const string Approvers = "Pathologist,Doctor";
        public const string StandardKey = "Microbiology:Standard", MeaningKey = "Microbiology:MeaningOfI";
        public static readonly string[] MeaningsOfI = { "Intermediate", "Susceptible, increased exposure" };
        private static readonly Regex MicText = new(@"^(<=|>=|<|>|≤|≥)?\s*\d{1,4}([.,]\d{1,4})?(\s*/\s*\d{1,4}([.,]\d{1,4})?)?$", RegexOptions.Compiled);

        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly OperationsService _operations;
        private readonly LabTraceabilityService _trace;
        private ApplicationDbContext Db => _store.Db;
        private ClinicalUser User => _store.User;

        public MicrobiologyService(ClinicalStore store, ChartService chart, DecisionSupportService support, OperationsService operations, LabTraceabilityService trace)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _operations = operations;
            _trace = trace;
        }

        // ── Which samples ────────────────────────────────────────
        /// <summary>A test whose result can be a culture. Other tests of the category can still have a typed result.</summary>
        public static bool IsCulture(LabTest? test) => test != null && (test.Category.Contains("micro", StringComparison.OrdinalIgnoreCase) || test.TestName.Contains("culture", StringComparison.OrdinalIgnoreCase));

        public static IQueryable<LabResult> Cultures(IQueryable<LabResult> results) =>
            results.Where(r => r.LabTest.Category.ToLower().Contains("micro") || r.LabTest.TestName.ToLower().Contains("culture"));

        private bool IsLab => User.IsInRole("LabTechnician") || User.IsInRole("Pathologist");
        private void RequireLab() { if (!IsLab) throw new ClinicalException("Only the laboratory can do this."); }

        private Task<CultureReport?> FindAsync(int labResultId) => Db.CultureReports.Include(c => c.Isolates).ThenInclude(i => i.MicroOrganism)
            .Include(c => c.Isolates).ThenInclude(i => i.Sensitivities).ThenInclude(s => s.Antibiotic).Include(c => c.Releases).FirstOrDefaultAsync(c => c.LabResultId == labResultId);

        private async Task<LabResult> SampleAsync(int labResultId) => await Db.LabResults.Include(r => r.LabTest).Include(r => r.Patient).FirstOrDefaultAsync(r => r.Id == labResultId)
            ?? throw new ClinicalException("The sample was not found.");

        /// <summary>The sample with its culture, for the page of the laboratory. The culture is null before the first entry.</summary>
        public async Task<(LabResult Sample, CultureReport? Culture)> OpenAsync(int labResultId) => (await SampleAsync(labResultId), await FindAsync(labResultId));

        /// <summary>Why nothing can be entered now; null when the laboratory can work.</summary>
        public static string? Locked(LabResult sample, CultureReport? culture) =>
            !IsCulture(sample.LabTest) && culture == null ? "This test is not a culture. Its category must be Microbiology."
            : sample.SignedOffAt != null ? "This result is signed and locked. A pathologist must take back the signature first, with a reason."
            : sample.Status == "Cancelled" ? "This order was cancelled."
            : sample.SampleStatus != "Received" ? $"The sample must be received in the laboratory first. It is: {sample.SampleStatus.ToLowerInvariant()}."
            : culture?.Stage == CultureReport.Final ? "The final report was given out. Open it again for a correction."
            : culture == null && sample.Status == "Completed" ? "This result is already completed as text. Set its status back to In Progress first."
            : null;

        /// <summary>Opens the culture for a change. "seen" is the version the person had on the screen.</summary>
        private async Task<(LabResult Sample, CultureReport Culture)> ForChangeAsync(int labResultId, long seen)
        {
            RequireLab();
            var (sample, culture) = await OpenAsync(labResultId);
            if (Locked(sample, culture) is { } why) throw new ClinicalException(why);
            if ((culture?.ChangedAt.Ticks ?? 0) != seen) throw new ClinicalException("Another person changed this culture in the meantime. Nothing was saved. Open it again and make your change once more.");
            return (sample, culture ?? new CultureReport { LabResultId = sample.Id, HospitalId = sample.HospitalId });
        }

        /// <summary>Called when every check has passed, so that a refused entry leaves nothing behind.</summary>
        private void Touch(LabResult sample, CultureReport culture)
        {
            if (culture.Id == 0)
            {
                Db.CultureReports.Add(culture);
                _trace.AddEvent(sample, "Culture started");
                if (sample.Status == "Ordered") sample.Status = "In Progress";
            }
            culture.ChangedBy = User.Name;
            culture.ChangedAt = DateTime.Now;
        }

        // ── Entry ────────────────────────────────────────────────
        public async Task SaveAsync(int labResultId, long seen, string? growth, string? site, string? microscopy, string? comment)
        {
            var (sample, culture) = await ForChangeAsync(labResultId, seen);
            var result = string.IsNullOrWhiteSpace(growth) ? CultureReport.NotRead : ClinicalStore.OneOf(growth, "Growth", CultureReport.Growths);
            if (result != CultureReport.Growth && culture.Isolates.Count > 0) throw new ClinicalException("Organisms are entered. Remove them first, or choose \"Growth\".");
            (string place, string seenDirectly, string note) = (ClinicalStore.Optional(site, "Site", 200), ClinicalStore.Optional(microscopy, "Microscopy", 2000), ClinicalStore.Optional(comment, "Comment", 2000));
            Touch(sample, culture);
            (culture.GrowthResult, culture.Site, culture.Microscopy, culture.Comment) = (result, place, seenDirectly, note);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "CultureReport", culture.Id, $"{sample.AccessionNumber}: {(result == "" ? "not read yet" : result)}");
        }

        public async Task SaveIsolateAsync(int labResultId, long seen, IsolateInput input)
        {
            var (sample, culture) = await ForChangeAsync(labResultId, seen);
            var isolate = input.Id == 0 ? null : culture.Isolates.FirstOrDefault(i => i.Id == input.Id) ?? throw new ClinicalException("The organism was not found in this culture.");
            var organism = await Db.MicroOrganisms.FirstOrDefaultAsync(o => o.Id == input.MicroOrganismId) ?? throw new ClinicalException("Choose the organism from the list.");
            if (!organism.IsActive && isolate?.MicroOrganismId != organism.Id) throw new ClinicalException($"{organism.Name} is switched off in the list.");
            var meaning = ClinicalStore.OneOf(input.Meaning, "Meaning", CultureIsolate.Meanings);
            var (quantity, note) = (ClinicalStore.Optional(input.Quantity, "Amount", 100), ClinicalStore.Optional(input.Comment, "Comment", 1000));

            var typed = input.Lines.Where(l => !string.IsNullOrWhiteSpace(l.Result) || !string.IsNullOrWhiteSpace(l.Mic) || l.Withheld).ToList();
            if (typed.GroupBy(l => l.AntibioticId).Any(g => g.Count() > 1)) throw new ClinicalException("An antibiotic is entered twice.");
            var ids = typed.Select(l => l.AntibioticId).ToList();
            var known = await Db.Antibiotics.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id);
            var lines = new List<(Antibiotic Drug, string Result, string Mic, bool Withheld)>();
            foreach (var l in typed)
            {
                if (!known.TryGetValue(l.AntibioticId, out var drug)) throw new ClinicalException("Choose the antibiotics from the list.");
                if (!drug.IsActive && isolate?.Sensitivities.Any(s => s.AntibioticId == drug.Id) != true) throw new ClinicalException($"{drug.Name} is switched off in the list.");
                if (string.IsNullOrWhiteSpace(l.Result)) throw new ClinicalException($"{drug.Name}: choose sensitive, intermediate or resistant, or empty the line.");
                var result = ClinicalStore.OneOf(l.Result, drug.Name, CultureSensitivity.Sensitive, CultureSensitivity.Intermediate, CultureSensitivity.Resistant);
                var mic = ClinicalStore.Optional(l.Mic, $"{drug.Name}: MIC", 20);
                if (mic != "" && !MicText.IsMatch(mic)) throw new ClinicalException($"{drug.Name}: \"{mic}\" is not a concentration. Write for example 0.5, <=2 or 4/2.");
                // A withheld "resistant" could hide that a medicine given now does not work.
                if (l.Withheld && result == CultureSensitivity.Resistant) throw new ClinicalException($"{drug.Name} is resistant. That must be on the report.");
                lines.Add((drug, result, mic, l.Withheld));
            }

            Touch(sample, culture);
            if (isolate == null)
            {
                isolate = new CultureIsolate { Number = culture.Isolates.Select(i => i.Number).DefaultIfEmpty().Max() + 1 };
                culture.Isolates.Add(isolate);
            }
            culture.GrowthResult = CultureReport.Growth;
            isolate.MicroOrganism = organism;
            isolate.MicroOrganismId = organism.Id;
            isolate.Meaning = meaning;
            isolate.Quantity = quantity;
            isolate.Comment = note;
            foreach (var old in isolate.Sensitivities.Where(s => lines.All(l => l.Drug.Id != s.AntibioticId)).ToList())
            {
                isolate.Sensitivities.Remove(old);
                Db.CultureSensitivities.Remove(old);
            }
            foreach (var (drug, result, mic, withheld) in lines)
            {
                var row = isolate.Sensitivities.FirstOrDefault(s => s.AntibioticId == drug.Id);
                if (row == null) isolate.Sensitivities.Add(row = new CultureSensitivity { AntibioticId = drug.Id, Antibiotic = drug });
                row.Result = result;
                row.Mic = mic;
                row.IsWithheld = withheld;
            }
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "CultureReport", culture.Id, ClinicalStore.Cut($"{sample.AccessionNumber}: {organism.Name}, {string.Join(", ", lines.Select(l => $"{l.Drug.Name} {l.Result} {l.Mic}".Trim()))}", 1000));
        }

        public async Task RemoveIsolateAsync(int labResultId, long seen, int isolateId)
        {
            var (sample, culture) = await ForChangeAsync(labResultId, seen);
            var isolate = culture.Isolates.FirstOrDefault(i => i.Id == isolateId) ?? throw new ClinicalException("The organism was not found in this culture.");
            if (isolate.InfectionCaseId != null) throw new ClinicalException("Infection control has a case for this organism. Correct its entry instead of removing it.");
            Touch(sample, culture);
            Db.CultureSensitivities.RemoveRange(isolate.Sensitivities);
            Db.CultureIsolates.Remove(isolate);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "CultureReport", culture.Id, $"{sample.AccessionNumber}: {isolate.MicroOrganism.Name} removed");
        }

        // ── Reports ──────────────────────────────────────────────
        public static string ResultName(string result, string meaningOfI) => result switch { "S" => "Sensitive", "R" => "Resistant", _ => meaningOfI };

        /// <summary>The report in words, for lists, the patient, printed summaries and other programs.</summary>
        public static string Summarise(ReleasedCulture c, bool preliminary, int corrected)
        {
            var text = new StringBuilder(preliminary ? "Preliminary: " : corrected > 0 ? $"Corrected report {corrected}: " : "");
            if (c.Growth == CultureReport.Growth)
            {
                if (c.Isolates.Count == 0) text.Append("growth, organism not named yet");
                text.Append(string.Join("; ", c.Isolates.Select(i =>
                {
                    var parts = new[] { "S", "I", "R" }.Select(r => (r, Names: string.Join(", ", i.Lines.Where(l => l.Result == r && !l.Withheld).Select(l => l.Antibiotic)))).Where(p => p.Names != "")
                        .Select(p => $"{ResultName(p.r, c.MeaningOfI).ToLowerInvariant()}: {p.Names}").ToList();
                    return i.Organism + (i.Quantity == "" ? "" : $", {i.Quantity}") + (i.Meaning == CultureIsolate.Contamination ? ", colonisation or contamination" : "") + (parts.Count == 0 ? "" : $" ({string.Join("; ", parts)})");
                })));
            }
            else text.Append(c.Growth == "" ? "culture running" : preliminary && c.Growth == CultureReport.NoGrowth ? "no growth so far" : c.Growth == CultureReport.Mixed ? "Mixed growth, no single organism" : c.Growth);
            text[0] = char.ToUpperInvariant(text[0]);
            return text.ToString();
        }

        /// <summary>Gives out the report as it stands now. The final one completes the result; the pathologist signs it afterwards.</summary>
        public async Task ReleaseAsync(int labResultId, long seen, bool final)
        {
            var (sample, culture) = await ForChangeAsync(labResultId, seen);
            if (culture.Id == 0) throw new ClinicalException("Nothing is entered yet.");
            if (final)
            {
                if (culture.GrowthResult == CultureReport.NotRead) throw new ClinicalException("Enter whether there was growth.");
                if (culture.GrowthResult == CultureReport.Growth && culture.Isolates.Count == 0) throw new ClinicalException("Enter the organism, or choose \"Mixed growth\".");
                if (culture.Releases.Any(r => r.Kind == CultureRelease.Final) && culture.Comment == "") throw new ClinicalException("Write in the comment what was corrected.");
            }
            else if (culture.Releases.Any(r => r.Kind == CultureRelease.Final)) throw new ClinicalException("A final report was already given out. Finish the correction and give out the final report.");

            Touch(sample, culture);
            var content = new ReleasedCulture(culture.Site, culture.Microscopy, culture.GrowthResult, culture.Comment, await _store.SettingAsync(StandardKey), await _store.SettingAsync(MeaningKey, MeaningsOfI[0]),
                culture.Isolates.OrderBy(i => i.Number).Select(i => new ReleasedIsolate(i.Id, i.Number, i.MicroOrganismId, i.MicroOrganism.Name, i.Quantity, i.Meaning, i.Comment,
                    i.Sensitivities.OrderBy(s => s.Antibiotic.GroupName).ThenBy(s => s.Antibiotic.Name).Select(s => new ReleasedLine(s.AntibioticId, s.Antibiotic.Name, s.Antibiotic.GroupName, s.Result, s.Mic, s.IsWithheld)).ToList())).ToList());
            var release = new CultureRelease
            {
                Number = culture.Releases.Select(r => r.Number).DefaultIfEmpty().Max() + 1, Kind = final ? CultureRelease.Final : CultureRelease.Preliminary, Content = JsonSerializer.Serialize(content),
                Summary = Summarise(content, !final, culture.Releases.Count(r => r.Kind == CultureRelease.Final)), ReleasedBy = User.Name
            };
            culture.Releases.Add(release);
            sample.ResultValue = release.Summary;
            sample.Unit = "";
            sample.NormalRange = "";
            sample.Interpretation = !final ? "" : culture.GrowthResult == CultureReport.NoGrowth ? "Normal" : culture.GrowthResult == CultureReport.Growth && culture.Isolates.Any(i => i.Meaning != CultureIsolate.Contamination) ? "Abnormal" : "";
            sample.ResultEnteredAt = DateTime.Now;
            sample.ResultEnteredBy = User.Name;
            if (string.IsNullOrWhiteSpace(sample.PerformedBy)) sample.PerformedBy = User.Name;
            sample.Status = final ? "Completed" : "In Progress";
            if (final)
            {
                sample.ResultDate = DateTime.Now;
                culture.Stage = CultureReport.Final;
            }
            _trace.AddEvent(sample, final ? "Final culture report" : "Preliminary culture report", release.Summary);
            var alerts = await MarkAlertsAsync(culture);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("RELEASE", "CultureReport", culture.Id, $"{sample.AccessionNumber}: {release.Kind.ToLowerInvariant()} report {release.Number}");

            // A final report reaches the doctors through "Results to Review"; a preliminary one with growth is told at once.
            if (!final && culture.GrowthResult == CultureReport.Growth && alerts.Count == 0)
                await _store.NotifyCareTeamAsync(sample.PatientId, "Preliminary culture result", "A culture shows growth. Open the chart of the patient to read it.", "Clinical", "LabResult", sample.Id);
            foreach (var (isolate, urgent) in alerts)
            {
                await _store.NotifyCareTeamAsync(sample.PatientId, "Culture for infection control", "A culture found an organism of the hospital's alert list. Open Infection Control to read it.", "Clinical", "CultureIsolate", isolate.Id, includeManagers: true);
                if (urgent) await _support.RaiseAsync(sample.PatientId, sample.HospitalId, new("Culture", "Critical", $"Culture {sample.AccessionNumber}: {isolate.MicroOrganism.Name}. {isolate.AlertText}."), "CultureIsolate", isolate.Id);
            }
            await WarnCurrentMedicinesAsync(sample, content);
        }

        /// <summary>Opens a final report that is not signed for a correction. Readers see until the next report that it is being corrected.</summary>
        public async Task ReopenAsync(int labResultId, string? reason)
        {
            RequireLab();
            var (sample, culture) = await OpenAsync(labResultId);
            if (culture == null || culture.Stage != CultureReport.Final) throw new ClinicalException("There is no final report to correct.");
            if (sample.SignedOffAt != null) throw new ClinicalException(Locked(sample, culture)!);
            var why = ClinicalStore.Required(reason, "The reason", 500);
            culture.Stage = CultureReport.InWork;
            culture.ChangedAt = DateTime.Now;
            culture.ChangedBy = User.Name;
            sample.Status = "In Progress";
            sample.ResultValue = "Being corrected. Last report: " + sample.ResultValue;
            _trace.AddEvent(sample, "Culture opened for correction", why);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("REOPEN", "CultureReport", culture.Id, $"{sample.AccessionNumber}: {why}");
        }

        public static ReleasedCulture Read(CultureRelease release) => JsonSerializer.Deserialize<ReleasedCulture>(release.Content)!;

        // ── Signature ────────────────────────────────────────────
        private static string Seal(string signature, CultureRelease release) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signature + "|" + release.Number + "|" + release.Content)));

        /// <summary>Why the pathologist cannot sign yet; null when there is no culture or its final report is out.</summary>
        public static async Task<string?> NotReadyToSignAsync(ApplicationDbContext db, int labResultId) =>
            await db.CultureReports.AnyAsync(c => c.LabResultId == labResultId && c.Stage != CultureReport.Final) ? "The culture has no final report yet." : null;

        /// <summary>Binds the table of antibiotics to the signature that was just given (saved by the caller).</summary>
        public static async Task SealAsync(ApplicationDbContext db, LabResult signed)
        {
            var last = await db.CultureReleases.Where(r => r.CultureReport.LabResultId == signed.Id).OrderByDescending(r => r.Number).FirstOrDefaultAsync();
            if (last != null) last.SealHash = Seal(signed.SignatureHash, last);
        }

        public static bool IsSealValid(LabResult result, CultureRelease release) => LabTraceabilityService.IsSignatureValid(result) && release.SealHash == Seal(result.SignatureHash, release);

        /// <summary>For readers: the last report given out, and all earlier ones. Never the work in progress.</summary>
        public async Task<(LabResult Sample, List<CultureRelease> Releases, bool Correcting)> ReportAsync(int labResultId)
        {
            var sample = await SampleAsync(labResultId);
            if (!IsLab) await _chart.RequireAccessAsync(sample.PatientId);
            var releases = await Db.CultureReleases.AsNoTracking().Where(r => r.CultureReport.LabResultId == labResultId).OrderByDescending(r => r.Number).ToListAsync();
            var correcting = releases.Any(r => r.Kind == CultureRelease.Final) && await Db.CultureReports.AnyAsync(c => c.LabResultId == labResultId && c.Stage != CultureReport.Final);
            return (sample, releases, correcting);
        }

        // ── Resistance and medicines ─────────────────────────────
        /// <summary>A current medicine to which a reported organism is resistant: the doctor is alerted once.</summary>
        private async Task WarnCurrentMedicinesAsync(LabResult sample, ReleasedCulture content)
        {
            var orders = await Db.MedicationOrders.IgnoreQueryFilters().AsNoTracking().Where(o => o.PatientId == sample.PatientId && o.Status == MedicationOrder.Active && o.MedicineId != null).ToListAsync();
            foreach (var order in orders)
                foreach (var finding in await _support.ResistanceFindingsAsync(sample.PatientId, order.MedicineId, sample.Id))
                {
                    var message = ClinicalStore.Cut($"{order.MedicineName} (current medicine): {finding.Message}", 1500);
                    if (!await Db.ClinicalAlerts.IgnoreQueryFilters().AnyAsync(a => a.SourceType == "MedicationOrder" && a.SourceId == order.Id && a.Message == message))
                        await _support.RaiseAsync(sample.PatientId, order.HospitalId, finding with { Message = message }, "MedicationOrder", order.Id);
                }
        }

        // ── Infection control ────────────────────────────────────
        /// <summary>Applies the approved alert rules to every organism. Returns those that are new.</summary>
        private async Task<List<(CultureIsolate Isolate, bool Urgent)>> MarkAlertsAsync(CultureReport culture)
        {
            var rules = await Db.CultureAlertRules.AsNoTracking().Where(r => r.Status == CultureAlertRule.Active && r.HospitalId == culture.HospitalId).ToListAsync();
            var fresh = new List<(CultureIsolate, bool)>();
            foreach (var isolate in culture.Isolates)
            {
                // Colonisation counts too: infection control wants to know the carrier.
                var hits = rules.Where(r => r.MicroOrganismId == isolate.MicroOrganismId && (r.AntibioticId == null || isolate.Sensitivities.Any(s => s.AntibioticId == r.AntibioticId && s.Result == CultureSensitivity.Resistant))).OrderBy(r => r.Name).ToList();
                var text = ClinicalStore.Cut(string.Join("; ", hits.Select(r => r.Name)), 1000);
                var before = isolate.AlertText.Split("; ", StringSplitOptions.RemoveEmptyEntries);
                var isNew = hits.Any(h => !before.Contains(h.Name));
                isolate.AlertText = text;
                isolate.IsolationAdvised = hits.Any(r => r.IsolationAdvised);
                if (text == "") { if (isolate.InfectionCaseId == null) { isolate.AlertedAt = null; isolate.DecidedAt = null; isolate.DecidedBy = ""; isolate.NoCaseReason = ""; } }
                else if (isNew)
                {
                    isolate.AlertedAt = DateTime.Now;
                    if (isolate.InfectionCaseId == null) { isolate.DecidedAt = null; isolate.DecidedBy = ""; isolate.NoCaseReason = ""; }
                    fresh.Add((isolate, hits.Any(h => h.IsUrgent)));
                }
            }
            return fresh;
        }

        /// <summary>Organisms of the alert list that nobody has decided about yet.</summary>
        public Task<List<CultureIsolate>> WaitingForDecisionAsync() => Db.CultureIsolates.AsNoTracking().Include(i => i.MicroOrganism).Include(i => i.CultureReport).ThenInclude(c => c.LabResult).ThenInclude(r => r.Patient)
            .Where(i => i.AlertText != "" && i.DecidedAt == null).OrderBy(i => i.AlertedAt).Take(200).ToListAsync();

        /// <summary>A new case, an open case of the same patient, or no case with a reason.</summary>
        public async Task DecideAsync(int isolateId, string? choice, int? caseId, string? infectionType, string? origin, bool isolation, string? reason)
        {
            User.RequireClinician();
            var isolate = await Db.CultureIsolates.Include(i => i.MicroOrganism).Include(i => i.CultureReport).ThenInclude(c => c.LabResult).FirstOrDefaultAsync(i => i.Id == isolateId) ?? throw new ClinicalException("The organism was not found.");
            if (isolate.AlertText == "") throw new ClinicalException("This organism is not on the alert list any more.");
            if (isolate.DecidedAt != null) throw new ClinicalException($"{isolate.DecidedBy} has already decided this.");
            var sample = isolate.CultureReport.LabResult;
            await _chart.RequireAccessAsync(sample.PatientId);
            await _store.InTransactionAsync(async () =>
            {
                switch (choice)
                {
                    case "new":
                        isolate.InfectionCaseId = await _operations.ReportInfectionAsync(new InfectionCase
                        {
                            PatientId = sample.PatientId, InfectionType = infectionType ?? "", Organism = isolate.MicroOrganism.Name, DetectedOn = (sample.CollectedAt ?? sample.OrderDate).Date, Origin = origin ?? "",
                            IsolationRequired = isolation, Notes = $"From culture {sample.AccessionNumber}: {isolate.AlertText}."
                        });
                        break;
                    case "existing":
                        var open = await Db.InfectionCases.FirstOrDefaultAsync(c => c.Id == caseId && c.PatientId == sample.PatientId && c.Status == "Open") ?? throw new ClinicalException("Choose an open case of this patient.");
                        isolate.InfectionCaseId = open.Id;
                        if (!open.Organism.Contains(isolate.MicroOrganism.Name, StringComparison.OrdinalIgnoreCase)) open.Organism = ClinicalStore.Cut(open.Organism == "" ? isolate.MicroOrganism.Name : $"{open.Organism}, {isolate.MicroOrganism.Name}", 200);
                        break;
                    case "none":
                        isolate.NoCaseReason = ClinicalStore.Required(reason, "The reason why it is no case", 500);
                        break;
                    default: throw new ClinicalException("Choose what to do with this result.");
                }
                isolate.DecidedAt = DateTime.Now;
                isolate.DecidedBy = User.Name;
                await Db.SaveChangesAsync();
            });
            await _store.AuditAsync("DECIDE", "CultureIsolate", isolate.Id, choice == "none" ? "No case: " + isolate.NoCaseReason : $"Case {isolate.InfectionCaseId}");
        }

        // ── Overview of resistance ───────────────────────────────
        /// <param name="firstOnly">Only the first organism of the same kind of each patient in the period, so that one patient with many samples does not change the picture.</param>
        public async Task<ResistanceOverview> OverviewAsync(DateTime from, DateTime to, string? material, bool firstOnly)
        {
            var start = from.Date;
            var end = to.Date.AddDays(1);
            if (end <= start) throw new ClinicalException("The end date is before the start date.");
            if ((end - start).TotalDays > 1100) throw new ClinicalException("Choose at most three years.");
            var cultures = await Db.CultureReports.AsNoTracking().Include(c => c.LabResult).Include(c => c.Isolates).ThenInclude(i => i.MicroOrganism).Include(c => c.Isolates).ThenInclude(i => i.Sensitivities).ThenInclude(s => s.Antibiotic).AsSplitQuery()
                .Where(c => c.Stage == CultureReport.Final && c.LabResult.Status == "Completed" && (c.LabResult.CollectedAt ?? c.LabResult.OrderDate) >= start && (c.LabResult.CollectedAt ?? c.LabResult.OrderDate) < end && (string.IsNullOrEmpty(material) || c.LabResult.SampleType == material)).ToListAsync();
            var all = cultures.SelectMany(c => c.Isolates.Select(i => (Culture: c, Isolate: i))).ToList();
            var counted = all.Where(x => x.Isolate.Meaning != CultureIsolate.Contamination).OrderBy(x => x.Culture.LabResult.CollectedAt ?? x.Culture.LabResult.OrderDate).ThenBy(x => x.Isolate.Id).ToList();
            var used = firstOnly ? counted.GroupBy(x => (x.Culture.LabResult.PatientId, x.Isolate.MicroOrganismId)).Select(g => g.First()).ToList() : counted;
            var lines = used.GroupBy(x => x.Isolate.MicroOrganism.Name).SelectMany(o => o.SelectMany(x => x.Isolate.Sensitivities).GroupBy(s => (s.Antibiotic.GroupName, s.Antibiotic.Name))
                .Select(a => new ResistanceLine(o.Key, o.Count(), a.Key.GroupName, a.Key.Name, a.Count(s => s.Result == "S"), a.Count(s => s.Result == "I"), a.Count(s => s.Result == "R"))))
                .OrderByDescending(l => l.Isolates).ThenBy(l => l.Organism).ThenBy(l => l.Group).ThenBy(l => l.Antibiotic).ToList();
            var alerts = all.SelectMany(x => x.Isolate.AlertText.Split("; ", StringSplitOptions.RemoveEmptyEntries).Select(a => (Name: a, x.Culture.LabResult.PatientId))).Distinct().GroupBy(a => a.Name).Select(g => (g.Key, g.Count())).OrderBy(a => a.Key).ToList();
            return new(cultures.Count, cultures.Count(c => c.GrowthResult != CultureReport.NoGrowth), used.Count, counted.Count - used.Count, all.Count - counted.Count, lines, alerts, await _store.IntSettingAsync("Microbiology:SmallNumber", 30));
        }

        // ── Lists of the hospital ────────────────────────────────
        public async Task SaveOrganismAsync(int id, string? name, string? group, bool active)
        {
            RequireLab();
            var title = ClinicalStore.Required(name, "The name", 150);
            var organism = id == 0 ? new MicroOrganism() : await Db.MicroOrganisms.FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The organism was not found.");
            if (await Db.MicroOrganisms.AnyAsync(o => o.Id != id && o.Name == title)) throw new ClinicalException($"{title} is already in the list.");
            if (id != 0 && organism.Name != title && await Db.CultureIsolates.AnyAsync(i => i.MicroOrganismId == id)) throw new ClinicalException("This organism is on reports, so its name must stay. Switch it off and add a new one.");
            (organism.Name, organism.GroupName, organism.IsActive) = (title, ClinicalStore.Optional(group, "Group", 100), id == 0 || active);
            if (id == 0) Db.MicroOrganisms.Add(organism);
            await Db.SaveChangesAsync();
            await _store.AuditAsync(id == 0 ? "CREATE" : "UPDATE", "MicroOrganism", organism.Id, $"{title}, {(organism.IsActive ? "in use" : "switched off")}");
        }

        public async Task SaveAntibioticAsync(int id, string? name, string? group, bool active)
        {
            RequireLab();
            var title = ClinicalStore.Required(name, "The name", 150);
            var drug = id == 0 ? new Antibiotic() : await Db.Antibiotics.FirstOrDefaultAsync(a => a.Id == id) ?? throw new ClinicalException("The antibiotic was not found.");
            if (await Db.Antibiotics.AnyAsync(a => a.Id != id && a.Name == title)) throw new ClinicalException($"{title} is already in the list.");
            if (id != 0 && drug.Name != title && await Db.CultureSensitivities.AnyAsync(s => s.AntibioticId == id)) throw new ClinicalException("This antibiotic is on reports, so its name must stay. Switch it off and add a new one.");
            (drug.Name, drug.GroupName, drug.IsActive) = (title, ClinicalStore.Optional(group, "Group", 100), id == 0 || active);
            if (id == 0) Db.Antibiotics.Add(drug);
            await Db.SaveChangesAsync();
            await _store.AuditAsync(id == 0 ? "CREATE" : "UPDATE", "Antibiotic", drug.Id, $"{title}, {(drug.IsActive ? "in use" : "switched off")}");
        }

        private void RequireLinker() { if (!User.IsInRole("Pharmacist") && !User.IsInRole("Pathologist")) throw new ClinicalException("Only a pharmacist or a pathologist can link medicines."); }

        /// <summary>Tells the program which medicines of the pharmacy hold this antibiotic. Only then can it warn about resistance.</summary>
        public async Task LinkAsync(int antibioticId, int medicineId)
        {
            RequireLinker();
            var drug = await Db.Antibiotics.FirstOrDefaultAsync(a => a.Id == antibioticId) ?? throw new ClinicalException("The antibiotic was not found.");
            var medicine = await Db.Medicines.FirstOrDefaultAsync(m => m.Id == medicineId) ?? throw new ClinicalException("Choose the medicine from the list.");
            if (medicine.HospitalId != null && drug.HospitalId != null && medicine.HospitalId != drug.HospitalId) throw new ClinicalException("This medicine belongs to another hospital.");
            if (await Db.AntibioticMedicines.AnyAsync(l => l.AntibioticId == antibioticId && l.MedicineId == medicineId)) throw new ClinicalException($"{medicine.Name} is already linked.");
            Db.AntibioticMedicines.Add(new AntibioticMedicine { AntibioticId = antibioticId, MedicineId = medicineId, LinkedBy = User.Name });
            await Db.SaveChangesAsync();
            await _store.AuditAsync("LINK", "Antibiotic", antibioticId, $"{drug.Name}: {medicine.Name}");
        }

        public async Task UnlinkAsync(int linkId)
        {
            RequireLinker();
            var link = await Db.AntibioticMedicines.Include(l => l.Antibiotic).Include(l => l.Medicine).FirstOrDefaultAsync(l => l.Id == linkId) ?? throw new ClinicalException("The link was not found.");
            Db.AntibioticMedicines.Remove(link);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UNLINK", "Antibiotic", link.AntibioticId, $"{link.Antibiotic.Name}: {link.Medicine.Name}");
        }

        public async Task AddRuleAsync(string? name, int organismId, int? antibioticId, bool isolation, bool urgent, string? source)
        {
            if (!IsLab) User.RequireClinician();
            var title = ClinicalStore.Required(name, "The name", 150);
            if (title.Contains(';')) throw new ClinicalException("The name cannot contain a semicolon.");
            var organism = await Db.MicroOrganisms.FirstOrDefaultAsync(o => o.Id == organismId) ?? throw new ClinicalException("Choose the organism from the list.");
            if (antibioticId != null && !await Db.Antibiotics.AnyAsync(a => a.Id == antibioticId && a.HospitalId == organism.HospitalId)) throw new ClinicalException("Choose the antibiotic from the list.");
            if (await Db.CultureAlertRules.AnyAsync(r => r.Status != CultureAlertRule.Off && (r.Name == title || (r.MicroOrganismId == organismId && r.AntibioticId == antibioticId)))) throw new ClinicalException("There is already a rule with this name or for this organism and antibiotic.");
            var rule = new CultureAlertRule
            {
                HospitalId = organism.HospitalId, Name = title, MicroOrganismId = organismId, AntibioticId = antibioticId, IsolationAdvised = isolation, IsUrgent = urgent,
                SourceReference = ClinicalStore.Required(source, "The source", 300), WrittenBy = User.Name, WrittenById = User.Id
            };
            Db.CultureAlertRules.Add(rule);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "CultureAlertRule", rule.Id, title);
        }

        public async Task ApproveRuleAsync(int id)
        {
            if (!User.IsDoctor && !User.IsInRole("Pathologist")) throw new ClinicalException("Only a doctor or a pathologist can approve a rule.");
            var rule = await Db.CultureAlertRules.FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The rule was not found.");
            if (rule.Status != CultureAlertRule.Waiting) throw new ClinicalException("This rule does not wait for an approval.");
            if (rule.WrittenById == User.Id) throw new ClinicalException("You wrote this rule. Another person must approve it.");
            (rule.Status, rule.ApprovedBy, rule.ApprovedAt) = (CultureAlertRule.Active, User.Name, DateTime.Now);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("APPROVE", "CultureAlertRule", id, rule.Name);
        }

        public async Task EndRuleAsync(int id, string? reason)
        {
            if (!User.IsDoctor && !IsLab) throw new ClinicalException("Only a doctor or the laboratory can switch a rule off.");
            var rule = await Db.CultureAlertRules.FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The rule was not found.");
            if (rule.Status == CultureAlertRule.Off) throw new ClinicalException("This rule is already switched off.");
            rule.OffReason = ClinicalStore.Required(reason, "The reason", 500);
            rule.Status = CultureAlertRule.Off;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("END", "CultureAlertRule", id, $"{rule.Name}: {rule.OffReason}");
        }

        /// <summary>The standard the laboratory uses, and what the letter I means in it. Both are written on every report.</summary>
        public async Task SaveStandardAsync(string? standard, string? meaning)
        {
            if (!User.IsInRole("Pathologist")) throw new ClinicalException("Only a pathologist can change the standard.");
            var values = new[] { (Key: StandardKey, Value: ClinicalStore.Required(standard, "The standard", 200), Text: "Standard for reading the tests of antibiotics"), (Key: MeaningKey, Value: ClinicalStore.OneOf(meaning, "The letter I", MeaningsOfI), Text: "Meaning of the letter I in the table of antibiotics") };
            foreach (var (key, value, text) in values)
            {
                var row = await Db.Settings.FirstOrDefaultAsync(s => s.Key == key);
                if (row == null) Db.Settings.Add(row = new Setting { Key = key, Type = "string", Category = "Laboratory", Description = text });
                (row.Value, row.ModifiedDate, row.ModifiedBy) = (value, DateTime.Now, User.Name);
            }
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Setting", StandardKey, $"{values[0].Value}; I = {values[1].Value}");
        }
    }
}
