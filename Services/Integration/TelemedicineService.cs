using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;

// Purpose: Video consultations. Sound and picture go encrypted and directly between the two browsers (WebRTC); this program
// only introduces them to each other. It never receives the call, so it cannot record it.
namespace MedyxHMS.Services.Integration
{
    /// <summary>The messages with which the two browsers find each other. In memory only, gone when the visit ends.</summary>
    public static class VideoRooms
    {
        public const string Patient = "patient", Clinician = "clinician";
        public const int MaxMessage = 65_536;
        private static readonly TimeSpan Presence = TimeSpan.FromSeconds(12);

        private sealed class Room
        {
            public long Last;
            public readonly List<(long Number, string To, string Data)> Messages = new();
            public readonly Dictionary<string, DateTime> Seen = new();
        }

        private static readonly ConcurrentDictionary<int, Room> Rooms = new();

        public static void Send(int id, string from, string data)
        {
            var room = Rooms.GetOrAdd(id, _ => new Room());
            lock (room)
            {
                room.Messages.Add((++room.Last, from == Patient ? Clinician : Patient, data));
                // Only the latest matter: an older offer is out of date.
                if (room.Messages.Count > 40) room.Messages.RemoveRange(0, room.Messages.Count - 40);
            }
        }

        /// <summary>Messages after a number. A page that has just opened (after below zero) starts with the next one.</summary>
        public static (long Last, List<string> Messages, bool OtherIsHere) Read(int id, string me, long after)
        {
            var room = Rooms.GetOrAdd(id, _ => new Room());
            lock (room)
            {
                room.Seen[me] = DateTime.UtcNow;
                return (room.Last, after < 0 ? new() : room.Messages.Where(m => m.To == me && m.Number > after).Select(m => m.Data).ToList(), IsHere(room, me == Patient ? Clinician : Patient));
            }
        }

        private static bool IsHere(Room room, string who) => room.Seen.TryGetValue(who, out var at) && DateTime.UtcNow - at < Presence;
        public static bool IsHere(int id, string who) { if (!Rooms.TryGetValue(id, out var room)) return false; lock (room) return IsHere(room, who); }
        public static void Left(int id, string who) { if (Rooms.TryGetValue(id, out var room)) lock (room) room.Seen.Remove(who); }
        public static void Close(int id) => Rooms.TryRemove(id, out _);
    }

    public sealed record IceServer(string[] Urls, string? Username = null, string? Credential = null);
    public sealed record RoomState(string State, bool Admitted, bool OtherIsHere, long Last, List<string> Messages, int MinutesLeft);

    public class TelemedicineService
    {
        public const string BuiltIn = "MedyxHMS";
        public const string Consent = "I agree to a video consultation. I know that an examination by video has limits, that sound and picture go encrypted between me and the clinician, that this program does not record them, and that I may stop at any time and ask for a visit in person. In an emergency I call the emergency number and do not wait for the video consultation.";
        public static readonly string[] Platforms = { BuiltIn, "Zoom", "Teams", "GoogleMeet", "Custom" };

        private static readonly Dictionary<string, string[]> Steps = new()
        {
            ["Scheduled"] = new[] { "InProgress", "Completed", "Cancelled", "NoShow" },
            ["InProgress"] = new[] { "Completed", "Cancelled" }
        };

        private readonly ApplicationDbContext _db;
        private readonly ClinicalStore _store;
        private ClinicalUser Me => _store.User;

        /// <summary>Set by the portal when a parent or carer has the record of this patient open.</summary>
        public int? CarerFor { get; set; }

        public TelemedicineService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        // ── Planning ─────────────────────────────────────────────
        public Task<List<ApplicationUser>> DoctorsAsync() =>
            _db.Users.AsNoTracking().Where(u => u.IsActive && _db.UserRoles.Any(r => r.UserId == u.Id && _db.Set<Microsoft.AspNetCore.Identity.IdentityRole>().Any(x => x.Id == r.RoleId && x.Name == "Doctor"))).OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ToListAsync();

        public async Task<int> ScheduleAsync(LiveConsultationSession input)
        {
            var doctor = (await DoctorsAsync()).FirstOrDefault(d => d.Id == input.DoctorUserId) ?? throw new ClinicalException("Choose the doctor.");
            var patient = await _db.Patients.FirstOrDefaultAsync(p => p.Id == input.PatientId && p.IsActive) ?? throw new ClinicalException("Choose the patient.");
            if (input.DurationMinutes is < 5 or > 180) throw new ClinicalException("The duration must be between 5 and 180 minutes.");
            if (input.ScheduledAt < DateTime.Now.AddMinutes(-5) || input.ScheduledAt > DateTime.Now.AddYears(1)) throw new ClinicalException("Choose a time in the future.");
            var platform = ClinicalStore.OneOf(input.Platform, "Platform", Platforms);
            var link = input.MeetingLink?.Trim() ?? "";
            if (platform == BuiltIn) (link, input.MeetingId, input.MeetingPassword) = ("", "", "");
            else if (!Uri.TryCreate(link, UriKind.Absolute, out var url) || url.Scheme != "https" || url.UserInfo.Length > 0) throw new ClinicalException("The meeting link must start with https://.");
            var end = input.ScheduledAt.AddMinutes(input.DurationMinutes);
            if (await _db.LiveConsultationSessions.IgnoreQueryFilters().AnyAsync(s => (s.DoctorUserId == doctor.Id || s.PatientId == patient.Id) && (s.Status == "Scheduled" || s.Status == "InProgress") && s.ScheduledAt < end && s.ScheduledAt.AddMinutes(s.DurationMinutes) > input.ScheduledAt))
                throw new ClinicalException("The doctor or the patient already has a video consultation at this time.");
            var session = new LiveConsultationSession
            {
                PatientId = patient.Id, PatientName = $"{patient.FirstName} {patient.LastName}", DoctorUserId = doctor.Id, DoctorName = $"Dr. {doctor.FirstName} {doctor.LastName}", ScheduledAt = input.ScheduledAt, DurationMinutes = input.DurationMinutes,
                Platform = platform, MeetingLink = link, MeetingId = ClinicalStore.Cut(input.MeetingId, 100), MeetingPassword = ClinicalStore.Cut(input.MeetingPassword, 100), Notes = ClinicalStore.Cut(input.Notes, 1000), Status = "Scheduled"
            };
            _db.LiveConsultationSessions.Add(session);
            _db.VideoVisits.Add(new VideoVisit { Session = session });
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "LiveConsultation", session.Id, $"{session.DoctorName}, patient {patient.Id}, {session.ScheduledAt:yyyy-MM-dd HH:mm}, {platform}");
            await TellPatientAsync(patient.Id, "Video consultation planned", $"{session.DoctorName}, {session.ScheduledAt:dd-MMM-yyyy HH:mm}. Open Video Visits to prepare.", session.Id);
            return session.Id;
        }

        private async Task TellPatientAsync(int? patientId, string title, string text, int id)
        {
            var user = await _db.Patients.Where(p => p.Id == patientId).Select(p => p.UserId).FirstOrDefaultAsync();
            if (!string.IsNullOrEmpty(user)) await _store.NotifyUserAsync(user, title, text, "Appointment", "LiveConsultation", id);
        }

        // ── Finding ──────────────────────────────────────────────
        private async Task<VideoVisit> VisitAsync(LiveConsultationSession session)
        {
            var visit = await _db.VideoVisits.FirstOrDefaultAsync(v => v.LiveConsultationSessionId == session.Id);
            if (visit == null) _db.VideoVisits.Add(visit = new VideoVisit { LiveConsultationSessionId = session.Id, Session = session });
            else visit.Session = session;
            return visit;
        }

        /// <summary>The clinician of this visit and nobody else, administrators included.</summary>
        public async Task<VideoVisit> ForClinicianAsync(int id)
        {
            var session = await _db.LiveConsultationSessions.Include(s => s.Patient).FirstOrDefaultAsync(s => s.Id == id);
            if (session == null || Me.Id.Length == 0 || session.DoctorUserId != Me.Id) throw new ClinicalException("This video consultation belongs to another doctor.");
            return await VisitAsync(session);
        }

        /// <summary>The patient's own visit. Somebody else's looks like one that does not exist.</summary>
        public async Task<VideoVisit?> ForPatientAsync(int id)
        {
            var user = Me.Id;
            var session = user.Length == 0 ? null : await _db.LiveConsultationSessions.IgnoreQueryFilters().Include(s => s.Patient).FirstOrDefaultAsync(s => s.Id == id && s.Patient != null && (CarerFor == null ? s.Patient.UserId == user : s.PatientId == CarerFor));
            return session == null ? null : await VisitAsync(session);
        }

        public async Task<List<VideoVisit>> ListForPatientAsync()
        {
            var user = Me.Id;
            var sessions = await _db.LiveConsultationSessions.IgnoreQueryFilters().AsNoTracking().Where(s => s.Patient != null && user != "" && (CarerFor == null ? s.Patient.UserId == user : s.PatientId == CarerFor)).OrderByDescending(s => s.ScheduledAt).Take(100).ToListAsync();
            var ids = sessions.Select(s => s.Id).ToList();
            var visits = await _db.VideoVisits.AsNoTracking().Where(v => ids.Contains(v.LiveConsultationSessionId)).ToDictionaryAsync(v => v.LiveConsultationSessionId);
            return sessions.Select(s => { var v = visits.GetValueOrDefault(s.Id) ?? new VideoVisit { LiveConsultationSessionId = s.Id }; v.Session = s; return v; }).ToList();
        }

        // ── The time in which the room is open ───────────────────
        public async Task<(DateTime From, DateTime To)> WindowAsync(LiveConsultationSession s) =>
            (s.ScheduledAt.AddMinutes(-await _store.IntSettingAsync("Telemedicine:OpenMinutesBefore", 15)), s.ScheduledAt.AddMinutes(s.DurationMinutes + await _store.IntSettingAsync("Telemedicine:CloseMinutesAfter", 30)));

        /// <summary>early, open, closed, ended or cancelled.</summary>
        public async Task<string> StateAsync(LiveConsultationSession s)
        {
            if (s.Status is "Cancelled" or "NoShow") return "cancelled";
            if (s.Status == "Completed") return "ended";
            var (from, to) = await WindowAsync(s);
            return DateTime.Now < from ? "early" : DateTime.Now > to ? "closed" : "open";
        }

        private async Task RequireOpenAsync(LiveConsultationSession s)
        {
            switch (await StateAsync(s))
            {
                case "early": throw new ClinicalException($"The room opens at {(await WindowAsync(s)).From:HH:mm} on {s.ScheduledAt:dd-MMM-yyyy}.");
                case "closed": throw new ClinicalException("The time of this video consultation is over.");
                case "ended": throw new ClinicalException("This video consultation has ended.");
                case "cancelled": throw new ClinicalException("This video consultation was cancelled.");
            }
        }

        // ── Patient ──────────────────────────────────────────────
        public async Task GiveConsentAsync(int id, bool agreed)
        {
            var visit = await ForPatientAsync(id) ?? throw new ClinicalException("The video consultation was not found.");
            if (!agreed) throw new ClinicalException("Please read the text and agree to it, or ask for a visit in person.");
            if (await StateAsync(visit.Session) is not ("open" or "early")) throw new ClinicalException("This video consultation is over.");
            if (visit.ConsentAt != null) return;
            visit.ConsentAt = DateTime.Now;
            visit.ConsentText = Consent;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CONSENT", "LiveConsultation", id, CarerFor == null ? "Video consultation, given by the patient in the portal" : "Video consultation, given in the portal by a parent or carer");
        }

        /// <summary>Lets the patient into the waiting room. For an outside platform this is the moment the link is shown.</summary>
        public async Task<VideoVisit?> ArriveAsync(int id)
        {
            var visit = await ForPatientAsync(id);
            if (visit == null) return null;
            await RequireOpenAsync(visit.Session);
            if (visit.ConsentAt == null) throw new ClinicalException("Please read the information and agree first.");
            if (visit.PatientArrivedAt == null)
            {
                visit.PatientArrivedAt = DateTime.Now;
                await _db.SaveChangesAsync();
                await _store.NotifyUserAsync(visit.Session.DoctorUserId, "Patient in the video waiting room", $"Your video consultation at {visit.Session.ScheduledAt:HH:mm}: the patient is waiting.", "Appointment", "LiveConsultation", id);
            }
            await _store.AuditAsync("JOIN", "LiveConsultation", id, "Patient entered the waiting room");
            return visit;
        }

        // ── Clinician ────────────────────────────────────────────
        public async Task<VideoVisit> JoinAsync(int id)
        {
            var visit = await ForClinicianAsync(id);
            if (visit.Session.Platform != BuiltIn) throw new ClinicalException("This video consultation uses an outside platform. Open its link.");
            await RequireOpenAsync(visit.Session);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("JOIN", "LiveConsultation", id, "Clinician opened the room");
            return visit;
        }

        public async Task AdmitAsync(int id)
        {
            var visit = await ForClinicianAsync(id);
            await RequireOpenAsync(visit.Session);
            if (visit.ConsentAt == null || !VideoRooms.IsHere(id, VideoRooms.Patient)) throw new ClinicalException("The patient is not in the waiting room.");
            if (visit.AdmittedAt != null) return;
            visit.AdmittedAt = DateTime.Now;
            visit.Session.Status = "InProgress";
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ADMIT", "LiveConsultation", id, "");
        }

        public async Task ExtendAsync(int id)
        {
            var visit = await ForClinicianAsync(id);
            await RequireOpenAsync(visit.Session);
            if (visit.Session.DurationMinutes > 165) throw new ClinicalException("A video consultation lasts three hours at most.");
            visit.Session.DurationMinutes += 15;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("EXTEND", "LiveConsultation", id, $"{visit.Session.DurationMinutes} minutes");
        }

        /// <summary>Ends the visit. Only the text written for the patient is shown in the portal, and only if the clinician releases it.</summary>
        public async Task CompleteAsync(int id, string? summary, bool release, DateTime? followUp)
        {
            var visit = await ForClinicianAsync(id);
            var session = visit.Session;
            if (session.Status is "Cancelled" or "NoShow") throw new ClinicalException("This video consultation was cancelled.");
            if (session.ScheduledAt > DateTime.Now.AddMinutes(await _store.IntSettingAsync("Telemedicine:OpenMinutesBefore", 15))) throw new ClinicalException("This video consultation has not taken place yet.");
            if (followUp != null && followUp.Value.Date < DateTime.Today) throw new ClinicalException("The follow-up must be in the future.");
            var text = ClinicalStore.Cut(summary, 2000);
            if (release && text.Length == 0) throw new ClinicalException("Write the summary for the patient first.");
            var first = visit.EndedAt == null;
            if (first) (visit.EndedAt, visit.EndedBy) = (DateTime.Now, Me.Name);
            session.Status = "Completed";
            visit.PatientSummary = text;
            visit.FollowUpOn = followUp?.Date;
            (visit.SummaryReleasedAt, visit.SummaryReleasedBy) = release ? ((DateTime?)DateTime.Now, Me.Name) : (null, "");
            await _db.SaveChangesAsync();
            VideoRooms.Close(id);
            await _store.AuditAsync(first ? "COMPLETE" : "UPDATE", "LiveConsultation", id, $"{(release ? "summary released" : "no summary released")}{(followUp == null ? "" : $", follow-up {followUp:yyyy-MM-dd}")}");
            if (release) await TellPatientAsync(session.PatientId, "Summary of your video consultation", "Your doctor has written a summary for you. Open Video Visits to read it.", id);
        }

        /// <summary>Changes the status by hand: for outside platforms, cancelled and missed visits.</summary>
        public async Task MoveAsync(int id, string? status, string? reason)
        {
            var session = await _db.LiveConsultationSessions.FirstOrDefaultAsync(s => s.Id == id) ?? throw new ClinicalException("The video consultation was not found.");
            var mine = session.DoctorUserId == Me.Id && Me.Id.Length > 0;
            if (!mine && !Me.IsManager && !(status == "Cancelled" && Me.IsInRole("Receptionist"))) throw new ClinicalException("Only the doctor of this consultation or an administrator can do this.");
            if (status == null || !Steps.TryGetValue(session.Status, out var next) || !next.Contains(status)) throw new ClinicalException($"This consultation is {session.Status} and cannot become {ClinicalStore.Cut(status, 20)}.");
            if (status is "NoShow" && session.ScheduledAt > DateTime.Now) throw new ClinicalException("The time of this consultation has not come yet.");
            if (status is "InProgress" && session.Platform == BuiltIn) throw new ClinicalException("Open the room and let the patient in.");
            var visit = await VisitAsync(session);
            if (status == "Cancelled") visit.StatusReason = ClinicalStore.Required(reason, "Reason", 300);
            if (status != "InProgress") (visit.EndedAt, visit.EndedBy) = (DateTime.Now, Me.Name);
            var before = session.Status;
            session.Status = status;
            await _db.SaveChangesAsync();
            if (status != "InProgress") VideoRooms.Close(id);
            await _store.AuditAsync("STATUS", "LiveConsultation", id, $"{before} to {status}. {visit.StatusReason}");
            if (status == "Cancelled") await TellPatientAsync(session.PatientId, "Video consultation cancelled", $"The video consultation on {session.ScheduledAt:dd-MMM-yyyy HH:mm} was cancelled. Please contact us for a new time.", id);
        }

        // ── In the room ──────────────────────────────────────────
        private async Task<VideoVisit?> InRoomAsync(int id, string who) => who == VideoRooms.Patient ? await ForPatientAsync(id) : await ForClinicianAsync(id);

        public async Task<RoomState?> PollAsync(int id, string who, long after)
        {
            if (await InRoomAsync(id, who) is not { } visit) return null;
            var state = await StateAsync(visit.Session);
            var left = (int)Math.Ceiling(((await WindowAsync(visit.Session)).To - DateTime.Now).TotalMinutes);
            if (state != "open" || (who == VideoRooms.Patient && visit.ConsentAt == null)) { VideoRooms.Close(id); return new(state == "open" ? "closed" : state, false, false, 0, new(), 0); }
            var admitted = visit.AdmittedAt != null;
            var (last, messages, here) = VideoRooms.Read(id, who, after);
            // Before the clinician lets the patient in, nothing goes through in either direction.
            return new(state, admitted, here, last, admitted ? messages : new(), left);
        }

        public async Task<bool> SignalAsync(int id, string who, string? data)
        {
            if (await InRoomAsync(id, who) is not { } visit || visit.AdmittedAt == null || await StateAsync(visit.Session) != "open") return false;
            if (string.IsNullOrEmpty(data) || data.Length > VideoRooms.MaxMessage) return false;
            VideoRooms.Send(id, who, data);
            return true;
        }

        public async Task ReportProblemAsync(int id, string who)
        {
            if (await InRoomAsync(id, who) is not { } visit || await StateAsync(visit.Session) != "open" || visit.ConnectionProblems >= 100) return;
            visit.ConnectionProblems++;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CONNECTION", "LiveConsultation", id, $"Interrupted, reported by the {who}");
        }

        public async Task LeaveAsync(int id)
        {
            if (await ForPatientAsync(id) == null) return;
            VideoRooms.Left(id, VideoRooms.Patient);
            await _store.AuditAsync("LEAVE", "LiveConsultation", id, "Patient left the room");
        }

        /// <summary>Helpers for browsers that cannot reach each other directly. The TURN password is valid for a few hours only (the scheme of coturn's "use-auth-secret").</summary>
        public async Task<List<IceServer>> IceServersAsync()
        {
            var servers = new List<IceServer>();
            var stun = await _store.SettingAsync("Telemedicine:StunUrl");
            var turn = await _store.SettingAsync("Telemedicine:TurnUrl");
            var secret = Security.SecretProtector.Unprotect(await _store.SettingAsync("Telemedicine:Turn:Secret")) ?? "";
            if (stun.StartsWith("stun:") || stun.StartsWith("stuns:")) servers.Add(new(new[] { stun }));
            if ((turn.StartsWith("turn:") || turn.StartsWith("turns:")) && secret.Length > 0)
            {
                var user = $"{DateTimeOffset.UtcNow.AddHours(4).ToUnixTimeSeconds()}:{Convert.ToHexString(RandomNumberGenerator.GetBytes(6))}";
                servers.Add(new(new[] { turn }, user, Convert.ToBase64String(HMACSHA1.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(user)))));
            }
            return servers;
        }
    }
}
