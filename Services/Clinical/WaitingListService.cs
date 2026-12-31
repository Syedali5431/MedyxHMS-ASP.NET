using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Rules of the waiting list: who is next, who gets an offer, what an answer does.
namespace MedyxHMS.Services.Clinical
{
    public sealed class WaitingListInput
    {
        public int PatientId { get; set; }
        public int DepartmentId { get; set; }
        public int? DoctorId { get; set; }
        public string? Urgency { get; set; }
        public DateTime? SeeBy { get; set; }
        public string? Reason { get; set; }
        public string? Availability { get; set; }
        public bool ShortNotice { get; set; }
        /// <summary>Why the urgency or the latest day is changed.</summary>
        public string? Why { get; set; }
    }

    public sealed record FreeTime(int DoctorId, string Doctor, string Department, DateTime StartsAt, int Waiting);
    /// <param name="Obstacle">Why this patient is not asked in the ordinary order; empty when nothing speaks against it.</param>
    public sealed record WaitingCandidate(WaitingListEntry Entry, string Obstacle);

    public class WaitingListService
    {
        public const string Users = "SuperAdmin,Admin,Receptionist,Doctor,Nurse";
        /// <summary>A time that is nearer than this is for patients who can come at short notice.</summary>
        public const int ShortNoticeDays = 2;
        private readonly ClinicalStore _store;
        private readonly PatientSmsService _sms;
        private ApplicationDbContext Db => _store.Db;
        private string Me => _store.User.Name;

        public WaitingListService(ClinicalStore store, PatientSmsService sms)
        {
            _store = store;
            _sms = sms;
        }

        /// <summary>Urgency first, then patients whose latest day has passed, then the longest wait.</summary>
        public static IOrderedEnumerable<WaitingListEntry> InOrder(IEnumerable<WaitingListEntry> entries) =>
            entries.OrderBy(e => Array.IndexOf(WaitingListEntry.Urgencies, e.Urgency)).ThenBy(e => e.SeeBy < DateTime.Today ? 0 : 1).ThenBy(e => e.AddedAt).ThenBy(e => e.Id);

        private static void Note(WaitingListEntry entry, string by, string text) => entry.Events.Add(new WaitingListEvent { By = by, Text = ClinicalStore.Cut(text, 1000) });

        private async Task<WaitingListEntry> EntryAsync(int id) =>
            await Db.WaitingListEntries.Include(e => e.Offers).Include(e => e.Patient).FirstOrDefaultAsync(e => e.Id == id) ?? throw new ClinicalException("This entry of the waiting list was not found.");

        private async Task CheckAsync(WaitingListInput input, int? entryId)
        {
            if (!await Db.Departments.AnyAsync(d => d.Id == input.DepartmentId && d.IsActive)) throw new ClinicalException("Choose the department.");
            if (input.DoctorId != null && !await Db.Doctors.AnyAsync(d => d.Id == input.DoctorId && d.IsActive && d.DepartmentId == input.DepartmentId)) throw new ClinicalException("This doctor does not work in the chosen department.");
            if (input.SeeBy > DateTime.Today.AddYears(5)) throw new ClinicalException("The latest day is too far away.");
            if (await Db.WaitingListEntries.AnyAsync(e => e.Id != entryId && e.PatientId == input.PatientId && e.DepartmentId == input.DepartmentId && e.DoctorId == input.DoctorId && (e.Status == WaitingListEntry.Waiting || e.Status == WaitingListEntry.Offered)))
                throw new ClinicalException("This patient is on the list for this already.");
        }

        private async Task CheckPatientAsync(int patientId)
        {
            if (!await Db.Patients.AnyAsync(p => p.Id == patientId && p.IsActive)) throw new ClinicalException("Choose the patient.");
            if (await Db.DeathRecords.IgnoreQueryFilters().AnyAsync(d => d.PatientId == patientId)) throw new ClinicalException("There is a death record for this patient.");
        }

        public async Task<WaitingListEntry> AddAsync(WaitingListInput input)
        {
            await CheckPatientAsync(input.PatientId);
            await CheckAsync(input, null);
            if (input.SeeBy < DateTime.Today) throw new ClinicalException("The latest day is in the past.");
            var entry = new WaitingListEntry
            {
                PatientId = input.PatientId, DepartmentId = input.DepartmentId, DoctorId = input.DoctorId, Urgency = ClinicalStore.OneOf(input.Urgency, "Urgency", WaitingListEntry.Urgencies), SeeBy = input.SeeBy?.Date,
                Reason = ClinicalStore.Required(input.Reason, "The reason for the appointment", 500), Availability = ClinicalStore.Optional(input.Availability, "When the patient can come", 300), ShortNotice = input.ShortNotice, AddedBy = Me
            };
            Note(entry, Me, $"Added: {entry.Urgency}{(entry.SeeBy == null ? "" : $", latest day {entry.SeeBy:dd-MMM-yyyy}")}");
            Db.WaitingListEntries.Add(entry);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("ADD", nameof(WaitingListEntry), entry.Id, $"Patient {entry.PatientId}, {entry.Urgency}");
            return entry;
        }

        public async Task ChangeAsync(int id, long seen, WaitingListInput input)
        {
            var entry = await EntryAsync(id);
            if (!entry.IsOpen) throw new ClinicalException("This entry is closed.");
            if (entry.ChangedAt.Ticks != seen) throw new ClinicalException("Another person changed this entry in the meantime. Open it again.");
            if (entry.Status == WaitingListEntry.Offered && (input.DepartmentId != entry.DepartmentId || input.DoctorId != entry.DoctorId)) throw new ClinicalException("A time is offered at the moment. Withdraw the offer before you change the department or the doctor.");
            input.PatientId = entry.PatientId;
            await CheckAsync(input, id);
            var urgency = ClinicalStore.OneOf(input.Urgency, "Urgency", WaitingListEntry.Urgencies);
            var (reason, availability) = (ClinicalStore.Required(input.Reason, "The reason for the appointment", 500), ClinicalStore.Optional(input.Availability, "When the patient can come", 300));
            var changes = new List<string>();
            if (urgency != entry.Urgency) changes.Add($"urgency {entry.Urgency} → {urgency}");
            if (input.SeeBy?.Date != entry.SeeBy) changes.Add($"latest day {entry.SeeBy?.ToString("dd-MMM-yyyy") ?? "none"} → {input.SeeBy?.ToString("dd-MMM-yyyy") ?? "none"}");
            // The place in the order is a medical matter: who moves a patient up or down says why.
            var why = changes.Count > 0 ? ClinicalStore.Required(input.Why, "The reason for the change of the urgency or the latest day", 300) : ClinicalStore.Optional(input.Why, "The reason for the change", 300);
            if (input.DepartmentId != entry.DepartmentId || input.DoctorId != entry.DoctorId) changes.Add("department or doctor changed");
            if (reason != entry.Reason) changes.Add("reason for the appointment changed");
            if (availability != entry.Availability || input.ShortNotice != entry.ShortNotice) changes.Add("availability changed");
            if (changes.Count == 0) return;
            (entry.Urgency, entry.SeeBy, entry.DepartmentId, entry.DoctorId, entry.Reason, entry.Availability, entry.ShortNotice, entry.ChangedAt) = (urgency, input.SeeBy?.Date, input.DepartmentId, input.DoctorId, reason, availability, input.ShortNotice, DateTime.Now);
            var text = string.Join(", ", changes) + (why == "" ? "" : $". Reason: {why}");
            Note(entry, Me, "Changed: " + text);
            await SaveOnceAsync();
            await _store.AuditAsync("UPDATE", nameof(WaitingListEntry), id, text);
        }

        private static void Close(WaitingListEntry entry, string status, string reason)
        {
            (entry.Status, entry.CloseReason, entry.ClosedAt, entry.ChangedAt) = (status, reason, DateTime.Now, DateTime.Now);
        }

        public async Task RemoveAsync(int id, string? reason)
        {
            var why = ClinicalStore.Required(reason, "The reason", 500);
            var entry = await EntryAsync(id);
            if (!entry.IsOpen) throw new ClinicalException("This entry is closed already.");
            foreach (var offer in entry.Offers.Where(o => o.Status == WaitingListOffer.Open)) End(offer, WaitingListOffer.Withdrawn, Me, "Taken off the list");
            Close(entry, WaitingListEntry.Removed, why);
            Note(entry, Me, $"Taken off the list: {why}");
            await SaveOnceAsync();
            await _store.AuditAsync("REMOVE", nameof(WaitingListEntry), id, why);
        }

        /// <summary>Back to the old place: the wait counts from the first day.</summary>
        public async Task ReturnAsync(int id, string? reason)
        {
            var why = ClinicalStore.Required(reason, "The reason", 500);
            var entry = await EntryAsync(id);
            if (entry.IsOpen) throw new ClinicalException("This entry is on the list already.");
            if (entry.Status == WaitingListEntry.Booked && await Db.Appointments.AnyAsync(a => a.Id == entry.AppointmentId && a.Status != "Cancelled")) throw new ClinicalException("The appointment still stands. Cancel it first.");
            await CheckPatientAsync(entry.PatientId);
            await CheckAsync(new WaitingListInput { PatientId = entry.PatientId, DepartmentId = entry.DepartmentId, DoctorId = entry.DoctorId }, id);
            (entry.Status, entry.CloseReason, entry.ClosedAt, entry.AppointmentId, entry.ChangedAt) = (WaitingListEntry.Waiting, "", null, null, DateTime.Now);
            Note(entry, Me, $"Back on the list with the old date: {why}");
            await SaveOnceAsync();
            await _store.AuditAsync("RETURN", nameof(WaitingListEntry), id, why);
        }

        // ── Free times ──
        /// <summary>Times that a cancelled appointment has left free and that were not given away since.</summary>
        public async Task<List<FreeTime>> FreeTimesAsync(int days = 60)
        {
            DateTime now = DateTime.Now, until = now.Date.AddDays(days + 1);
            var cancelled = (await Db.Appointments.AsNoTracking().Where(a => a.Status == "Cancelled" && a.AppointmentDate >= now.Date && a.AppointmentDate < until && a.Doctor.IsActive)
                .Select(a => new { a.DoctorId, a.AppointmentDate, a.AppointmentTime, a.Doctor.FirstName, a.Doctor.LastName, a.Doctor.DepartmentId, Department = a.Doctor.Department.Name }).ToListAsync())
                .Select(a => new { a.DoctorId, At = a.AppointmentDate.Date + a.AppointmentTime, Doctor = $"{a.FirstName} {a.LastName}", a.DepartmentId, a.Department }).Where(a => a.At > now).Distinct().ToList();
            if (cancelled.Count == 0) return new();
            var doctors = cancelled.Select(c => c.DoctorId).Distinct().ToList();
            var taken = (await Db.Appointments.IgnoreQueryFilters().AsNoTracking().Where(a => doctors.Contains(a.DoctorId) && a.Status != "Cancelled" && a.AppointmentDate >= now.Date && a.AppointmentDate < until)
                .Select(a => new { a.DoctorId, a.AppointmentDate, a.AppointmentTime }).ToListAsync()).Select(a => (a.DoctorId, a.AppointmentDate.Date + a.AppointmentTime)).ToHashSet();
            taken.UnionWith((await Db.WaitingListOffers.IgnoreQueryFilters().AsNoTracking().Where(o => o.Status == WaitingListOffer.Open && o.AnswerBy > now).Select(o => new { o.DoctorId, o.StartsAt }).ToListAsync()).Select(o => (o.DoctorId, o.StartsAt)));
            var waiting = await Db.WaitingListEntries.AsNoTracking().Where(e => e.Status == WaitingListEntry.Waiting).Select(e => new { e.DepartmentId, e.DoctorId }).ToListAsync();
            return cancelled.Where(c => !taken.Contains((c.DoctorId, c.At))).OrderBy(c => c.At)
                .Select(c => new FreeTime(c.DoctorId, c.Doctor, c.Department, c.At, waiting.Count(w => w.DepartmentId == c.DepartmentId && (w.DoctorId == null || w.DoctorId == c.DoctorId)))).ToList();
        }

        /// <summary>The patients who could take this time, the next one first.</summary>
        public async Task<List<WaitingCandidate>> CandidatesAsync(int doctorId, DateTime startsAt)
        {
            var department = await Db.Doctors.Where(d => d.Id == doctorId && d.IsActive).Select(d => (int?)d.DepartmentId).FirstOrDefaultAsync() ?? throw new ClinicalException("Choose the doctor.");
            var entries = await Db.WaitingListEntries.AsNoTracking().Include(e => e.Patient).Include(e => e.Offers).Include(e => e.Doctor)
                .Where(e => e.Status == WaitingListEntry.Waiting && e.DepartmentId == department && (e.DoctorId == null || e.DoctorId == doctorId) && e.Patient.IsActive).ToListAsync();
            var ids = entries.Select(e => e.PatientId).ToList();
            DateTime day = startsAt.Date, next = day.AddDays(1);
            var busy = (await Db.Appointments.IgnoreQueryFilters().Where(a => ids.Contains(a.PatientId) && a.Status != "Cancelled" && a.AppointmentDate >= day && a.AppointmentDate < next && a.AppointmentTime == startsAt.TimeOfDay).Select(a => a.PatientId).ToListAsync()).ToHashSet();
            var soon = startsAt.Date < DateTime.Today.AddDays(ShortNoticeDays);
            string Obstacle(WaitingListEntry e) =>
                busy.Contains(e.PatientId) ? "Has another appointment at this time"
                : e.Offers.Any(o => o.DoctorId == doctorId && o.StartsAt == startsAt && o.Status is WaitingListOffer.Declined or WaitingListOffer.Expired) ? "Was asked about this time already"
                : soon && !e.ShortNotice ? "Cannot come at short notice" : "";
            return InOrder(entries).Select(e => new WaitingCandidate(e, Obstacle(e))).OrderBy(c => c.Obstacle == "" ? 0 : 1).ToList();
        }

        public static DateTime UsualAnswerBy(DateTime startsAt, DateTime now)
        {
            var (day, before) = (now.AddHours(24), startsAt.AddHours(-2));
            var due = day < before ? day : before;
            return due > now ? new DateTime(due.Year, due.Month, due.Day, due.Hour, due.Minute, 0) : startsAt;
        }

        /// <returns>What the person at the desk has to know: was the patient told, or must somebody call?</returns>
        public async Task<string> OfferAsync(int entryId, int doctorId, DateTime startsAt, DateTime? answerBy, string? passedOver)
        {
            var now = DateTime.Now;
            startsAt = new DateTime(startsAt.Year, startsAt.Month, startsAt.Day, startsAt.Hour, startsAt.Minute, 0);
            if (startsAt <= now || startsAt > now.AddYears(1)) throw new ClinicalException("Choose a time in the future, at most one year from now.");
            var due = answerBy ?? UsualAnswerBy(startsAt, now);
            if (due <= now || due > startsAt) throw new ClinicalException("The answer must be due after now and before the appointment.");
            if (await AppointmentSlots.WhyTakenAsync(Db, doctorId, startsAt, startsAt.TimeOfDay) is { } taken) throw new ClinicalException(taken);
            var candidates = await CandidatesAsync(doctorId, startsAt);
            var chosen = candidates.FirstOrDefault(c => c.Entry.Id == entryId) ?? throw new ClinicalException("This patient does not wait for this doctor any more.");
            if (chosen.Obstacle.StartsWith("Has another")) throw new ClinicalException("The patient has another appointment at this time.");
            var why = ClinicalStore.Optional(passedOver, "The reason", 500);
            if (chosen != candidates[0] && why == "") throw new ClinicalException($"{candidates[0].Entry.Patient.FirstName} {candidates[0].Entry.Patient.LastName} is before this patient. Write down why the time goes to somebody else.");
            await CheckPatientAsync(chosen.Entry.PatientId);

            var entry = await EntryAsync(entryId);
            var offer = new WaitingListOffer { DoctorId = doctorId, StartsAt = startsAt, AnswerBy = due, OfferedBy = Me, PassedOverReason = chosen == candidates[0] ? "" : why };
            entry.Offers.Add(offer);
            (entry.Status, entry.ChangedAt) = (WaitingListEntry.Offered, now);
            Note(entry, Me, $"Offered: {startsAt:dd-MMM-yyyy HH:mm}, answer until {due:dd-MMM HH:mm}{(offer.PassedOverReason == "" ? "" : $". Before patients with an earlier place: {why}")}");
            await SaveOnceAsync();
            await _store.AuditAsync("OFFER", nameof(WaitingListEntry), entryId, $"{startsAt:yyyy-MM-dd HH:mm}, doctor {doctorId}{(offer.PassedOverReason == "" ? "" : $", not the next patient: {why}")}");

            var told = new List<string>();
            if (!string.IsNullOrEmpty(entry.Patient.UserId))
            {
                await _store.NotifyUserAsync(entry.Patient.UserId, "A time is free for you", $"{startsAt:dd MMM yyyy} at {startsAt:HH:mm}. Please answer until {due:dd MMM HH:mm} under Appointments.", "AppointmentOffer", nameof(WaitingListOffer), offer.Id);
                told.Add("portal");
            }
            var noSms = await _sms.OfferAsync(offer, entry.PatientId, entry.HospitalId);
            if (noSms == null) told.Add("SMS");
            offer.ToldBy = told.Count == 0 ? "" : string.Join(", ", told);
            await Db.SaveChangesAsync();
            return noSms == null ? "The time is kept for the patient, who was told by SMS." : $"The time is kept for the patient. Please call: {(string.IsNullOrWhiteSpace(entry.Patient.Phone) ? "no phone number is recorded" : entry.Patient.Phone)}. {noSms}";
        }

        private static void End(WaitingListOffer offer, string status, string by, string note) =>
            (offer.Status, offer.AnsweredAt, offer.AnsweredBy, offer.AnswerNote) = (status, DateTime.Now, by, note);

        /// <param name="patientId">The signed-in patient of the portal; null when a member of staff writes down the answer.</param>
        public async Task<Appointment?> AnswerAsync(int offerId, bool accepted, string? note, int? patientId = null)
        {
            var offers = Db.WaitingListOffers.Include(o => o.WaitingListEntry).Include(o => o.Doctor);
            var offer = patientId == null ? await offers.FirstOrDefaultAsync(o => o.Id == offerId) : await offers.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == offerId && o.WaitingListEntry.PatientId == patientId);
            if (offer == null) throw new ClinicalException("This offer was not found.");
            if (offer.Status != WaitingListOffer.Open || offer.AnswerBy <= DateTime.Now) throw new ClinicalException("This offer has ended. Please ask the hospital for another time.");
            var text = ClinicalStore.Optional(note, "The note", 500);
            var entry = offer.WaitingListEntry;
            var by = patientId == null ? Me : "Patient (portal)";
            Appointment? made = null;
            if (accepted)
            {
                if (await AppointmentSlots.WhyTakenAsync(Db, offer.DoctorId, offer.StartsAt, offer.StartsAt.TimeOfDay, null, offer.Id) is { } taken) throw new ClinicalException(taken);
                DateTime day = offer.StartsAt.Date, next = day.AddDays(1);
                if (await Db.Appointments.IgnoreQueryFilters().AnyAsync(a => a.PatientId == entry.PatientId && a.Status != "Cancelled" && a.AppointmentDate >= day && a.AppointmentDate < next && a.AppointmentTime == offer.StartsAt.TimeOfDay))
                    throw new ClinicalException("There is another appointment at this time.");
                made = new Appointment
                {
                    HospitalId = entry.HospitalId, PatientId = entry.PatientId, DoctorId = offer.DoctorId, AppointmentDate = offer.StartsAt, AppointmentTime = offer.StartsAt.TimeOfDay, Status = "Scheduled",
                    AppointmentType = "Consultation", Priority = entry.Urgency == "Urgent" ? "High" : "Normal", Symptoms = entry.Reason, Notes = "From the waiting list", CreatedBy = by
                };
                entry.Appointment = made;
                Close(entry, WaitingListEntry.Booked, "Accepted an offered time");
            }
            else (entry.Status, entry.ChangedAt) = (WaitingListEntry.Waiting, DateTime.Now);
            End(offer, accepted ? WaitingListOffer.Accepted : WaitingListOffer.Declined, by, text);
            Note(entry, by, $"{(accepted ? "Accepted" : "Declined")}: {offer.StartsAt:dd-MMM-yyyy HH:mm}{(text == "" ? "" : $". {text}")}");
            await SaveOnceAsync();
            await _store.AuditAsync(accepted ? "ACCEPT_OFFER" : "DECLINE_OFFER", nameof(WaitingListEntry), entry.Id, $"{offer.StartsAt:yyyy-MM-dd HH:mm} by {by}");
            if (patientId != null) await _store.NotifyRolesAsync(accepted ? "Offered time accepted" : "Offered time declined", $"{offer.StartsAt:dd MMM yyyy HH:mm}, Dr. {offer.Doctor.Name}. {(accepted ? "The appointment is booked." : "The time is free again.")}", "Appointment", nameof(WaitingListEntry), entry.Id, "Receptionist");
            return made;
        }

        /// <summary>What the patient sees in the portal: open entries with the offer that can still be answered.</summary>
        public Task<List<WaitingListEntry>> OfPatientAsync(int patientId)
        {
            var now = DateTime.Now;
            return Db.WaitingListEntries.IgnoreQueryFilters().AsNoTracking().Include(e => e.Department).Include(e => e.Doctor)
                .Include(e => e.Offers.Where(o => o.Status == WaitingListOffer.Open && o.AnswerBy > now)).ThenInclude(o => o.Doctor)
                .Where(e => e.PatientId == patientId && (e.Status == WaitingListEntry.Waiting || e.Status == WaitingListEntry.Offered)).OrderBy(e => e.AddedAt).ToListAsync();
        }

        private async Task SaveOnceAsync()
        {
            try { await Db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { throw new ClinicalException("Somebody changed this at the same moment. Open the page again."); }
        }

        public async Task<string> WithdrawAsync(int offerId, string? reason)
        {
            var why = ClinicalStore.Required(reason, "The reason", 500);
            var offer = await Db.WaitingListOffers.Include(o => o.WaitingListEntry).ThenInclude(e => e.Patient).FirstOrDefaultAsync(o => o.Id == offerId) ?? throw new ClinicalException("This offer was not found.");
            if (offer.Status != WaitingListOffer.Open) throw new ClinicalException("This offer has ended already.");
            var entry = offer.WaitingListEntry;
            End(offer, WaitingListOffer.Withdrawn, Me, why);
            (entry.Status, entry.ChangedAt) = (WaitingListEntry.Waiting, DateTime.Now);
            Note(entry, Me, $"Offer of {offer.StartsAt:dd-MMM-yyyy HH:mm} withdrawn: {why}");
            await SaveOnceAsync();
            await _store.AuditAsync("WITHDRAW_OFFER", nameof(WaitingListEntry), entry.Id, why);
            if (!string.IsNullOrEmpty(entry.Patient.UserId)) await _store.NotifyUserAsync(entry.Patient.UserId, "The offered time is no longer free", $"{offer.StartsAt:dd MMM yyyy} at {offer.StartsAt:HH:mm}. You keep your place on the waiting list.", "AppointmentOffer", nameof(WaitingListOffer), offer.Id);
            return offer.ToldBy.Contains("SMS") || string.IsNullOrEmpty(entry.Patient.UserId) ? "The offer was withdrawn. Please call the patient." : "The offer was withdrawn.";
        }

        /// <summary>Offers without an answer end; the patient keeps the place and the desk is told.</summary>
        public async Task<int> ExpireAsync()
        {
            var now = DateTime.Now;
            var ended = 0;
            foreach (var id in await Db.WaitingListOffers.IgnoreQueryFilters().Where(o => o.Status == WaitingListOffer.Open && o.AnswerBy <= now).Select(o => o.Id).ToListAsync())
            {
                var offer = await Db.WaitingListOffers.IgnoreQueryFilters().Include(o => o.WaitingListEntry).FirstAsync(o => o.Id == id);
                if (offer.Status != WaitingListOffer.Open) continue;
                var entry = offer.WaitingListEntry;
                End(offer, WaitingListOffer.Expired, "Program", "");
                (entry.Status, entry.ChangedAt) = (WaitingListEntry.Waiting, now);
                Note(entry, "Program", $"No answer to the offer of {offer.StartsAt:dd-MMM-yyyy HH:mm}");
                try { await Db.SaveChangesAsync(); }
                catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); continue; } // answered at this very moment
                ended++;
                await _store.NotifyRolesAsync("No answer from the waiting list", $"The offered time {offer.StartsAt:dd MMM yyyy HH:mm} is free again.", "Appointment", nameof(WaitingListEntry), entry.Id, "Receptionist");
            }
            return ended;
        }
    }
}
