using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: The life of a decision-support rule: draft, tests, approval by a second doctor for a named authority,
// effective and review dates, new versions, return to an earlier version, switching off and on. Every step is kept.
namespace MedyxHMS.Services.Clinical
{
    public sealed class RuleDecision
    {
        public int VersionId { get; set; }
        public string? ApprovingAuthority { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? ReviewOn { get; set; }
        public string? Note { get; set; }
    }

    public class RuleGovernanceService
    {
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public RuleGovernanceService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        /// <summary>
        /// The rules in force now, each with the wording of its version in force. Rules written before versions existed
        /// (and not yet given one) count with their own wording when a doctor had validated them.
        /// </summary>
        public static async Task<List<ClinicalRule>> InForceAsync(Data.ApplicationDbContext db, params string[] types)
        {
            var rules = await db.ClinicalRules.AsNoTracking().Where(r => r.IsActive && r.ValidatedAt != null && types.Contains(r.RuleType)).ToListAsync();
            if (rules.Count == 0) return rules;
            var ids = rules.Select(r => r.Id).ToList();
            var now = DateTime.Now;
            var versions = (await db.ClinicalRuleVersions.AsNoTracking().Where(v => ids.Contains(v.ClinicalRuleId)).ToListAsync()).ToLookup(v => v.ClinicalRuleId);
            var result = new List<ClinicalRule>();
            foreach (var rule in rules)
            {
                if (versions.Contains(rule.Id))
                {
                    var current = Current(versions[rule.Id], now);
                    if (current == null) continue;
                    Copy(current, rule);
                }
                result.Add(rule);
            }
            return result;
        }

        public static ClinicalRuleVersion? Current(IEnumerable<ClinicalRuleVersion> versions, DateTime now) =>
            versions.Where(v => v.Status == ClinicalRuleVersion.Approved && (v.EffectiveFrom == null || v.EffectiveFrom <= now)).OrderByDescending(v => v.VersionNumber).FirstOrDefault();

        private static void Copy(ClinicalRuleVersion v, ClinicalRule r)
        {
            r.Name = v.Name; r.TermA = v.TermA; r.TermB = v.TermB; r.LabTestId = v.LabTestId; r.LowLimit = v.LowLimit; r.HighLimit = v.HighLimit;
            r.Severity = v.Severity; r.Message = v.Message; r.SourceReference = v.SourceReference;
        }

        private static ClinicalRuleVersion Snapshot(ClinicalRule r, int number, string createdBy) => new()
        {
            ClinicalRuleId = r.Id, VersionNumber = number, Name = r.Name, TermA = r.TermA, TermB = r.TermB, LabTestId = r.LabTestId, LowLimit = r.LowLimit, HighLimit = r.HighLimit,
            Severity = r.Severity, Message = r.Message, SourceReference = r.SourceReference, CreatedBy = createdBy
        };

        /// <summary>Gives rules of earlier releases their first version. What was in force stays in force.</summary>
        public static async Task AddFirstVersionsAsync(Data.ApplicationDbContext db)
        {
            var old = await db.ClinicalRules.AsNoTracking().Where(r => !db.ClinicalRuleVersions.Any(v => v.ClinicalRuleId == r.Id)).ToListAsync();
            foreach (var rule in old)
            {
                var version = Snapshot(rule, 1, rule.CreatedBy);
                version.CreatedAt = rule.CreatedDate;
                version.ChangeReason = "Taken over from the release without versions.";
                if (rule.ValidatedAt != null)
                {
                    version.Status = ClinicalRuleVersion.Approved;
                    version.DecidedBy = rule.ValidatedBy;
                    version.DecidedAt = version.EffectiveFrom = rule.ValidatedAt;
                    version.DecisionNote = "Validated before approving authority, tests and review date were recorded.";
                }
                db.ClinicalRuleVersions.Add(version);
                db.ClinicalRuleEvents.Add(new ClinicalRuleEvent { ClinicalRuleId = rule.Id, VersionNumber = 1, Action = "Taken over", Details = version.ChangeReason, UserName = "System" });
            }
            if (old.Count > 0) await db.SaveChangesAsync();
        }

        private void RequireEditor()
        {
            if (!User.IsManager && !User.IsDoctor) throw new ClinicalException("Only a doctor or an administrator can change rules.");
        }

        private static string[] Members(string group) => group.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        /// <summary>A checked copy of what was typed in.</summary>
        private static ClinicalRule Checked(ClinicalRule input, string createdBy)
        {
            var rule = new ClinicalRule
            {
                RuleType = ClinicalStore.OneOf(input.RuleType, "Rule type", ClinicalRule.Types),
                Severity = ClinicalStore.OneOf(input.Severity, "Severity", "Information", "Warning", "Critical"),
                Name = ClinicalStore.Required(input.Name, "Name", 150),
                Message = ClinicalStore.Required(input.Message, "Message", 1000),
                SourceReference = ClinicalStore.Required(input.SourceReference, "Clinical source", 500),
                CreatedBy = createdBy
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
                    if (Members(rule.TermA).Count(t => t.Length > 2) < 2) throw new ClinicalException("Enter at least two medicines, separated by commas.");
                    break;
                case ClinicalRule.VitalLimit:
                    rule.TermA = ClinicalStore.OneOf(input.TermA, "Vital sign", ClinicalRule.VitalNames);
                    break;
                case ClinicalRule.CriticalResult:
                    rule.LabTestId = input.LabTestId ?? throw new ClinicalException("Choose the laboratory test.");
                    break;
            }
            if (IsLimit(rule.RuleType))
            {
                if (input.LowLimit == null && input.HighLimit == null) throw new ClinicalException("Enter a low limit, a high limit or both.");
                if (input.LowLimit >= input.HighLimit) throw new ClinicalException("The low limit must be below the high limit.");
                rule.LowLimit = input.LowLimit;
                rule.HighLimit = input.HighLimit;
            }
            return rule;
        }

        public static bool IsLimit(string ruleType) => ruleType is ClinicalRule.VitalLimit or ClinicalRule.CriticalResult;

        private void Record(int ruleId, int version, string action, string details) =>
            _db.ClinicalRuleEvents.Add(new ClinicalRuleEvent { ClinicalRuleId = ruleId, VersionNumber = version, Action = action, Details = ClinicalStore.Cut(details, 1000), UserName = User.Name });

        public async Task<ClinicalRule> AddAsync(ClinicalRule input)
        {
            RequireEditor();
            var rule = Checked(input, User.Name);
            await _store.InTransactionAsync(async () =>
            {
                _db.ClinicalRules.Add(rule);
                await _db.SaveChangesAsync();
                _db.ClinicalRuleVersions.Add(Snapshot(rule, 1, User.Name));
                Record(rule.Id, 1, "Written", $"{rule.RuleType}. Source: {rule.SourceReference}");
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("CREATE", "ClinicalRule", rule.Id, $"{rule.RuleType}: {rule.Name}. Source: {rule.SourceReference}");
            return rule;
        }

        /// <summary>A changed wording. The version in force keeps working until the new one is approved.</summary>
        public async Task AddVersionAsync(int ruleId, ClinicalRule input, string? reason)
        {
            RequireEditor();
            var rule = await FindAsync(ruleId);
            input.RuleType = rule.RuleType;
            var changed = Checked(input, User.Name);
            var versions = await _db.ClinicalRuleVersions.Where(v => v.ClinicalRuleId == ruleId).ToListAsync();
            if (versions.Any(v => v.Status == ClinicalRuleVersion.Draft)) throw new ClinicalException("There is already a draft. Approve or reject it first.");
            changed.Id = ruleId;
            var version = Snapshot(changed, versions.Select(v => v.VersionNumber).DefaultIfEmpty().Max() + 1, User.Name);
            version.ChangeReason = ClinicalStore.Required(reason, "The reason for the change", 500);
            _db.ClinicalRuleVersions.Add(version);
            Record(ruleId, version.VersionNumber, "New version", version.ChangeReason);
            await SaveOnceAsync();
            await _store.AuditAsync("UPDATE", "ClinicalRule", ruleId, $"Version {version.VersionNumber}: {version.ChangeReason}");
        }

        // ── Tests ────────────────────────────────────────────────
        /// <summary>True when the version raises an alert for the scenario. Uses the comparison of real orders and results.</summary>
        public static bool WouldAlert(string ruleType, ClinicalRuleVersion v, string? ordered, string? current, decimal? value)
        {
            if (IsLimit(ruleType)) return value.HasValue && (value < v.LowLimit || value > v.HighLimit);
            bool Hit(string? medicine, string term) => DecisionSupportService.NamesMatch(medicine, term);
            return ruleType == ClinicalRule.Interaction
                ? (Hit(ordered, v.TermA) && Hit(current, v.TermB)) || (Hit(ordered, v.TermB) && Hit(current, v.TermA))
                : Members(v.TermA).Any(m => Hit(ordered, m)) && Members(v.TermA).Any(m => Hit(current, m));
        }

        public async Task<bool> RunTestAsync(int versionId, string? scenario, string? ordered, string? current, decimal? value, bool expectAlert)
        {
            RequireEditor();
            var version = await VersionAsync(versionId);
            if (version.Status != ClinicalRuleVersion.Draft) throw new ClinicalException("Only a draft can be tested. Write a new version first.");
            if (IsLimit(version.ClinicalRule.RuleType))
            {
                if (value == null) throw new ClinicalException("Enter the measured value of the scenario.");
                ordered = current = null;
            }
            else
            {
                ordered = ClinicalStore.Required(ordered, "The ordered medicine", 200);
                current = ClinicalStore.Required(current, "The current medicine", 200);
                value = null;
            }
            var test = new ClinicalRuleTest
            {
                ClinicalRuleVersionId = versionId, Scenario = ClinicalStore.Required(scenario, "A description of the scenario", 200), OrderedMedicine = ordered ?? "", CurrentMedicine = current ?? "",
                MeasuredValue = value, ExpectAlert = expectAlert, RunBy = User.Name,
                Passed = WouldAlert(version.ClinicalRule.RuleType, version, ordered, current, value) == expectAlert
            };
            _db.ClinicalRuleTests.Add(test);
            Record(version.ClinicalRuleId, version.VersionNumber, test.Passed ? "Test passed" : "Test failed", $"{test.Scenario}. Expected: {(expectAlert ? "alert" : "no alert")}.");
            await _db.SaveChangesAsync();
            await _store.AuditAsync("TEST", "ClinicalRule", version.ClinicalRuleId, $"Version {version.VersionNumber}, {test.Scenario}: {(test.Passed ? "passed" : "failed")}");
            return test.Passed;
        }

        /// <summary>What still stands between a draft and its approval. Empty: it can be approved.</summary>
        public static List<string> Missing(ClinicalRuleVersion v)
        {
            var missing = new List<string>();
            if (!v.Tests.Any(t => t.Passed && t.ExpectAlert)) missing.Add("a passed test in which the rule must alert");
            if (!v.Tests.Any(t => t.Passed && !t.ExpectAlert)) missing.Add("a passed test in which the rule must stay silent");
            // A scenario that failed counts until the same scenario passes.
            if (v.Tests.GroupBy(t => t.Scenario.ToLowerInvariant()).Any(g => !g.OrderByDescending(t => t.Id).First().Passed)) missing.Add("a repeat of the failed test");
            return missing;
        }

        // ── Decisions ────────────────────────────────────────────
        public async Task ApproveAsync(RuleDecision d)
        {
            User.RequireDoctor("approve a rule");
            var version = await VersionAsync(d.VersionId);
            if (version.Status != ClinicalRuleVersion.Draft) throw new ClinicalException("This version has already been decided.");
            if (version.CreatedBy == User.Name) throw new ClinicalException("A different doctor must approve a rule you entered.");
            if (Missing(version) is { Count: > 0 } missing) throw new ClinicalException("Before the approval this is needed: " + string.Join(", ", missing) + ".");
            var from = d.EffectiveFrom ?? DateTime.Now;
            if (from < DateTime.Today) throw new ClinicalException("The effective date cannot be in the past.");
            // A date without a time means the start of that day, so today works at once.
            var review = d.ReviewOn ?? throw new ClinicalException("Enter the date of the next review.");
            if (review.Date <= from.Date || review > DateTime.Today.AddYears(3)) throw new ClinicalException("The review must be after the effective date and within three years.");
            version.ApprovingAuthority = ClinicalStore.Required(d.ApprovingAuthority, "The approving authority", 300);
            version.DecisionNote = ClinicalStore.Cut(d.Note, 1000);
            version.Status = ClinicalRuleVersion.Approved;
            version.DecidedBy = User.Name;
            version.DecidedAt = DateTime.Now;
            version.EffectiveFrom = from;
            version.ReviewOn = review.Date;
            var rule = version.ClinicalRule;
            Copy(version, rule);
            rule.ValidatedBy = User.Name;
            rule.ValidatedAt = DateTime.Now;
            Record(rule.Id, version.VersionNumber, "Approved", $"{version.ApprovingAuthority}. Effective {from:dd-MMM-yyyy}, review {review:dd-MMM-yyyy}. {version.DecisionNote}");
            await _db.SaveChangesAsync();
            await _store.AuditAsync("VALIDATE", "ClinicalRule", rule.Id, $"Version {version.VersionNumber}: {rule.Name}. {version.ApprovingAuthority}");
        }

        public async Task RejectAsync(int versionId, string? note)
        {
            User.RequireDoctor("reject a rule");
            var version = await VersionAsync(versionId);
            if (version.Status != ClinicalRuleVersion.Draft) throw new ClinicalException("This version has already been decided.");
            version.DecisionNote = ClinicalStore.Required(note, "A reason", 1000);
            version.Status = ClinicalRuleVersion.Rejected;
            version.DecidedBy = User.Name;
            version.DecidedAt = DateTime.Now;
            Record(version.ClinicalRuleId, version.VersionNumber, "Rejected", version.DecisionNote);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REJECT", "ClinicalRule", version.ClinicalRuleId, $"Version {version.VersionNumber}: {version.DecisionNote}");
        }

        /// <summary>Puts an earlier approved wording back in force at once, as a new version with the approval it already had.</summary>
        public async Task RollBackAsync(int versionId, string? reason)
        {
            User.RequireDoctor("return to an earlier version");
            var old = await VersionAsync(versionId);
            var why = ClinicalStore.Required(reason, "A reason", 500);
            var versions = await _db.ClinicalRuleVersions.Where(v => v.ClinicalRuleId == old.ClinicalRuleId).ToListAsync();
            if (old.Status != ClinicalRuleVersion.Approved) throw new ClinicalException("Only a version that was approved can be put back.");
            if (Current(versions, DateTime.Now)?.Id == old.Id) throw new ClinicalException("This version is already in force.");
            var rule = old.ClinicalRule;
            Copy(old, rule);
            var version = Snapshot(rule, versions.Max(v => v.VersionNumber) + 1, User.Name);
            version.ChangeReason = ClinicalStore.Cut($"Back to version {old.VersionNumber}: {why}", 500);
            version.Status = ClinicalRuleVersion.Approved;
            version.ApprovingAuthority = old.ApprovingAuthority;
            version.DecidedBy = User.Name;
            version.DecidedAt = version.EffectiveFrom = DateTime.Now;
            version.ReviewOn = old.ReviewOn;
            _db.ClinicalRuleVersions.Add(version);
            Record(rule.Id, version.VersionNumber, "Rolled back", version.ChangeReason);
            await SaveOnceAsync();
            await _store.AuditAsync("ROLLBACK", "ClinicalRule", rule.Id, version.ChangeReason);
        }

        public async Task SwitchAsync(int ruleId, bool on, string? reason)
        {
            if (on) User.RequireDoctor("switch a rule on"); else RequireEditor();
            var rule = await FindAsync(ruleId);
            if (rule.IsActive == on) throw new ClinicalException(on ? "The rule is already switched on." : "The rule is already switched off.");
            var why = ClinicalStore.Required(reason, "A reason", 500);
            rule.IsActive = on;
            Record(ruleId, 0, on ? "Switched on" : "Switched off", why);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(on ? "SWITCH_ON" : "SWITCH_OFF", "ClinicalRule", ruleId, $"{rule.Name}. {why}");
        }

        private async Task<ClinicalRule> FindAsync(int id) => await _db.ClinicalRules.FindAsync(id) ?? throw new ClinicalException("The rule was not found.");

        private async Task<ClinicalRuleVersion> VersionAsync(int id) =>
            await _db.ClinicalRuleVersions.Include(v => v.ClinicalRule).Include(v => v.Tests).FirstOrDefaultAsync(v => v.Id == id) ?? throw new ClinicalException("The version was not found.");

        private async Task SaveOnceAsync()
        {
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                throw new ClinicalException("Someone else has just changed this rule. Reload the page.");
            }
        }
    }
}
