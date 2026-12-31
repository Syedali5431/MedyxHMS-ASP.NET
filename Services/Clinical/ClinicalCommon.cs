using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Shared building blocks of the clinical services: the acting user, role lists, number generation,
// settings, care-team notifications and errors that are safe to show to the user.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>A problem the user can understand and correct; the message is shown on the page.</summary>
    public class ClinicalException : Exception
    {
        public ClinicalException(string message) : base(message) { }
    }

    /// <summary>The chart is confidential and the user has no emergency access to it at the moment.</summary>
    public sealed class ChartRestrictedException : ClinicalException
    {
        public int PatientId { get; }
        public ChartRestrictedException(int patientId) : base("This chart is confidential. Emergency access with a reason is needed to open it.") => PatientId = patientId;
    }

    public static class ClinicalRoles
    {
        public const string Doctor = "Doctor";
        public const string Nurse = "Nurse";
        /// <summary>Everyone who may read a chart.</summary>
        public const string ChartReaders = "SuperAdmin,Admin,Doctor,Nurse,Pharmacist,LabTechnician,Pathologist,Radiologist";
        public const string Clinicians = "Doctor,Nurse";
        public const string Emergency = "SuperAdmin,Admin,Doctor,Nurse,Receptionist,Staff";
        public const string Ward = "SuperAdmin,Admin,Doctor,Nurse";
        public const string Results = "SuperAdmin,Admin,Doctor,Nurse,LabTechnician,Pathologist,Radiologist";
    }

    /// <summary>The signed-in user, for attribution and role checks inside services.</summary>
    public class ClinicalUser
    {
        private readonly IHttpContextAccessor _http;
        public ClinicalUser(IHttpContextAccessor http) => _http = http;
        private ClaimsPrincipal? Principal => _http.HttpContext?.User;
        public virtual string Id => Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        public virtual string Email => Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.Identity?.Name ?? string.Empty;
        public virtual string Name => Principal?.Identity?.Name ?? "System";
        public virtual bool IsInRole(string role) => Principal?.IsInRole(role) == true;
        public bool IsDoctor => IsInRole(ClinicalRoles.Doctor);
        public bool IsNurse => IsInRole(ClinicalRoles.Nurse);
        public bool IsClinician => IsDoctor || IsNurse;
        public bool IsManager => IsInRole("SuperAdmin") || IsInRole("Admin");
        public string ClinicalRole => IsDoctor ? "Doctor" : IsNurse ? "Nurse" : IsInRole("Pharmacist") ? "Pharmacist" : "Staff";

        public void RequireClinician()
        {
            if (!IsClinician) throw new ClinicalException("Only a doctor or a nurse can do this.");
        }

        public void RequireDoctor(string what)
        {
            if (!IsDoctor) throw new ClinicalException($"Only a doctor can {what}.");
        }
    }

    /// <summary>Data access helpers used by every clinical service.</summary>
    public class ClinicalStore
    {
        private readonly IAuditService _audit;
        private readonly ISystemNotificationService _notifications;
        public ApplicationDbContext Db { get; }
        public ClinicalUser User { get; }

        public ClinicalStore(ApplicationDbContext db, ClinicalUser user, IAuditService audit, ISystemNotificationService notifications)
        {
            Db = db;
            User = user;
            _audit = audit;
            _notifications = notifications;
        }

        public Task AuditAsync(string action, string entity, object id, string details) =>
            _audit.LogActivityAsync(string.IsNullOrEmpty(User.Id) ? null : User.Id, action, entity, id.ToString() ?? "", null, details);

        /// <summary>Runs the work in one transaction; joins the caller's transaction when there is one.</summary>
        public async Task InTransactionAsync(Func<Task> work)
        {
            if (Db.Database.CurrentTransaction != null || !Db.Database.IsRelational())
            {
                await work();
                return;
            }
            await using var transaction = await Db.Database.BeginTransactionAsync();
            await work();
            await transaction.CommitAsync();
        }

        /// <summary>Adds a record whose number is built from its own id, so two people never get the same number.</summary>
        public Task AddNumberedAsync<T>(T entity, string prefix, Action<T, string> setNumber, Func<T, int> id) where T : class =>
            InTransactionAsync(async () =>
            {
                setNumber(entity, "T" + Guid.NewGuid().ToString("N")[..20]);
                Db.Add(entity);
                await Db.SaveChangesAsync();
                setNumber(entity, $"{prefix}-{DateTime.Now:yyMMdd}-{id(entity):D5}");
                await Db.SaveChangesAsync();
            });

        public async Task<string> SettingAsync(string key, string fallback = "")
        {
            var value = await Db.Settings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync();
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        public async Task<int> IntSettingAsync(string key, int fallback) =>
            int.TryParse(await SettingAsync(key), out var v) && v >= 0 ? v : fallback;

        /// <summary>
        /// Notifies the people looking after the patient: the doctor of the open admission or emergency visit and the nurses
        /// assigned today. When nobody can be found, all doctors and nurses are told, so that no safety message is lost.
        /// </summary>
        public async Task NotifyCareTeamAsync(int patientId, string title, string message, string type, string entityType, int entityId, bool includeManagers = false)
        {
            var emails = await Db.IPDAdmissions.IgnoreQueryFilters().Where(a => a.PatientId == patientId && a.Status == "Admitted").Select(a => a.Doctor.Email).ToListAsync();
            emails.AddRange(await Db.EmergencyVisits.IgnoreQueryFilters().Where(v => v.PatientId == patientId && v.DispositionAt == null && v.Doctor != null).Select(v => v.Doctor!.Email).ToListAsync());
            emails = emails.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().ToList();

            var since = DateTime.Today.AddDays(-1);
            var recipients = await Db.Users.Where(u => u.Email != null && emails.Contains(u.Email)).Select(u => u.Id).ToListAsync();
            recipients.AddRange(await Db.NurseAssignments.IgnoreQueryFilters()
                .Where(n => n.IPDAdmission.PatientId == patientId && n.IPDAdmission.Status == "Admitted" && n.ShiftDate >= since)
                .Select(n => n.NurseUserId).ToListAsync());

            foreach (var userId in recipients.Distinct())
                await _notifications.CreateForUserAsync(userId, title, message, type, entityType, entityId.ToString());

            var roles = new List<string>();
            if (recipients.Count == 0) roles.AddRange(new[] { "Doctor", "Nurse" });
            if (includeManagers) roles.AddRange(new[] { "Admin", "SuperAdmin" });
            if (roles.Count > 0)
                await _notifications.NotifyRolesAsync(roles, title, message, type, entityType, entityId.ToString());
        }

        public Task NotifyRolesAsync(string title, string message, string type, string entityType, int entityId, params string[] roles) =>
            _notifications.NotifyRolesAsync(roles, title, message, type, entityType, entityId.ToString());

        public Task NotifyUserAsync(string userId, string title, string message, string type, string entityType, int entityId) =>
            _notifications.CreateForUserAsync(userId, title, message, type, entityType, entityId.ToString());

        // ── Input checks with messages for the user ──
        public static string Cut(string? text, int length)
        {
            var value = text?.Trim() ?? "";
            return value.Length <= length ? value : value[..length];
        }

        public static string Required(string? text, string label, int length)
        {
            var value = text?.Trim() ?? "";
            if (value.Length == 0) throw new ClinicalException($"{label} is needed.");
            if (value.Length > length) throw new ClinicalException($"{label} is too long (at most {length} characters).");
            return value;
        }

        /// <summary>May be empty, but is never cut silently: half an instruction would be dangerous.</summary>
        public static string Optional(string? text, string label, int length) => string.IsNullOrWhiteSpace(text) ? "" : Required(text, label, length);

        public static string OneOf(string? value, string label, params string[] allowed) =>
            allowed.FirstOrDefault(a => a.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ClinicalException($"Choose a valid value for \"{label}\".");
    }
}
