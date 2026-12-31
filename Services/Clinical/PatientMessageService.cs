using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Messages between patients (or their carers) and the hospital: who reads which subject, answers, overdue messages.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>A subject of the portal. The first role is told about new messages. Clinical subjects are answered by clinical staff only.</summary>
    public sealed record MessageTopic(string Name, bool Clinical, params string[] Roles);

    public class PatientMessageService
    {
        public const string Users = "SuperAdmin,Admin,Doctor,Nurse,Receptionist,Pharmacist,Accountant";
        public const string HoursKey = "Portal:MessageAnswerHours", EmergencyKey = "Portal:EmergencyNumber";
        public const int UsualHours = 48, MostOpen = 5, MostADay = 20;
        public static readonly MessageTopic[] Topics =
        {
            new("My health", true, "Nurse", "Doctor"),
            new("Medicines", true, "Pharmacist", "Doctor", "Nurse"),
            new("Test results", true, "Doctor", "Nurse"),
            new("Appointments", false, "Receptionist", "Doctor", "Nurse"),
            new("Bills", false, "Accountant", "Receptionist"),
            new("Something else", false, "Receptionist", "Doctor", "Nurse")
        };

        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly PortalAccessService _access;
        private ApplicationDbContext Db => _store.Db;
        private ClinicalUser Me => _store.User;
        public PatientMessageService(ClinicalStore store, ChartService chart, PortalAccessService access)
        {
            _store = store;
            _chart = chart;
            _access = access;
        }

        public static MessageTopic Topic(string? name) => Topics.FirstOrDefault(t => t.Name == name) ?? throw new ClinicalException("Choose what the message is about.");
        public bool MayRead(string topic) => Me.IsManager || Topic(topic).Roles.Any(Me.IsInRole);
        public bool MayAnswer(string topic) => Topic(topic).Roles.Any(Me.IsInRole) || !Topic(topic).Clinical && Me.IsManager;
        public async Task<int> HoursAsync() => Math.Clamp(await _store.IntSettingAsync(HoursKey, UsualHours), 1, 336);
        public async Task<string> EmergencyNumberAsync() => await _store.SettingAsync(EmergencyKey, "000");

        // ── The patient or carer ─────────────────────────────────
        /// <summary>The conversations of this account about this patient. Those of other people about the same patient are not shown.</summary>
        private IQueryable<PatientConversation> Own(string userId, int patientId) => Db.PatientConversations.IgnoreQueryFilters().Where(c => userId != "" && c.WithUserId == userId && c.PatientId == patientId);

        public Task<List<PatientConversation>> OwnListAsync(string userId, int patientId) =>
            Own(userId, patientId).AsNoTracking().Include(c => c.Messages).OrderByDescending(c => c.LastAt).Take(200).ToListAsync();

        /// <summary>One conversation without the notes of the staff.</summary>
        public async Task<PatientConversation?> OwnOneAsync(string userId, int patientId, int id)
        {
            var talk = await Own(userId, patientId).AsNoTracking().Include(c => c.Messages).FirstOrDefaultAsync(c => c.Id == id);
            if (talk == null) return null;
            talk.Messages = talk.Messages.Where(m => m.Kind != PatientMessage.Note).OrderBy(m => m.Id).ToList();
            await MarkAsync(id, PatientMessage.FromStaff, talk.WithName);
            return talk;
        }

        private async Task MarkAsync(int id, string kind, string reader)
        {
            var unread = await Db.PatientMessages.IgnoreQueryFilters().Where(m => m.PatientConversationId == id && m.Kind == kind && m.ReadAt == null).ToListAsync();
            if (unread.Count == 0) return;
            foreach (var m in unread) (m.ReadAt, m.ReadBy) = (DateTime.Now, ClinicalStore.Cut(reader, 256));
            await Db.SaveChangesAsync();
        }

        private async Task RequireRoomAsync(string userId)
        {
            var since = DateTime.Now.AddDays(-1);
            if (await Db.PatientMessages.IgnoreQueryFilters().CountAsync(m => m.SenderUserId == userId && m.Kind == PatientMessage.FromPatient && m.SentAt > since) >= MostADay)
                throw new ClinicalException("You have sent many messages today. Please call the hospital.");
        }

        public async Task<PatientConversation> AskAsync(string userId, int patientId, PortalAccess? carer, int? hospitalId, string? topic, string? subject, string? body, bool noEmergency)
        {
            var about = Topic(topic);
            var title = ClinicalStore.Required(subject, "The subject", 200);
            var text = ClinicalStore.Required(body, "The message", 4000);
            if (!noEmergency) throw new ClinicalException("Confirm that this is not an emergency. In an emergency call the emergency number.");
            if (await Db.PatientConversations.IgnoreQueryFilters().CountAsync(c => c.WithUserId == userId && c.Status == PatientConversation.Open) >= MostOpen)
                throw new ClinicalException($"{MostOpen} of your questions are waiting for an answer already. Please wait, or call the hospital.");
            await RequireRoomAsync(userId);
            var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId && p.IsActive) ?? throw new ClinicalException("The record is closed. Please call the hospital.");
            var name = ClinicalStore.Cut(carer?.CarerName ?? $"{patient.FirstName} {patient.LastName}", 256);
            var now = DateTime.Now;
            var talk = new PatientConversation { PatientId = patientId, HospitalId = hospitalId, Topic = about.Name, Subject = title, WithUserId = userId, WithName = name, WithCarer = carer != null, StartedAt = now, LastAt = now, WaitingSince = now };
            talk.Messages.Add(new PatientMessage { PatientId = patientId, Body = text, SenderUserId = userId, SenderName = name, SentAt = now });
            Db.PatientConversations.Add(talk);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", nameof(PatientConversation), talk.Id, $"Patient {patientId}, {about.Name}{(carer == null ? "" : ", by a carer")}");
            await _store.NotifyRolesAsync("New message from a patient", $"Subject area: {about.Name}. Open Patient Messages.", "PatientMessage", nameof(PatientConversation), talk.Id, about.Roles[0]);
            return talk;
        }

        public async Task WriteAsync(string userId, int patientId, int id, string? body)
        {
            var text = ClinicalStore.Required(body, "The message", 4000);
            var talk = await Own(userId, patientId).FirstOrDefaultAsync(c => c.Id == id) ?? throw new ClinicalException("The conversation was not found.");
            if (talk.Status == PatientConversation.Closed) throw new ClinicalException("This conversation is finished. Please start a new one.");
            await RequireRoomAsync(userId);
            var now = DateTime.Now;
            Db.PatientMessages.Add(new PatientMessage { PatientConversationId = id, PatientId = patientId, Body = text, SenderUserId = userId, SenderName = talk.WithName, SentAt = now });
            (talk.Status, talk.LastAt) = (PatientConversation.Open, now);
            talk.WaitingSince ??= now;
            await Db.SaveChangesAsync();
            if (talk.TakenByUserId.Length > 0) await _store.NotifyUserAsync(talk.TakenByUserId, "A patient wrote again", $"Subject area: {talk.Topic}. Open Patient Messages.", "PatientMessage", nameof(PatientConversation), id);
            else await _store.NotifyRolesAsync("A patient wrote again", $"Subject area: {talk.Topic}. Open Patient Messages.", "PatientMessage", nameof(PatientConversation), id, Topic(talk.Topic).Roles[0]);
        }

        // ── The staff ────────────────────────────────────────────
        private string[] Readable => Topics.Where(t => MayRead(t.Name)).Select(t => t.Name).ToArray();

        public async Task<(List<PatientConversation> Rows, HashSet<int> Confidential)> ListAsync(string? show, string? topic, int? patientId)
        {
            var names = Readable;
            var me = Me.Id;
            var query = Db.PatientConversations.AsNoTracking().Include(c => c.Patient).Where(c => names.Contains(c.Topic));
            if (Topics.Any(t => t.Name == topic)) query = query.Where(c => c.Topic == topic);
            if (patientId > 0) query = query.Where(c => c.PatientId == patientId);
            query = show switch
            {
                "mine" => query.Where(c => c.TakenByUserId == me && c.Status != PatientConversation.Closed),
                "answered" => query.Where(c => c.Status == PatientConversation.Answered),
                "closed" => query.Where(c => c.Status == PatientConversation.Closed),
                "all" => query,
                _ => query.Where(c => c.Status == PatientConversation.Open)
            };
            var rows = await (show is "answered" or "closed" or "all" ? query.OrderByDescending(c => c.LastAt) : query.OrderBy(c => c.WaitingSince ?? c.LastAt)).Take(300).ToListAsync();
            var ids = rows.Select(r => r.PatientId).Distinct().ToList();
            return (rows, (await Db.PatientRestrictions.AsNoTracking().Where(r => r.IsActive && ids.Contains(r.PatientId)).Select(r => r.PatientId).ToListAsync()).ToHashSet());
        }

        public Task<int> WaitingAsync()
        {
            var names = Readable;
            return Db.PatientConversations.CountAsync(c => c.Status == PatientConversation.Open && names.Contains(c.Topic));
        }

        private async Task<PatientConversation> StaffOneAsync(int id, bool answer)
        {
            var talk = await Db.PatientConversations.Include(c => c.Patient).Include(c => c.Messages).FirstOrDefaultAsync(c => c.Id == id);
            if (talk == null || !MayRead(talk.Topic)) throw new ClinicalException("The conversation was not found.");
            await RequireChartAsync(talk.PatientId);
            if (answer && !MayAnswer(talk.Topic)) throw new ClinicalException("Only clinical staff can do this for a clinical subject.");
            return talk;
        }

        private async Task RequireChartAsync(int patientId)
        {
            try { await _chart.RequireAccessAsync(patientId); }
            // The page for emergency access is for people who read charts.
            catch (ChartRestrictedException) when (!Me.IsClinician && !Me.IsManager && !Me.IsInRole("Pharmacist")) { throw new ClinicalException("The chart of this patient is confidential. Ask the people who treat the patient."); }
        }

        public async Task<PatientConversation> OpenAsync(int id)
        {
            var talk = await StaffOneAsync(id, false);
            // Only somebody who could answer turns the message into a read one.
            if (MayAnswer(talk.Topic)) await MarkAsync(id, PatientMessage.FromPatient, Me.Name);
            await _store.AuditAsync("VIEW", nameof(PatientConversation), id, $"Patient {talk.PatientId}");
            return talk;
        }

        /// <summary>The access of the carer a conversation is held with, when it does not work any more.</summary>
        public async Task<string?> WhyNoAnswerAsync(PatientConversation talk)
        {
            if (!talk.WithCarer) return await Db.Users.AnyAsync(u => u.Id == talk.WithUserId && u.IsActive) ? null : "The portal account of the patient is closed. Please call.";
            return (await _access.OfCarerAsync(talk.WithUserId)).Any(a => a.PatientId == talk.PatientId && a.MayMessages) ? null : $"The access of {talk.WithName} has ended or is paused. An answer would not be right here. Talk to the patient directly.";
        }

        private static void RequireSeen(PatientConversation talk, int seen)
        {
            if (talk.Messages.Any(m => m.Id > seen)) throw new ClinicalException("There is a newer message or note. Read it first, then send your text again.");
        }

        public async Task AnswerAsync(int id, int seen, string? body)
        {
            var text = ClinicalStore.Required(body, "The answer", 4000);
            var talk = await StaffOneAsync(id, true);
            RequireSeen(talk, seen);
            if (talk.Status == PatientConversation.Closed) throw new ClinicalException("This conversation is finished. Open it again first.");
            if (await WhyNoAnswerAsync(talk) is { } why) throw new ClinicalException(why);
            Send(talk, text, await PublicNameAsync());
            await Db.SaveChangesAsync();
            await _store.AuditAsync("ANSWER", nameof(PatientConversation), id, $"Patient {talk.PatientId}, {text.Length} characters");
            await TellAsync(talk);
        }

        /// <summary>What a patient sees. Never the name for the sign-in, which is of use to an attacker.</summary>
        private async Task<string> PublicNameAsync()
        {
            var me = await Db.Users.AsNoTracking().Where(u => u.Id == Me.Id).Select(u => new { u.FirstName, u.LastName }).FirstOrDefaultAsync();
            var name = $"{me?.FirstName} {me?.LastName}".Trim();
            return name.Length == 0 ? "Hospital staff" : ClinicalStore.Cut(name, 256);
        }

        private void Send(PatientConversation talk, string text, string name)
        {
            var now = DateTime.Now;
            talk.Messages.Add(new PatientMessage { PatientId = talk.PatientId, Kind = PatientMessage.FromStaff, Body = text, SenderUserId = Me.Id, SenderName = name, SentAt = now });
            (talk.Status, talk.LastAt, talk.WaitingSince, talk.OverdueToldAt) = (PatientConversation.Answered, now, null, null);
            if (talk.TakenByUserId.Length == 0) (talk.TakenByUserId, talk.TakenBy) = (Me.Id, Me.Name);
        }

        // Nothing of the text: the notice may also go out by e-mail or appear on a locked telephone.
        private Task TellAsync(PatientConversation talk) =>
            _store.NotifyUserAsync(talk.WithUserId, "The hospital wrote to you", talk.WithCarer ? "Open People in the portal, choose the person, then open Messages." : "Open Messages in the portal to read it.", "PatientMessage", nameof(PatientConversation), talk.Id);

        /// <summary>The accounts that can be written to: the patient, and carers with this part.</summary>
        public async Task<List<(string UserId, string Name, bool Carer)>> ReachableAsync(int patientId)
        {
            var people = new List<(string, string, bool)>();
            var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId && p.IsActive);
            if (patient == null) return people;
            if (!string.IsNullOrEmpty(patient.UserId) && await Db.Users.AnyAsync(u => u.Id == patient.UserId && u.IsActive)) people.Add((patient.UserId, $"{patient.FirstName} {patient.LastName}".Trim(), false));
            foreach (var a in await Db.PortalAccesses.AsNoTracking().Where(a => a.PatientId == patientId && a.EndedAt == null && a.MayMessages).ToListAsync())
                if (await _access.WhyNotAsync(a) == null && await Db.Users.AnyAsync(u => u.Id == a.CarerUserId && u.IsActive)) people.Add((a.CarerUserId, a.CarerName, true));
            return people;
        }

        public async Task<int> StartAsync(int patientId, string? toUserId, string? topic, string? subject, string? body)
        {
            var about = Topic(topic);
            if (!MayAnswer(about.Name)) throw new ClinicalException("Only clinical staff can do this for a clinical subject.");
            var title = ClinicalStore.Required(subject, "The subject", 200);
            var text = ClinicalStore.Required(body, "The message", 4000);
            await RequireChartAsync(patientId);
            var to = (await ReachableAsync(patientId)).FirstOrDefault(p => p.UserId == toUserId);
            if (to.UserId == null) throw new ClinicalException("Choose who gets the message. The person needs an active portal account.");
            var talk = new PatientConversation { PatientId = patientId, Topic = about.Name, Subject = title, WithUserId = to.UserId, WithName = ClinicalStore.Cut(to.Name, 256), WithCarer = to.Carer };
            Send(talk, text, await PublicNameAsync());
            Db.PatientConversations.Add(talk);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", nameof(PatientConversation), talk.Id, $"Patient {patientId}, {about.Name}, by the hospital");
            await TellAsync(talk);
            return talk.Id;
        }

        private void Remark(PatientConversation talk, string text) =>
            talk.Messages.Add(new PatientMessage { PatientId = talk.PatientId, Kind = PatientMessage.Note, Body = text, SenderUserId = Me.Id, SenderName = Me.Name });

        public async Task NoteAsync(int id, string? body)
        {
            var text = ClinicalStore.Required(body, "The note", 4000);
            Remark(await StaffOneAsync(id, false), text);
            await Db.SaveChangesAsync();
        }

        public async Task TakeAsync(int id, bool take)
        {
            var talk = await StaffOneAsync(id, true);
            if (talk.Status == PatientConversation.Closed) throw new ClinicalException("This conversation is finished.");
            Remark(talk, take ? talk.TakenBy.Length > 0 && talk.TakenByUserId != Me.Id ? $"Taken over from {talk.TakenBy}." : "Taken." : "Given back to everybody.");
            (talk.TakenByUserId, talk.TakenBy) = take ? (Me.Id, Me.Name) : ("", "");
            await Db.SaveChangesAsync();
        }

        /// <summary>A question about health that came as a question about an appointment goes to the people who may answer it.</summary>
        public async Task PassOnAsync(int id, string? topic, string? reason)
        {
            var to = Topic(topic);
            var talk = await StaffOneAsync(id, false);
            if (talk.Status == PatientConversation.Closed) throw new ClinicalException("This conversation is finished.");
            if (talk.Topic == to.Name) throw new ClinicalException("The conversation has this subject area already.");
            // Away from the clinicians only by a clinician: a question about health must not get lost at the desk.
            if (Topic(talk.Topic).Clinical && !to.Clinical && !MayAnswer(talk.Topic)) throw new ClinicalException("Only clinical staff can do this for a clinical subject.");
            Remark(talk, $"Passed on from {talk.Topic} to {to.Name}. {ClinicalStore.Optional(reason, "The reason", 500)}".Trim());
            (talk.Topic, talk.TakenByUserId, talk.TakenBy) = (to.Name, "", "");
            await Db.SaveChangesAsync();
            await _store.AuditAsync("PASS_ON", nameof(PatientConversation), id, to.Name);
            await _store.NotifyRolesAsync("A message from a patient was passed on", $"Subject area: {to.Name}. Open Patient Messages.", "PatientMessage", nameof(PatientConversation), id, to.Roles[0]);
        }

        public async Task CloseAsync(int id, int seen, string? reason)
        {
            var talk = await StaffOneAsync(id, true);
            RequireSeen(talk, seen);
            if (talk.Status == PatientConversation.Closed) throw new ClinicalException("This conversation is finished already.");
            var why = talk.Status == PatientConversation.Open ? ClinicalStore.Required(reason, "The reason why there is no written answer", 500) : ClinicalStore.Optional(reason, "The reason", 500);
            Remark(talk, $"Finished. {why}".Trim());
            (talk.Status, talk.WaitingSince, talk.OverdueToldAt) = (PatientConversation.Closed, null, null);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CLOSE", nameof(PatientConversation), id, why);
        }

        public async Task ReopenAsync(int id)
        {
            var talk = await StaffOneAsync(id, true);
            if (talk.Status != PatientConversation.Closed) throw new ClinicalException("This conversation is not finished.");
            Remark(talk, "Opened again.");
            talk.Status = PatientConversation.Answered;
            await Db.SaveChangesAsync();
        }

        /// <summary>Tells the responsible people once about each question that waits too long.</summary>
        public async Task<int> OverdueAsync(DateTime now)
        {
            var limit = now.AddHours(-await HoursAsync());
            var late = await Db.PatientConversations.IgnoreQueryFilters().Where(c => c.Status == PatientConversation.Open && c.WaitingSince < limit && c.OverdueToldAt == null).Take(100).ToListAsync();
            foreach (var talk in late)
            {
                talk.OverdueToldAt = now;
                await Db.SaveChangesAsync();
                await _store.NotifyRolesAsync("A patient waits for an answer", $"Subject area: {talk.Topic}, since {talk.WaitingSince:dd-MMM HH:mm}. Open Patient Messages.", "PatientMessage", nameof(PatientConversation), talk.Id, Topic(talk.Topic).Roles[0], "Admin");
            }
            return late.Count;
        }
    }
}
