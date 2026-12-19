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

    public class DecisionSupportService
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

        // ── Medicine checks ──────────────────────────────────────
        public async Task<List<CheckFinding>> CheckMedicineAsync(int patientId, string medicine, string? generic, int? ignoreOrderId = null)
        {
            var findings = new List<CheckFinding>();
            bool Is(string? other) => NamesMatch(medicine, other) || NamesMatch(generic, other);

            var rules = await _db.ClinicalRules.AsNoTracking().Where(r => r.IsActive && r.ValidatedAt != null).ToListAsync();
            var groups = rules.Where(r => r.RuleType == ClinicalRule.DuplicateTherapy && Members(r).Any(Is)).ToList();

            // Allergies: the structured list first, then the free text of the registration form.
            var recorded = await _db.PatientAllergies.AsNoTracking().Where(a => a.PatientId == patientId && a.Status == "Active").ToListAsync();
            var legacy = await _db.Patients.Where(p => p.Id == patientId).Select(p => p.Allergies).FirstOrDefaultAsync();
            var substances = recorded
                .Select(a => (a.Substance, Detail: $"{a.Severity.ToLowerInvariant()} severity{(a.Reaction == "" ? "" : ", " + a.Reaction)}"))
                .Concat(LegacyAllergies(legacy).Select(s => (Substance: s, Detail: "registration form")))
                .DistinctBy(a => a.Substance.ToLowerInvariant());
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
            foreach (var order in active)
            {
                bool Current(string? other) => NamesMatch(order.MedicineName, other) || NamesMatch(order.GenericName, other);
                if (Is(order.MedicineName) || Is(order.GenericName))
                {
                    findings.Add(new("Duplicate medicine", "Warning", $"The patient already has an open order for {order.MedicineName} ({order.Dose}, {order.Frequency})."));
                    continue;
                }
                foreach (var rule in groups.Where(g => Members(g).Any(Current)))
                    findings.Add(new("Duplicate therapy", rule.Severity, $"{rule.Message} Current medicine: {order.MedicineName}. Source: {rule.SourceReference}", rule.Id));
                foreach (var rule in rules.Where(r => r.RuleType == ClinicalRule.Interaction && ((Is(r.TermA) && Current(r.TermB)) || (Is(r.TermB) && Current(r.TermA)))))
                    findings.Add(new("Interaction", rule.Severity, $"{rule.Message} Current medicine: {order.MedicineName}. Source: {rule.SourceReference}", rule.Id));
            }
            return findings.DistinctBy(f => f.Message).OrderByDescending(f => f.NeedsOverride).ToList();
        }

        /// <summary>Raises an alert for every active order that conflicts with an allergy recorded afterwards.</summary>
        public async Task RecheckActiveMedicinesAsync(int patientId)
        {
            var orders = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.PatientId == patientId && o.Status == MedicationOrder.Active).ToListAsync();
            foreach (var order in orders)
            {
                var findings = await CheckMedicineAsync(patientId, order.MedicineName, order.GenericName, order.Id);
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
            var rules = await _db.ClinicalRules.AsNoTracking().Where(r => r.RuleType == ClinicalRule.VitalLimit && r.IsActive && r.ValidatedAt != null).ToListAsync();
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
            var rules = await _db.ClinicalRules.AsNoTracking()
                .Where(r => r.RuleType == ClinicalRule.CriticalResult && r.LabTestId == result.LabTestId && r.IsActive && r.ValidatedAt != null).ToListAsync();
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
            alert.AnswerNote = alert.Severity == "Critical" ? ClinicalStore.Required(note, "What you did about this critical alert", 1000) : ClinicalStore.Cut(note, 1000);
            alert.Status = ClinicalAlert.Acknowledged;
            alert.AnsweredBy = _store.User.Name;
            alert.AnsweredAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ACKNOWLEDGE", "ClinicalAlert", id, alert.AnswerNote);
        }

        // ── Rules ────────────────────────────────────────────────
        private void RequireRuleEditor()
        {
            if (!_store.User.IsManager && !_store.User.IsDoctor) throw new ClinicalException("Only a doctor or an administrator can change rules.");
        }

        public async Task AddRuleAsync(ClinicalRule input)
        {
            RequireRuleEditor();
            var rule = new ClinicalRule
            {
                RuleType = ClinicalStore.OneOf(input.RuleType, "Rule type", ClinicalRule.Types),
                Severity = ClinicalStore.OneOf(input.Severity, "Severity", "Information", "Warning", "Critical"),
                Name = ClinicalStore.Required(input.Name, "Name", 150),
                Message = ClinicalStore.Required(input.Message, "Message", 1000),
                SourceReference = ClinicalStore.Required(input.SourceReference, "Source reference", 500),
                CreatedBy = _store.User.Name
            };
            switch (rule.RuleType)
            {
                case ClinicalRule.Interaction:
                    rule.TermA = ClinicalStore.Required(input.TermA, "Medicine A", 200);
                    rule.TermB = ClinicalStore.Required(input.TermB, "Medicine B", 200);
                    if (rule.TermA.Length < 3 || rule.TermB.Length < 3) throw new ClinicalException("Enter the full names of both medicines.");
                    break;
                case ClinicalRule.DuplicateTherapy:
                    rule.TermA = ClinicalStore.Required(input.TermA, "Medicines of the group", 500);
                    if (Members(rule).Count(t => t.Length > 2) < 2) throw new ClinicalException("Enter at least two medicines, separated by commas.");
                    break;
                case ClinicalRule.VitalLimit:
                    rule.TermA = ClinicalStore.OneOf(input.TermA, "Vital sign", ClinicalRule.VitalNames);
                    break;
                case ClinicalRule.CriticalResult:
                    rule.LabTestId = input.LabTestId ?? throw new ClinicalException("Choose the laboratory test.");
                    break;
            }
            if (rule.RuleType is ClinicalRule.VitalLimit or ClinicalRule.CriticalResult)
            {
                if (input.LowLimit == null && input.HighLimit == null) throw new ClinicalException("Enter a low limit, a high limit or both.");
                if (input.LowLimit >= input.HighLimit) throw new ClinicalException("The low limit must be below the high limit.");
                rule.LowLimit = input.LowLimit;
                rule.HighLimit = input.HighLimit;
            }
            // A new rule has no effect until a clinician validates it.
            _db.ClinicalRules.Add(rule);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "ClinicalRule", rule.Id, $"{rule.RuleType}: {rule.Name}. Source: {rule.SourceReference}");
        }

        public async Task ValidateRuleAsync(int id)
        {
            _store.User.RequireDoctor("validate a rule");
            var rule = await _db.ClinicalRules.FindAsync(id) ?? throw new ClinicalException("The rule was not found.");
            if (rule.CreatedBy == _store.User.Name) throw new ClinicalException("A different doctor must validate a rule you entered.");
            rule.ValidatedBy = _store.User.Name;
            rule.ValidatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("VALIDATE", "ClinicalRule", id, rule.Name);
        }

        public async Task SwitchOffRuleAsync(int id)
        {
            RequireRuleEditor();
            var rule = await _db.ClinicalRules.FindAsync(id) ?? throw new ClinicalException("The rule was not found.");
            rule.IsActive = false;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("SWITCH_OFF", "ClinicalRule", id, rule.Name);
        }
    }
}
