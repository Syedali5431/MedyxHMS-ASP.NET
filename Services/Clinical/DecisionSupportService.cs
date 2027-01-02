using System.Globalization;
using System.Text.RegularExpressions;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Clinical decision support. Built-in checks only compare names that are already in the record (recorded
// allergies, the same medicine twice). Interactions, therapy groups and limits come from rules the hospital enters with
// a source and a clinician validates. The system advises; the clinician decides.
namespace MedyxHMS.Services.Clinical
{
    public sealed record CheckFinding(string AlertType, string Severity, string Message, int? RuleId = null)
    {
        /// <summary>Critical findings stop the order until the prescriber gives a reason.</summary>
        public bool NeedsOverride => Severity == "Critical" || AlertType == "Duplicate medicine";
    }

    public partial class DecisionSupportService
    {
        private static readonly Regex NoAllergy = new(@"^(none|nil|no|n/?a|nka|nkda|not known|unknown|no known.*|no allerg.*|-+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;

        public DecisionSupportService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        // ── Name matching ────────────────────────────────────────
        /// <summary>True when one name contains the other as whole words ("Amoxicillin 500mg" contains "amoxicillin").</summary>
        public static bool NamesMatch(string? a, string? b)
        {
            a = Words(a);
            b = Words(b);
            if (a.Trim().Length < 3 || b.Trim().Length < 3) return false;
            return a.Contains(b, StringComparison.Ordinal) || b.Contains(a, StringComparison.Ordinal);
        }

        private static string Words(string? s) => " " + Regex.Replace((s ?? "").ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim() + " ";

        /// <summary>Free-text allergies typed at registration, without entries such as "none".</summary>
        public static IEnumerable<string> LegacyAllergies(string? text) => (text ?? "")
            .Split(new[] { ',', ';', '\n', '\r', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => t.Length > 2 && !NoAllergy.IsMatch(t.TrimEnd('.')));

        private static string[] Members(ClinicalRule rule) =>
            rule.TermA.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        /// <summary>The other medicine as the prescriber should read it. Without an id it is part of the same order set, or an outpatient prescription.</summary>
        private static string Label(MedicationOrder o) => o.Id != 0 ? o.MedicineName : $"{o.MedicineName} ({(o.Origin == "" ? "chosen in the same order set" : o.Origin)})";

        // ── Medicine checks ──────────────────────────────────────
        /// <param name="together">Medicines that are ordered in the same step and are not saved yet; they are compared like the current ones.</param>
        public async Task<List<CheckFinding>> CheckMedicineAsync(int patientId, string medicine, string? generic, int? ignoreOrderId = null, int? medicineId = null, IReadOnlyCollection<MedicationOrder>? together = null)
        {
            var findings = new List<CheckFinding>();
            bool Is(string? other) => NamesMatch(medicine, other) || NamesMatch(generic, other);

            var rules = await RuleGovernanceService.InForceAsync(_db, ClinicalRule.Interaction, ClinicalRule.DuplicateTherapy);
            var groups = rules.Where(r => r.RuleType == ClinicalRule.DuplicateTherapy && Members(r).Any(Is)).ToList();

            // Allergies: the structured list first, then the free text of the registration form.
            var recorded = await _db.PatientAllergies.AsNoTracking().Where(a => a.PatientId == patientId && a.Status == "Active").ToListAsync();
            var legacy = await _db.Patients.Where(p => p.Id == patientId).Select(p => p.Allergies).FirstOrDefaultAsync();
            var substances = recorded
                .Select(a => (a.Substance, Detail: $"{a.Severity.ToLowerInvariant()} severity{(a.Reaction == "" ? "" : ", " + a.Reaction)}"))
                .Concat(LegacyAllergies(legacy).Select(s => (Substance: s, Detail: "registration form")))
                .DistinctBy(a => a.Substance.ToLowerInvariant()).ToList();
            foreach (var (substance, detail) in substances)
            {
                if (Is(substance))
                {
                    findings.Add(new("Allergy", "Critical", $"Recorded allergy to {substance} ({detail})."));
                    continue;
                }
                var group = groups.FirstOrDefault(g => Members(g).Any(m => NamesMatch(m, substance)));
                if (group != null)
                    findings.Add(new("Allergy", "Critical", $"Recorded allergy to {substance} ({detail}), which is in the same group as this medicine ({group.Name}).", group.Id));
            }

            var active = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.PatientId == patientId && o.Id != ignoreOrderId && (o.Status == MedicationOrder.Active || o.Status == MedicationOrder.Pending))
                .ToListAsync();
            active.AddRange(await CurrentPrescriptionsAsync(patientId));
            if (together != null) active.AddRange(together);
            foreach (var order in active)
            {
                bool Current(string? other) => NamesMatch(order.MedicineName, other) || NamesMatch(order.GenericName, other);
                if (Is(order.MedicineName) || Is(order.GenericName))
                {
                    findings.Add(new("Duplicate medicine", "Warning", order.Id == 0 ? order.Origin != "" ? $"The patient already has {order.MedicineName} ({order.Dose}, {order.Frequency}): {order.Origin}." : $"{order.MedicineName} is chosen in the same order set." : $"The patient already has an open order for {order.MedicineName} ({order.Dose}, {order.Frequency})."));
                    continue;
                }
                foreach (var rule in groups.Where(g => Members(g).Any(Current)))
                    findings.Add(new("Duplicate therapy", rule.Severity, $"{rule.Message} Current medicine: {Label(order)}. Source: {rule.SourceReference}", rule.Id));
                foreach (var rule in rules.Where(r => r.RuleType == ClinicalRule.Interaction && ((Is(r.TermA) && Current(r.TermB)) || (Is(r.TermB) && Current(r.TermA)))))
                    findings.Add(new("Interaction", rule.Severity, $"{rule.Message} Current medicine: {Label(order)}. Source: {rule.SourceReference}", rule.Id));
            }
            findings.AddRange(await ResistanceFindingsAsync(patientId, medicineId));
            findings.AddRange(await ReferenceFindingsAsync(patientId, medicineId, medicine, active, substances));
            return findings.DistinctBy(f => f.Message).OrderByDescending(f => f.NeedsOverride).ToList();
        }

        /// <summary>Raises an alert for every active order that conflicts with an allergy recorded afterwards.</summary>
        public async Task RecheckActiveMedicinesAsync(int patientId)
        {
            var orders = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.PatientId == patientId && o.Status == MedicationOrder.Active).ToListAsync();
            foreach (var order in orders)
            {
                var findings = await CheckMedicineAsync(patientId, order.MedicineName, order.GenericName, order.Id, order.MedicineId);
                foreach (var finding in findings.Where(f => f.AlertType == "Allergy"))
                {
                    var message = ClinicalStore.Cut($"{order.MedicineName}: {finding.Message}", 1500);
                    var known = await _db.ClinicalAlerts.IgnoreQueryFilters().AnyAsync(a => a.SourceType == "MedicationOrder" && a.SourceId == order.Id && a.Message == message);
                    if (!known)
                        await RaiseAsync(patientId, order.HospitalId, finding with { Message = message }, "MedicationOrder", order.Id);
                }
            }
        }

        // ── Limits ───────────────────────────────────────────────
        /// <returns>The number of alerts raised by the hospital's validated limits.</returns>
        public async Task<int> CheckVitalsAsync(VitalSign v)
        {
            var rules = await RuleGovernanceService.InForceAsync(_db, ClinicalRule.VitalLimit);
            var raised = 0;
            foreach (var rule in rules)
            {
                decimal? value = rule.TermA switch
                {
                    "Temperature" => v.Temperature,
                    "Pulse" => v.Pulse,
                    "RespiratoryRate" => v.RespiratoryRate,
                    "SystolicBp" => v.SystolicBp,
                    "DiastolicBp" => v.DiastolicBp,
                    "OxygenSaturation" => v.OxygenSaturation,
                    "BloodGlucose" => v.BloodGlucose,
                    "PainScore" => v.PainScore,
                    _ => null
                };
                if (value == null || !Outside(value.Value, rule)) continue;
                await RaiseAsync(v.PatientId, null, new("Vital signs", rule.Severity, $"{rule.Name}: {value:0.##}. {rule.Message}", rule.Id), "VitalSign", v.Id);
                raised++;
            }
            return raised;
        }

        public static bool Outside(decimal value, ClinicalRule rule) => value < rule.LowLimit || value > rule.HighLimit;

        /// <summary>The number in a typed result such as "7.2", "&lt; 0.5" or "7,2 mmol/L"; null when it does not start with one.</summary>
        public static decimal? ReadNumber(string? text)
        {
            var match = Regex.Match((text ?? "").Trim(), @"^[<>≤≥~]?\s*(-?\d{1,3}(?:,\d{3})+(?:\.\d+)?|-?\d+(?:[.,]\d+)?)");
            if (!match.Success) return null;
            var number = match.Groups[1].Value;
            // "12,500" is twelve thousand five hundred; "7,2" is seven point two.
            number = Regex.IsMatch(number, @"^-?\d{1,3}(,\d{3})+(\.\d+)?$") ? number.Replace(",", "") : number.Replace(',', '.');
            return decimal.TryParse(number, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : null;
        }

        public async Task<(bool Critical, string Reason)> CheckLabResultAsync(LabResult result)
        {
            if ((result.Interpretation ?? "").Contains("critical", StringComparison.OrdinalIgnoreCase))
                return (true, "Marked critical by the laboratory.");
            var value = ReadNumber(result.ResultValue);
            if (value == null) return (false, "");
            var rules = (await RuleGovernanceService.InForceAsync(_db, ClinicalRule.CriticalResult)).Where(r => r.LabTestId == result.LabTestId).ToList();
            var hit = rules.FirstOrDefault(r => Outside(value.Value, r));
            return hit == null ? (false, "") : (true, ClinicalStore.Cut($"{hit.Name}: {hit.Message} Source: {hit.SourceReference}", 1000));
        }

        // ── Alerts ───────────────────────────────────────────────
        public async Task<ClinicalAlert> RaiseAsync(int patientId, int? hospitalId, CheckFinding finding, string sourceType, int sourceId)
        {
            var alert = new ClinicalAlert
            {
                PatientId = patientId,
                HospitalId = hospitalId,
                AlertType = finding.AlertType,
                Severity = finding.Severity,
                Message = ClinicalStore.Cut(finding.Message, 1500),
                ClinicalRuleId = finding.RuleId,
                SourceType = sourceType,
                SourceId = sourceId
            };
            _db.ClinicalAlerts.Add(alert);
            await _db.SaveChangesAsync();
            // Notifications carry no clinical detail; the alert itself is read in the application.
            await _store.NotifyCareTeamAsync(patientId, $"{finding.Severity} alert: {finding.AlertType}", "A clinical alert needs an answer. Open Clinical Alerts to read it.", "Clinical", "ClinicalAlert", alert.Id);
            return alert;
        }

        public async Task AnswerAlertAsync(int id, string? note)
        {
            _store.User.RequireClinician();
            var alert = await _db.ClinicalAlerts.FindAsync(id) ?? throw new ClinicalException("The alert was not found.");
            if (alert.Status != ClinicalAlert.Open) throw new ClinicalException("This alert has already been answered.");
            if (alert.SourceType == EarlyWarningService.AlertSource && !_store.User.IsDoctor && await _db.EarlyWarningScores.AnyAsync(s => s.Id == alert.SourceId && s.DoctorAnswers))
                throw new ClinicalException("The scale of the hospital asks for a doctor's answer to this score.");
            alert.AnswerNote = alert.Severity == "Critical" ? ClinicalStore.Required(note, "What you did about this critical alert", 1000) : ClinicalStore.Cut(note, 1000);
            alert.Status = ClinicalAlert.Acknowledged;
            alert.AnsweredBy = _store.User.Name;
            alert.AnsweredAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ACKNOWLEDGE", "ClinicalAlert", id, alert.AnswerNote);
        }
    }
}
