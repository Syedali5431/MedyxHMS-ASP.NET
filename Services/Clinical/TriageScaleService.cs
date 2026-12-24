using System.Text.Json;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: The life of the triage scale: draft with its source, approval by a second doctor, review date, return to an
// earlier version. The application proposes no official scale; the hospital enters the one it has adopted.
namespace MedyxHMS.Services.Clinical
{
    public sealed record TriageLevel(int Level, string Name, string Colour, int TargetMinutes, string Description);

    public class TriageScaleService
    {
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;

        public TriageScaleService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        public static List<TriageLevel> Read(TriageScaleVersion v) => JsonSerializer.Deserialize<List<TriageLevel>>(v.Levels) ?? new();

        /// <summary>The version in use: the newest that was approved or, before the first approval, the one found at the start.</summary>
        public static TriageScaleVersion? InUse(IEnumerable<TriageScaleVersion> versions) =>
            versions.Where(v => v.Status is TriageScaleVersion.Approved or TriageScaleVersion.NotApproved).MaxBy(v => v.VersionNumber);

        /// <summary>What the staff must know about the scale in use, or null when it is approved and its review is not due.</summary>
        public static string? Warning(TriageScaleVersion? inUse, DateTime today) => inUse switch
        {
            null or { Status: TriageScaleVersion.NotApproved } => "The triage scale has not been approved by a doctor of this hospital. Names and target times are starting values.",
            { ReviewOn: { } due } when due.Date < today.Date => $"The review of the triage scale was due on {due:dd-MMM-yyyy}.",
            _ => null
        };

        public async Task<string?> WarningAsync() => Warning(InUse(await _db.TriageScaleVersions.AsNoTracking().Where(v => v.Status == TriageScaleVersion.Approved || v.Status == TriageScaleVersion.NotApproved)
            .OrderByDescending(v => v.VersionNumber).Take(1).ToListAsync()), DateTime.Today);

        /// <summary>Takes the categories in use as version 1, so that the history starts with what was there.</summary>
        public static async Task AddFirstVersionAsync(Data.ApplicationDbContext db)
        {
            if (await db.TriageScaleVersions.AnyAsync()) return;
            await db.SaveChangesAsync(); // the starting values of a new installation
            var levels = await db.TriageCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Level).ToListAsync();
            db.TriageScaleVersions.Add(new TriageScaleVersion
            {
                VersionNumber = 1, Status = TriageScaleVersion.NotApproved, CreatedBy = "System", ChangeReason = "The scale in use when versions were introduced.",
                Levels = JsonSerializer.Serialize(levels.Select(c => new TriageLevel(c.Level, c.Name, c.Colour, c.TargetMinutes, c.Description)))
            });
            await db.SaveChangesAsync();
        }

        /// <summary>The levels in order, or a refusal. Level 1 is the most urgent, so the target times may not fall.</summary>
        public static List<TriageLevel> Checked(IEnumerable<TriageLevel> input)
        {
            var levels = input.Where(l => !string.IsNullOrWhiteSpace(l.Name)).OrderBy(l => l.Level)
                .Select(l => l with { Name = ClinicalStore.Required(l.Name, "Name", 60), Description = ClinicalStore.Cut(l.Description, 500) }).ToList();
            if (levels.Count is < 2 or > 9) throw new ClinicalException("A triage scale needs two to nine levels.");
            if (levels.Where((l, i) => l.Level != i + 1).Any()) throw new ClinicalException("Number the levels 1, 2, 3 and so on. Level 1 is the most urgent.");
            if (levels.Select(l => l.Name.ToLowerInvariant()).Distinct().Count() != levels.Count) throw new ClinicalException("Every level needs a name of its own.");
            if (levels.Any(l => l.TargetMinutes is < 0 or > 1440)) throw new ClinicalException("The target time must be from 0 to 1440 minutes.");
            if (levels.Zip(levels.Skip(1)).Any(p => p.Second.TargetMinutes < p.First.TargetMinutes)) throw new ClinicalException("A less urgent level cannot have a shorter target time.");
            if (levels.Any(l => !System.Text.RegularExpressions.Regex.IsMatch(l.Colour ?? "", "^#[0-9a-fA-F]{6}$"))) throw new ClinicalException("Choose a colour for every level.");
            return levels;
        }

        public async Task ProposeAsync(IEnumerable<TriageLevel> input, string? source, string? reason)
        {
            if (!_store.User.IsManager && !_store.User.IsDoctor) throw new ClinicalException("Only a doctor or an administrator can propose a triage scale.");
            var levels = JsonSerializer.Serialize(Checked(input));
            var versions = await _db.TriageScaleVersions.ToListAsync();
            if (versions.Any(v => v.Status == TriageScaleVersion.Draft)) throw new ClinicalException("There is already a draft. Approve or reject it first.");
            await AddAsync(new TriageScaleVersion
            {
                VersionNumber = Next(versions), Levels = levels, CreatedBy = _store.User.Name,
                SourceReference = ClinicalStore.Required(source, "The source of the scale", 500), ChangeReason = ClinicalStore.Required(reason, "The reason for the change", 500)
            });
        }

        private static int Next(List<TriageScaleVersion> versions) => versions.Select(v => v.VersionNumber).DefaultIfEmpty().Max() + 1;

        private async Task AddAsync(TriageScaleVersion version)
        {
            _db.TriageScaleVersions.Add(version);
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { _db.ChangeTracker.Clear(); throw new ClinicalException("Someone else has just changed the triage scale. Reload the page."); }
            await _store.AuditAsync("CREATE", "TriageScale", version.Id, $"Version {version.VersionNumber}: {version.ChangeReason}");
        }

        private async Task<TriageScaleVersion> DraftAsync(int id)
        {
            var version = await _db.TriageScaleVersions.FindAsync(id) ?? throw new ClinicalException("The version was not found.");
            return version.Status == TriageScaleVersion.Draft ? version : throw new ClinicalException("This version has already been decided.");
        }

        public async Task ApproveAsync(int id, string? authority, DateTime? reviewOn, string? note)
        {
            _store.User.RequireDoctor("approve a triage scale");
            var version = await DraftAsync(id);
            if (version.CreatedBy == _store.User.Name) throw new ClinicalException("A different doctor must approve a scale you entered.");
            if (reviewOn == null || reviewOn <= DateTime.Today || reviewOn > DateTime.Today.AddYears(3)) throw new ClinicalException("Enter the date of the next review, within three years.");
            version.ApprovingAuthority = ClinicalStore.Required(authority, "The approving authority", 300);
            version.DecisionNote = ClinicalStore.Cut(note, 1000);
            version.ReviewOn = reviewOn.Value.Date;
            Decide(version, TriageScaleVersion.Approved);
            await _store.InTransactionAsync(async () => { await ApplyAsync(version); await _db.SaveChangesAsync(); });
            await _store.AuditAsync("VALIDATE", "TriageScale", id, $"Version {version.VersionNumber}: {version.ApprovingAuthority}");
        }

        public async Task RejectAsync(int id, string? note)
        {
            _store.User.RequireDoctor("reject a triage scale");
            var version = await DraftAsync(id);
            version.DecisionNote = ClinicalStore.Required(note, "A reason", 1000);
            Decide(version, TriageScaleVersion.Rejected);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REJECT", "TriageScale", id, $"Version {version.VersionNumber}: {version.DecisionNote}");
        }

        /// <summary>Puts an approved earlier scale back at once, as a new version with the approval it already had.</summary>
        public async Task RollBackAsync(int id, string? reason)
        {
            _store.User.RequireDoctor("return to an earlier triage scale");
            var versions = await _db.TriageScaleVersions.ToListAsync();
            var old = versions.FirstOrDefault(v => v.Id == id) ?? throw new ClinicalException("The version was not found.");
            if (old.Status != TriageScaleVersion.Approved) throw new ClinicalException("Only a version that was approved can be put back.");
            if (InUse(versions)?.Id == id) throw new ClinicalException("This version is already in use.");
            var version = new TriageScaleVersion
            {
                VersionNumber = Next(versions), Levels = old.Levels, SourceReference = old.SourceReference, CreatedBy = _store.User.Name, ApprovingAuthority = old.ApprovingAuthority, ReviewOn = old.ReviewOn,
                ChangeReason = ClinicalStore.Cut($"Back to version {old.VersionNumber}: {ClinicalStore.Required(reason, "A reason", 400)}", 500)
            };
            Decide(version, TriageScaleVersion.Approved);
            await _store.InTransactionAsync(async () => { await ApplyAsync(version); await AddAsync(version); });
        }

        private void Decide(TriageScaleVersion version, string status)
        {
            version.Status = status;
            version.DecidedBy = _store.User.Name;
            version.DecidedAt = DateTime.Now;
        }

        /// <summary>
        /// Makes the levels available for triage. A changed level is a new category: patients triaged before keep the
        /// name and the target time that applied to them.
        /// </summary>
        private async Task ApplyAsync(TriageScaleVersion version)
        {
            var categories = await _db.TriageCategories.ToListAsync();
            foreach (var c in categories) c.IsActive = false;
            foreach (var l in Read(version))
            {
                var same = categories.FirstOrDefault(c => c.Level == l.Level && c.Name == l.Name && c.Colour == l.Colour && c.TargetMinutes == l.TargetMinutes && c.Description == l.Description);
                if (same != null) same.IsActive = true;
                else _db.TriageCategories.Add(new TriageCategory { Level = l.Level, Name = l.Name, Colour = l.Colour, TargetMinutes = l.TargetMinutes, Description = l.Description });
            }
        }
    }
}
