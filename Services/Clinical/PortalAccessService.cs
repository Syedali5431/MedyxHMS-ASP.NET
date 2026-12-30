using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Purpose: Parents and carers in the portal: who may open which part of whose record, checked at every request.
namespace MedyxHMS.Services.Clinical
{
    public sealed class PortalAccessInput
    {
        public int PatientId { get; set; }
        /// <summary>The patient record of the carer. It leads to the account: every person of the portal has a record.</summary>
        public int CarerPatientId { get; set; }
        public string? Basis { get; set; }
        public string? Evidence { get; set; }
        public bool Checked { get; set; }
        public DateTime? Until { get; set; }
        public bool MayAppointments { get; set; }
        public bool MayRecords { get; set; }
        public bool MayBills { get; set; }
        public bool MayMessages { get; set; }
    }

    public class PortalAccessService
    {
        public const string Granting = "SuperAdmin,Admin", Ending = "SuperAdmin,Admin,Doctor,Nurse,Receptionist";
        /// <summary>From this birthday on young people decide themselves. The hospital sets the age.</summary>
        public const string AgeKey = "Portal:ParentAccessUntilAge", MonthsKey = "Portal:CarerAccessMonths";
        public const int UsualAge = 14, UsualMonths = 12;
        private readonly ClinicalStore _store;
        private ApplicationDbContext Db => _store.Db;
        public PortalAccessService(ClinicalStore store) => _store = store;

        public async Task<int> AgeLimitAsync() => Math.Clamp(await _store.IntSettingAsync(AgeKey, UsualAge), 1, 18);
        public async Task<int> MonthsAsync() => Math.Clamp(await _store.IntSettingAsync(MonthsKey, UsualMonths), 1, 60);

        /// <summary>Why the access does not work at this moment, or null when it does.</summary>
        public async Task<string?> WhyNotAsync(PortalAccess access)
        {
            if (access.EndedAt != null) return "Ended";
            if (access.EndsAt <= DateTime.Now) return "The period is over";
            var patient = await Db.Patients.AsNoTracking().Where(p => p.Id == access.PatientId).Select(p => new { p.IsActive, p.DateOfBirth }).FirstOrDefaultAsync();
            if (patient is not { IsActive: true }) return "The record of the patient is closed";
            if (access.ForChild && patient.DateOfBirth.Date.AddYears(await AgeLimitAsync()) <= DateTime.Today) return "The patient has reached the age limit";
            if (await Db.DeathRecords.IgnoreQueryFilters().AnyAsync(d => d.PatientId == access.PatientId)) return "There is a death record";
            // A confidential chart can be the protection from somebody in the family.
            if (await Db.PatientRestrictions.AnyAsync(r => r.PatientId == access.PatientId && r.IsActive)) return "Paused: the chart is confidential";
            return null;
        }

        public async Task<List<PortalAccess>> OfCarerAsync(string userId)
        {
            var working = new List<PortalAccess>();
            if (userId.Length == 0) return working;
            foreach (var access in await Db.PortalAccesses.AsNoTracking().Include(a => a.Patient).Where(a => a.CarerUserId == userId && a.EndedAt == null).OrderBy(a => a.Patient.FirstName).ToListAsync())
                if (await WhyNotAsync(access) == null) working.Add(access);
            return working;
        }

        public async Task<PortalAccess> GrantAsync(PortalAccessInput input)
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can give access.");
            var patient = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PatientId && p.IsActive) ?? throw new ClinicalException("Choose the patient.");
            var carer = await Db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.CarerPatientId && p.IsActive) ?? throw new ClinicalException("Choose the parent or carer.");
            if (carer.Id == patient.Id) throw new ClinicalException("The patient and the carer are the same person.");
            if (string.IsNullOrEmpty(carer.UserId) || !await Db.Users.AnyAsync(u => u.Id == carer.UserId && u.IsActive)) throw new ClinicalException("The parent or carer has no active portal account yet. Ask the person to register in the portal first.");
            if (carer.DateOfBirth.Date.AddYears(18) > DateTime.Today) throw new ClinicalException("A carer must be at least 18 years old.");
            if (await Db.DeathRecords.IgnoreQueryFilters().AnyAsync(d => d.PatientId == patient.Id)) throw new ClinicalException("There is a death record for this patient.");
            if (await Db.PatientRestrictions.AnyAsync(r => r.PatientId == patient.Id && r.IsActive)) throw new ClinicalException("The chart of this patient is confidential. No access can be given while this is so.");
            var basis = ClinicalStore.OneOf(input.Basis, "Basis", PortalAccess.Bases);
            var evidence = ClinicalStore.Required(input.Evidence, "What was checked", 500);
            if (!input.Checked) throw new ClinicalException("Confirm that you checked the identity and the documents.");
            if (!(input.MayAppointments || input.MayRecords || input.MayBills || input.MayMessages)) throw new ClinicalException("Choose at least one part of the portal.");

            var now = DateTime.Now;
            var limit = await AgeLimitAsync();
            var grown = patient.DateOfBirth.Date.AddYears(limit);
            var ends = input.Until?.Date.AddDays(1);
            if (basis is PortalAccess.Parent or PortalAccess.ChildGuardian)
            {
                if (grown <= DateTime.Today) throw new ClinicalException($"The patient is {limit} or older. Access needs the agreement of the patient or an order.");
                if (ends == null || ends > grown) ends = grown;
            }
            else
            {
                if (basis == PortalAccess.Agreement && grown > DateTime.Today) throw new ClinicalException($"The patient is younger than {limit}. Choose parent or guardian.");
                if (ends == null) throw new ClinicalException("Enter the last day of the access.");
                if (ends > DateTime.Today.AddMonths(await MonthsAsync()).AddDays(1)) throw new ClinicalException($"The access can last {await MonthsAsync()} months at most. Give it again after that.");
            }
            if (ends <= now) throw new ClinicalException("The last day is in the past.");
            if (await Db.PortalAccesses.AnyAsync(a => a.PatientId == patient.Id && a.CarerUserId == carer.UserId && a.EndedAt == null && a.EndsAt > now)) throw new ClinicalException("This person has access already. End it before you give another one.");

            var access = new PortalAccess
            {
                PatientId = patient.Id, CarerUserId = carer.UserId, CarerName = ClinicalStore.Cut($"{carer.FirstName} {carer.LastName}", 256), Basis = basis, Evidence = evidence, EndsAt = ends.Value, GrantedBy = _store.User.Name,
                MayAppointments = input.MayAppointments, MayRecords = input.MayRecords, MayBills = input.MayBills, MayMessages = input.MayMessages
            };
            Db.PortalAccesses.Add(access);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("GRANT", nameof(PortalAccess), access.Id, $"Patient {patient.Id}, account {carer.UserId}, {basis}, {string.Join(", ", access.Parts)}, until {access.EndsAt:yyyy-MM-dd}");
            await _store.NotifyUserAsync(carer.UserId, "You can open the portal for another person", $"Open People in the menu. The access lasts until {access.EndsAt.AddDays(-1):dd MMM yyyy}.", "PortalAccess", nameof(PortalAccess), access.Id);
            if (!string.IsNullOrEmpty(patient.UserId)) await _store.NotifyUserAsync(patient.UserId, "Somebody else can open your portal", $"{access.CarerName} has access now. See People in the menu.", "PortalAccess", nameof(PortalAccess), access.Id);
            return access;
        }

        /// <param name="patientUserId">The signed-in patient who ends an access that rests on the own agreement; null for the staff.</param>
        public async Task EndAsync(int id, string? reason, string? patientUserId = null)
        {
            var access = await Db.PortalAccesses.Include(a => a.Patient).FirstOrDefaultAsync(a => a.Id == id && (patientUserId == null || a.Patient.UserId == patientUserId)) ?? throw new ClinicalException("This access was not found.");
            if (access.EndedAt != null) throw new ClinicalException("This access has ended already.");
            if (patientUserId != null && access.Basis != PortalAccess.Agreement) throw new ClinicalException("This access does not rest on your agreement. Please talk to the hospital.");
            var why = patientUserId == null ? ClinicalStore.Required(reason, "The reason", 500) : "Ended by the patient";
            (access.EndedAt, access.EndedBy, access.EndReason) = (DateTime.Now, patientUserId == null ? _store.User.Name : "Patient (portal)", why);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("END", nameof(PortalAccess), id, why);
            await _store.NotifyUserAsync(access.CarerUserId, "An access to the portal has ended", "You can no longer open the portal for another person.", "PortalAccess", nameof(PortalAccess), id);
        }

        public Task NoteUseAsync(int accessId, string what) => _store.AuditAsync("CARER_ACCESS", nameof(PortalAccess), accessId, ClinicalStore.Cut(what, 400));
        public async Task TouchAsync(int accessId)
        {
            var access = await Db.PortalAccesses.FirstAsync(a => a.Id == accessId);
            access.LastUsedAt = DateTime.Now;
            await Db.SaveChangesAsync();
        }

        /// <summary>Who may open the record of this account now, for the page of the patient.</summary>
        public async Task<List<PortalAccess>> OfPatientAccountAsync(string userId) =>
            await Db.PortalAccesses.AsNoTracking().Where(a => userId != "" && a.Patient.UserId == userId && a.EndedAt == null && a.EndsAt > DateTime.Now).OrderBy(a => a.CarerName).ToListAsync();

        public async Task SaveRulesAsync(int age, int months, int hours, string? emergency)
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can change the rules.");
            if (age is < 1 or > 18) throw new ClinicalException("The age limit must be between 1 and 18 years.");
            if (months is < 1 or > 60) throw new ClinicalException("The access of a carer can last 1 to 60 months.");
            if (hours is < 1 or > 336) throw new ClinicalException("The time for an answer must be between 1 and 336 hours.");
            var number = ClinicalStore.Required(emergency, "The emergency number", 20);
            if (!System.Text.RegularExpressions.Regex.IsMatch(number, "^[0-9 +]+$")) throw new ClinicalException("Enter the emergency number with digits.");
            var values = new Dictionary<string, string> { [AgeKey] = age.ToString(), [MonthsKey] = months.ToString(), [PatientMessageService.HoursKey] = hours.ToString(), [PatientMessageService.EmergencyKey] = number };
            var rows = await Db.Settings.Where(s => values.Keys.Contains(s.Key)).ToListAsync();
            foreach (var (key, value) in values)
            {
                if (rows.FirstOrDefault(r => r.Key == key) is { } row) row.Value = value;
                else Db.Settings.Add(new Setting { Key = key, Value = value, Type = "string", Category = "Portal", Description = "Patient portal", ModifiedBy = _store.User.Name });
            }
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "PortalRules", "settings", $"Age {age}, {months} months, answer in {hours} hours, emergency number {number}");
        }
    }

    /// <summary>Whose record the portal shows in this request: the own one, or that of a person the account cares for.</summary>
    public class PortalPerson
    {
        // With the account: another person who signs in with the same browser starts with the own record.
        private string Key => "PortalAccessId:" + UserId;
        private readonly IHttpContextAccessor _http;
        private readonly ApplicationDbContext _db;
        private readonly PortalAccessService _access;
        private bool _asked;
        private PortalAccess? _acting;
        private List<PortalAccess>? _people;

        public PortalPerson(IHttpContextAccessor http, ApplicationDbContext db, PortalAccessService access)
        {
            _http = http;
            _db = db;
            _access = access;
        }

        private HttpContext Http => _http.HttpContext!;
        public string UserId => Http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        /// <summary>True when an access was chosen that does not work any more. Nothing may then go to the own record by mistake.</summary>
        public bool Lost { get; private set; }

        public async Task<List<PortalAccess>> PeopleAsync() => _people ??= await _access.OfCarerAsync(UserId);

        public async Task<PortalAccess?> ActingAsync()
        {
            if (_asked) return _acting;
            _asked = true;
            if (Http.Session.GetInt32(Key) is not { } id) return null;
            _acting = (await PeopleAsync()).FirstOrDefault(a => a.Id == id);
            Lost = _acting == null;
            return _acting;
        }

        public async Task<int?> PatientIdAsync()
        {
            if (await ActingAsync() is { } acting) return acting.PatientId;
            if (Lost || UserId.Length == 0) return null;
            return await _db.Patients.Where(p => p.UserId == UserId).Select(p => (int?)p.Id).FirstOrDefaultAsync();
        }

        public async Task<bool> OpenAsync(int accessId)
        {
            if ((await PeopleAsync()).All(a => a.Id != accessId)) return false;
            Http.Session.SetInt32(Key, accessId);
            await _access.TouchAsync(accessId);
            await _access.NoteUseAsync(accessId, "Opened");
            return true;
        }

        public void Back() => Http.Session.Remove(Key);
    }

    /// <summary>On every controller of the portal. The part must be one the carer may use; without a part the page belongs to the own account.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class PortalPartAttribute : Attribute, IAsyncActionFilter
    {
        /// <summary>Hidden field of every form: whose page the person was looking at.</summary>
        public const string Field = "portalPerson";
        public const string Home = "/PatientPortal/People";
        public string? Part { get; }
        /// <summary>False where every form carries the number of a record that is checked against the open person anyway.</summary>
        public bool SamePerson { get; set; } = true;
        public PortalPartAttribute(string? part = null) => Part = part;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            var person = http.RequestServices.GetRequiredService<PortalPerson>();
            var acting = await person.ActingAsync();
            var problem = "";
            if (person.Lost)
            {
                person.Back();
                problem = "The access to the other person has ended. You see your own record again.";
            }
            else if (acting != null && Part == null) problem = "This page belongs to your own account. Go back to your own record first.";
            else if (acting != null && !acting.May(Part!)) problem = "The hospital has not opened this part for you.";
            else if (Part != null && SamePerson && HttpMethods.IsPost(http.Request.Method) && (await person.PeopleAsync()).Count > 0)
            {
                // Two windows, two people: what was written for one must not go to the other.
                var meant = http.Request.HasFormContentType ? (await http.Request.ReadFormAsync())[Field].ToString() : "";
                if (meant != (await person.PatientIdAsync()).ToString()) problem = "You have changed to another person in the meantime. Nothing was saved. Check whose record is open and try again.";
            }
            if (problem.Length > 0)
            {
                if (context.Controller is Controller controller) controller.TempData["WarningMessage"] = problem;
                context.Result = new LocalRedirectResult(Home);
                return;
            }
            // The room of a video visit asks every second: only its pages are written down.
            if (acting != null && (SamePerson || HttpMethods.IsGet(http.Request.Method))) await http.RequestServices.GetRequiredService<PortalAccessService>().NoteUseAsync(acting.Id, $"{http.Request.Method} {http.Request.Path}");
            await next();
        }
    }
}
