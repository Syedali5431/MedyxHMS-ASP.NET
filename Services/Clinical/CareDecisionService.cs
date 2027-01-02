using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Decisions about resuscitation and limits of treatment, and advance care documents. Nothing ends by itself:
// a decision whose review is late, or from an earlier stay, still counts and is marked until a doctor looks at it.
namespace MedyxHMS.Services.Clinical
{
    public sealed class ResuscitationInput
    {
        public int PatientId { get; set; }
        public string? Decision { get; set; }
        public string? Goal { get; set; }
        public string? Limits { get; set; }
        public string? Reason { get; set; }
        public string? DiscussedWith { get; set; }
        public string? Discussion { get; set; }
        public DateTime? ReviewOn { get; set; }
    }

    /// <summary>What counts now. Conflict: two records of one patient were put together and their decisions differ.</summary>
    public sealed record ResuscitationStatus(ResuscitationDecision? Current, bool Conflict, bool ReviewLate, bool EarlierStay)
    {
        public bool Refused => Current?.Decision == ResuscitationDecision.DoNotAttempt;
        public bool NeedsDoctor => Conflict || ReviewLate || EarlierStay;
        /// <summary>The notes beside the decision.</summary>
        public string Warning => string.Join(", ", new[] { Conflict ? "two different decisions are recorded" : "", EarlierStay ? "from before this stay" : "", ReviewLate ? "review is late" : "" }.Where(t => t != ""));
    }

    public class CareDecisionService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public CareDecisionService(ClinicalStore store, ChartService chart)
        {
            (_store, _chart) = (store, chart);
            _db = store.Db;
        }

        public static ResuscitationStatus Status(IEnumerable<ResuscitationDecision> decisions, DateTime? admittedAt, DateTime today)
        {
            var open = decisions.Where(d => d.EndedAt == null).OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id).ToList();
            var now = open.FirstOrDefault();
            return new(now, open.Any(d => d.Decision != now!.Decision || d.Goal != now.Goal), now?.ReviewOn < today.Date, now != null && admittedAt != null && now.DecidedAt < admittedAt);
        }

        /// <summary>The status of several patients at once, for lists. Patients without a decision are in it too.</summary>
        public static async Task<Dictionary<int, ResuscitationStatus>> StatusOfAsync(Data.ApplicationDbContext db, IReadOnlyCollection<(int PatientId, DateTime? AdmittedAt)> patients)
        {
            var ids = patients.Select(p => p.PatientId).Distinct().ToList();
            var decisions = (await db.ResuscitationDecisions.AsNoTracking().Where(d => ids.Contains(d.PatientId) && d.EndedAt == null).ToListAsync()).ToLookup(d => d.PatientId);
            return patients.DistinctBy(p => p.PatientId).ToDictionary(p => p.PatientId, p => Status(decisions[p.PatientId], p.AdmittedAt, DateTime.Today));
        }

        public async Task DecideAsync(ResuscitationInput input)
        {
            User.RequireDoctor("decide about resuscitation");
            await _chart.RequireAccessAsync(input.PatientId);
            var d = new ResuscitationDecision
            {
                PatientId = input.PatientId, Decision = ClinicalStore.OneOf(input.Decision, "Resuscitation", ResuscitationDecision.Decisions), Goal = ClinicalStore.OneOf(input.Goal, "Treatment", ResuscitationDecision.Goals),
                Limits = ClinicalStore.Optional(input.Limits, "What is given and what is not", 1000), Reason = ClinicalStore.Required(input.Reason, "The reason", 1000),
                DiscussedWith = ClinicalStore.OneOf(input.DiscussedWith, "Discussed with", ResuscitationDecision.Discussions), Discussion = ClinicalStore.Optional(input.Discussion, "The discussion", 1000),
                ReviewOn = input.ReviewOn?.Date, DecidedByUserId = User.Id, DecidedBy = User.Name
            };
            if (d.Goal == "Selected treatment only" && d.Limits == "") throw new ClinicalException("Write which treatment is given and which is not.");
            if (d.DiscussedWith == ResuscitationDecision.NotDiscussed && d.Discussion == "") throw new ClinicalException("Write why it was not discussed.");
            if (d.DiscussedWith == "Substitute decision maker" && d.Discussion == "") throw new ClinicalException("Write with whom it was discussed.");
            var limited = d.Decision == ResuscitationDecision.DoNotAttempt || d.Goal != ResuscitationDecision.Goals[0];
            if (limited && d.ReviewOn == null) throw new ClinicalException("Enter the day of the next review.");
            if (d.ReviewOn < DateTime.Today || d.ReviewOn > DateTime.Today.AddYears(1)) throw new ClinicalException("The day of the review must be from today to one year ahead.");
            foreach (var old in await _db.ResuscitationDecisions.Where(x => x.PatientId == d.PatientId && x.EndedAt == null).ToListAsync())
                (old.EndedAt, old.EndedBy, old.EndReason) = (DateTime.Now, User.Name, "Replaced by a newer decision.");
            _db.ResuscitationDecisions.Add(d);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "ResuscitationDecision", d.Id, $"Patient {d.PatientId}: {d.Decision}, {d.Goal}");
            await _store.NotifyCareTeamAsync(d.PatientId, "Resuscitation decision changed", "A doctor recorded a decision about resuscitation or treatment. Open the patient's page to read it.", "Clinical", "ResuscitationDecision", d.Id);
        }

        public async Task WithdrawAsync(int id, string? reason)
        {
            User.RequireDoctor("withdraw a decision about resuscitation");
            var d = await _db.ResuscitationDecisions.FindAsync(id) ?? throw new ClinicalException("The decision was not found.");
            await _chart.RequireAccessAsync(d.PatientId);
            if (d.EndedAt != null) throw new ClinicalException("This decision does not count any more.");
            (d.EndReason, d.EndedAt, d.EndedBy) = ("Withdrawn: " + ClinicalStore.Required(reason, "A reason", 480), DateTime.Now, User.Name);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("END", "ResuscitationDecision", id, $"Patient {d.PatientId}: {d.EndReason}");
            await _store.NotifyCareTeamAsync(d.PatientId, "Resuscitation decision withdrawn", "A decision about resuscitation or treatment was withdrawn. Open the patient's page.", "Clinical", "ResuscitationDecision", d.Id);
        }

        public async Task AddDocumentAsync(AdvanceCareDocument input)
        {
            User.RequireClinician();
            await _chart.RequireAccessAsync(input.PatientId);
            var x = new AdvanceCareDocument
            {
                PatientId = input.PatientId, Kind = ClinicalStore.OneOf(input.Kind, "Kind", AdvanceCareDocument.Kinds), PersonName = ClinicalStore.Optional(input.PersonName, "The name", 200), Relationship = ClinicalStore.Optional(input.Relationship, "The relationship", 100),
                Phone = ClinicalStore.Optional(input.Phone, "The phone number", 40), Summary = ClinicalStore.Optional(input.Summary, "The content", 2000), SignedOn = input.SignedOn?.Date, WhereKept = ClinicalStore.Optional(input.WhereKept, "Where it is kept", 300), RecordedBy = User.Name
            };
            if (x.Kind == AdvanceCareDocument.DecisionMaker ? x.PersonName == "" || x.Phone == "" : x.Summary == "") throw new ClinicalException(x.Kind == AdvanceCareDocument.DecisionMaker ? "Enter the name and the phone number of the person who decides for the patient." : "Write what the document says.");
            if (x.SignedOn > DateTime.Today) throw new ClinicalException("The day of the signature cannot be in the future.");
            _db.AdvanceCareDocuments.Add(x);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "AdvanceCareDocument", x.Id, $"Patient {x.PatientId}: {x.Kind}");
        }

        public async Task EndDocumentAsync(int id, string? reason)
        {
            User.RequireClinician();
            var x = await _db.AdvanceCareDocuments.FindAsync(id) ?? throw new ClinicalException("The document was not found.");
            await _chart.RequireAccessAsync(x.PatientId);
            if (x.EndedAt != null) throw new ClinicalException("This document does not count any more.");
            (x.EndReason, x.EndedAt, x.EndedBy) = (ClinicalStore.Required(reason, "A reason", 500), DateTime.Now, User.Name);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("END", "AdvanceCareDocument", id, $"Patient {x.PatientId}: {x.EndReason}");
        }
    }
}
