using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Mobile;
using MedyxHMS.Services.Privacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Purpose: The interface of the mobile app. The person comes from the token (MobileSignInMiddleware), never from the request;
// hospital filter, two-step rule, licence and modules have been applied before an action runs.
namespace MedyxHMS.Controllers.Mobile
{
    public sealed record MobileSignInRequest(string? User, string? Password, string? Code, string? Device, string? Platform);
    public sealed record MobileKeyRequest(string? RefreshToken);
    public sealed record MobileHospitalRequest(int HospitalId);
    public sealed record MobileBookingRequest(int DoctorId, int? HospitalId, DateTime When, string? Reason);
    public sealed record MobileReasonRequest(string? Reason);
    public sealed record MobileTaskRequest(bool Done, string? Outcome);
    public sealed record MobileMessageRequest(string? RecipientId, string? Subject, string? Body, int? ReplyTo);

    [ApiController, Authorize]
    [IgnoreAntiforgeryToken] // cookies do not count on these addresses, so a form of another website has nobody to act for
    public abstract class MobileApiController : ControllerBase, IAsyncActionFilter
    {
        protected ApplicationDbContext Db => HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        protected MobileAccess Access => HttpContext.RequestServices.GetRequiredService<MobileAccess>();
        protected IAuditService Audit => HttpContext.RequestServices.GetRequiredService<IAuditService>();
        protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        protected ObjectResult Problem(int status, string error, string message) => StatusCode(status, new { error, message });

        [NonAction]
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var done = await next();
            if (done.ExceptionHandled || done.Exception is not ClinicalException problem) return;
            done.ExceptionHandled = true;
            done.Result = problem is ChartRestrictedException
                ? Problem(403, "confidential", "This chart is confidential. Emergency access is possible on the website only.")
                : Problem(400, "invalid", problem.Message);
        }
    }

    /// <summary>Sign-in, devices, notifications: for patients and staff.</summary>
    [Route("api/mobile/v1")]
    public class MobileController : MobileApiController
    {
        private static object Answer(MobileSignIn s) => new { accessToken = s.Tokens!.AccessToken, expiresIn = s.Tokens.ExpiresInSeconds, refreshToken = s.Tokens.RefreshToken };
        private static int StatusOf(string? error) => error switch { "licence" or "password" or "inactive" => 403, "locked" => 429, _ => 401 };

        [HttpPost("sign-in"), AllowAnonymous]
        public async Task<IActionResult> SignIn(MobileSignInRequest r)
        {
            var result = await Access.SignInAsync(r.User, r.Password, r.Code, r.Device, r.Platform, HttpContext);
            return result.Tokens == null ? Problem(StatusOf(result.Error), result.Error!, result.Message!) : Ok(Answer(result));
        }

        [HttpPost("refresh"), AllowAnonymous]
        public async Task<IActionResult> Refresh(MobileKeyRequest r)
        {
            var result = await Access.RefreshAsync(r.RefreshToken, HttpContext);
            return result.Tokens == null ? Problem(StatusOf(result.Error), result.Error!, result.Message!) : Ok(Answer(result));
        }

        private MobileSession Session => (MobileSession)HttpContext.Items[MobileSignInMiddleware.SessionItem]!;

        [HttpPost("sign-out")]
        public async Task<IActionResult> SignOutHere() { await Access.SignOutDeviceAsync(Session.Id, UserId, UserId); return NoContent(); }

        [HttpGet("me")]
        public async Task<IActionResult> Me([FromServices] IHospitalContext hospital)
        {
            var me = await Db.Users.AsNoTracking().Where(u => u.Id == UserId).Select(u => new { u.FirstName, u.LastName, u.UserName, u.Email }).FirstAsync();
            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToList();
            var staff = roles.Any(r => r != "Patient");
            return Ok(new
            {
                name = $"{me.FirstName} {me.LastName}".Trim() is { Length: > 0 } n ? n : me.UserName, email = me.Email, roles, isStaff = staff, isPatient = roles.Contains("Patient"),
                hospitals = staff ? hospital.AccessibleHospitals.Select(h => new { id = h.Id, name = h.Name }).ToList() : new(), hospitalId = staff ? hospital.ActiveHospitalId : null,
                unread = await Db.SystemNotifications.CountAsync(x => x.UserId == UserId && !x.IsRead)
            });
        }

        [HttpPost("hospital")]
        public async Task<IActionResult> Hospital(MobileHospitalRequest r, [FromServices] IHospitalContext hospital)
        {
            if (hospital.AccessibleHospitals.All(h => h.Id != r.HospitalId)) return Problem(403, "forbidden", "You cannot work in this hospital.");
            var id = Session.Id;
            await Db.MobileSessions.Where(s => s.Id == id).ExecuteUpdateAsync(u => u.SetProperty(s => s.HospitalId, r.HospitalId));
            await Audit.LogActivityAsync(UserId, "SWITCH_HOSPITAL", "Hospital", r.HospitalId.ToString(), null, "Mobile app");
            return NoContent();
        }

        [HttpGet("devices")]
        public async Task<IActionResult> Devices() => Ok((await Access.DevicesAsync(UserId)).Select(d => new { id = d.Id, name = d.DeviceName, platform = d.Platform, since = d.CreatedAt, lastUsed = d.LastUsedAt, isThis = d.Id == Session.Id }));

        [HttpPost("devices/{id:int}/sign-out")]
        public async Task<IActionResult> SignOutDevice(int id) => await Access.SignOutDeviceAsync(id, UserId, UserId) ? NoContent() : Problem(404, "not_found", "The device was not found.");

        [HttpGet("notifications")]
        public async Task<IActionResult> Notifications() =>
            Ok(await Db.SystemNotifications.AsNoTracking().Where(n => n.UserId == UserId).OrderByDescending(n => n.CreatedAtUtc).Take(50)
                .Select(n => new { id = n.Id, title = n.Title, text = n.Message, type = n.Type, isRead = n.IsRead, at = DateTime.SpecifyKind(n.CreatedAtUtc, DateTimeKind.Utc) }).ToListAsync());

        [HttpPost("notifications/{id:long}/read")]
        public async Task<IActionResult> Read(long id, [FromServices] ISystemNotificationService notices) => await notices.MarkAsReadAsync(id, UserId) ? NoContent() : Problem(404, "not_found", "The notice was not found.");

        [HttpPost("notifications/read-all")]
        public async Task<IActionResult> ReadAll([FromServices] ISystemNotificationService notices) { await notices.MarkAllAsReadAsync(UserId); return NoContent(); }
    }

    /// <summary>The own record of a patient. Every query starts from the patient of the token.</summary>
    [Route("api/mobile/v1/patient"), Authorize(Roles = "Patient")]
    public class MobilePatientController : MobileApiController
    {
        private readonly IPatientPortalService _portal;
        private readonly IHospitalContext _hospitals;
        public MobilePatientController(IPatientPortalService portal, IHospitalContext hospitals)
        {
            _portal = portal;
            _hospitals = hospitals;
        }

        private async Task<int> PatientIdAsync()
        {
            var id = await Db.Patients.AsNoTracking().Where(p => p.UserId == UserId && p.IsActive).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            return id ?? throw new ClinicalException("There is no patient record for this account yet. Please ask the hospital.");
        }

        private IQueryable<Appointment> Mine(int patient) => Db.Appointments.AsNoTracking().Where(a => a.PatientId == patient);
        private static object Line(Appointment a, IEnumerable<HospitalOption> hospitals) => new
        {
            id = a.Id, number = a.AppointmentId, when = a.AppointmentDate.Date + a.AppointmentTime, doctor = a.Doctor == null ? "" : $"{a.Doctor.FirstName} {a.Doctor.LastName}".Trim(), specialty = a.Doctor?.Specialization ?? "",
            status = a.Status, reason = a.Symptoms ?? "", hospital = hospitals.FirstOrDefault(h => h.Id == a.HospitalId)?.Name ?? "", canCancel = Appointment.IsOpenStatus(a.Status) && a.AppointmentDate.Date + a.AppointmentTime > DateTime.Now
        };

        [HttpGet("home")]
        public async Task<IActionResult> Home()
        {
            var id = await PatientIdAsync();
            var now = DateTime.Now;
            var next = (await Mine(id).Include(a => a.Doctor).Where(a => a.AppointmentDate >= now.Date && a.Status != "Cancelled" && a.Status != "Completed").OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(10).ToListAsync()).FirstOrDefault(a => a.AppointmentDate.Date + a.AppointmentTime > now);
            var bills = await Db.Bills.AsNoTracking().Where(b => b.PatientId == id && b.PendingAmount > 0 && b.Status != "Cancelled").GroupBy(b => 1).Select(g => new { Count = g.Count(), Sum = g.Sum(b => b.PendingAmount) }).FirstOrDefaultAsync();
            return Ok(new { next = next == null ? null : Line(next, _hospitals.AllHospitals), openBills = bills?.Count ?? 0, openAmount = bills?.Sum ?? 0, unread = await Db.SystemNotifications.CountAsync(n => n.UserId == UserId && !n.IsRead) });
        }

        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            var id = await PatientIdAsync();
            var p = await Db.Patients.AsNoTracking().FirstAsync(x => x.Id == id);
            return Ok(new { number = p.PatientId, name = $"{p.FirstName} {p.LastName}".Trim(), born = p.DateOfBirth, gender = p.Gender, phone = p.Phone, email = p.Email, address = p.Address, bloodGroup = p.BloodGroup });
        }

        [HttpGet("appointments")]
        public async Task<IActionResult> Appointments()
        {
            var id = await PatientIdAsync();
            return Ok((await Mine(id).Include(a => a.Doctor).OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime).Take(100).ToListAsync()).Select(a => Line(a, _hospitals.AllHospitals)));
        }

        [HttpGet("booking")]
        public async Task<IActionResult> Booking() => Ok(new
        {
            doctors = (await _portal.GetAvailableDoctorsForBookingAsync()).Select(d => new { id = d.Id, name = $"{d.FirstName} {d.LastName}".Trim(), specialty = d.Specialization ?? "" }),
            hospitals = _hospitals.AllHospitals.Where(h => h.IsActive).Select(h => new { id = h.Id, name = h.Name })
        });

        [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Appointments)]
        [HttpPost("appointments")]
        public async Task<IActionResult> Book(MobileBookingRequest r)
        {
            var id = await PatientIdAsync();
            if ((await _portal.GetAvailableDoctorsForBookingAsync()).All(d => d.Id != r.DoctorId)) throw new ClinicalException("Please choose a doctor.");
            var open = _hospitals.AllHospitals.Where(h => h.IsActive).ToList();
            if (open.Count > 1 && open.All(h => h.Id != r.HospitalId)) throw new ClinicalException("Please choose the hospital you want to visit.");
            var when = new DateTime(r.When.Year, r.When.Month, r.When.Day, r.When.Hour, r.When.Minute, 0);
            if (when <= DateTime.Now || when > DateTime.Now.AddYears(1)) throw new ClinicalException("Please choose a date and time in the future.");
            var reason = ClinicalStore.Required(r.Reason, "The reason of the visit", 500);
            if (await _portal.IsDoctorSlotTakenAsync(r.DoctorId, when.Date, when.TimeOfDay)) throw new ClinicalException("This doctor is already booked at that time. Please choose another time.");
            var made = await _portal.BookAppointmentAsync(new Appointment
            {
                PatientId = id, DoctorId = r.DoctorId, AppointmentDate = when, AppointmentTime = when.TimeOfDay, Symptoms = reason, Notes = "", Priority = "Normal", HospitalId = open.Count > 1 ? r.HospitalId : _hospitals.DefaultHospitalId
            });
            return Ok(new { id = made.Id, status = made.Status });
        }

        [HttpPost("appointments/{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, MobileReasonRequest r)
        {
            var patient = await PatientIdAsync();
            var row = await Mine(patient).FirstOrDefaultAsync(a => a.Id == id);
            if (row == null) return Problem(404, "not_found", "The appointment was not found.");
            if (row.AppointmentDate.Date + row.AppointmentTime <= DateTime.Now || !await _portal.CancelAppointmentAsync(id.ToString(), ClinicalStore.Cut(r.Reason, 300))) throw new ClinicalException("This appointment can no longer be cancelled.");
            return NoContent();
        }

        [HttpGet("records")]
        public async Task<IActionResult> Records()
        {
            var id = await PatientIdAsync();
            return Ok((await _portal.GetPatientMedicalRecordsAsync(id.ToString())).Take(100).Select(r => new { id = r.Id, date = r.RecordDate, doctor = r.DoctorName ?? "", kind = MedicalRecordService.TypeLabel(r.RecordType), diagnosis = r.Diagnosis ?? "", treatment = r.Treatment ?? "", notes = r.Notes ?? "" }));
        }

        [HttpGet("prescriptions")]
        public async Task<IActionResult> Prescriptions([FromServices] IPrescriptionService prescriptions)
        {
            var id = await PatientIdAsync();
            return Ok((await prescriptions.GetPrescriptionsByPatientAsync(id)).OrderByDescending(p => p.CreatedDate).Take(100).Select(p => new { id = p.Id, date = p.CreatedDate, medicine = p.Medicine?.Name ?? "", dose = p.Dosage ?? "", frequency = p.Frequency ?? "", days = p.Duration, instructions = p.Instructions ?? "" }));
        }

        [HttpGet("results")]
        public async Task<IActionResult> Results([FromServices] ReleasedResults results)
        {
            var id = await PatientIdAsync();
            var labs = (await results.LabsAsync(id)).Select(r => new { id = "lab-" + r.Id, kind = "Laboratory", date = r.ResultDate ?? r.OrderDate, test = r.LabTest?.TestName ?? "", value = $"{r.ResultValue} {(r.ResultValue.Length > 0 ? r.Unit : "")}".Trim(), range = r.NormalRange ?? "", state = string.IsNullOrWhiteSpace(r.Interpretation) ? r.Status : r.Interpretation, notes = r.Notes ?? "" });
            var images = (await results.ImagingAsync(id)).Select(r => new { id = "img-" + r.Id, kind = "Imaging", date = r.ResultDate ?? r.OrderDate, test = r.RadiologyTest?.TestName ?? "", value = r.Impression ?? "", range = "", state = r.Status, notes = r.Findings ?? "" });
            return Ok(labs.Concat(images).OrderByDescending(r => r.date).Take(200));
        }

        [HttpGet("bills")]
        public async Task<IActionResult> Bills()
        {
            var id = await PatientIdAsync();
            return Ok(await Db.Bills.AsNoTracking().Where(b => b.PatientId == id).OrderByDescending(b => b.BillDate).Take(100).Select(b => new { id = b.Id, number = b.BillNumber, date = b.BillDate, due = b.DueDate, total = b.TotalAmount, paid = b.PaidAmount, open = b.PendingAmount, status = b.Status, kind = b.BillType }).ToListAsync());
        }

        [HttpGet("payments")]
        public async Task<IActionResult> Payments()
        {
            var id = await PatientIdAsync();
            return Ok(await Db.Payments.AsNoTracking().Where(p => p.Bill.PatientId == id).OrderByDescending(p => p.PaymentDate).Take(100).Select(p => new { id = p.Id, date = p.PaymentDate, bill = p.Bill.BillNumber, amount = p.Amount, method = p.PaymentMethod }).ToListAsync());
        }
    }

    /// <summary>Daily work of staff: appointments, patients, tasks, assignments, shifts and messages.</summary>
    [Route("api/mobile/v1/staff"), Authorize(Roles = AppRoles.Staff)]
    public class MobileStaffController : MobileApiController
    {
        private Task<bool> MayAsync(string permission) => HttpContext.RequestServices.GetRequiredService<Services.Interfaces.IAuthorizationService>().HasPermissionAsync(UserId, permission);
        private string Mail => User.FindFirstValue(ClaimTypes.Email) ?? "";
        private IQueryable<IPDAdmission> MyStays()
        {
            var since = DateTime.Today.AddDays(-1);
            var (me, mail) = (UserId, Mail);
            return Db.IPDAdmissions.AsNoTracking().Where(a => a.Status == "Admitted" && ((mail != "" && a.Doctor.Email == mail) || Db.NurseAssignments.Any(n => n.IPDAdmissionId == a.Id && n.NurseUserId == me && n.ShiftDate >= since)));
        }

        private IQueryable<Appointment> MyAppointments(DateTime day)
        {
            var query = Db.Appointments.AsNoTracking().Where(a => a.AppointmentDate >= day && a.AppointmentDate < day.AddDays(1));
            if (!User.IsInRole("Doctor")) return query;
            var mail = Mail;
            return query.Where(a => a.Doctor.Email == mail);
        }

        [HttpGet("home")]
        public async Task<IActionResult> Home()
        {
            var me = UserId;
            var patients = MyStays().Select(a => a.PatientId);
            var now = DateTime.Now;
            var shift = await Db.RosterEntries.IgnoreQueryFilters().AsNoTracking().Include(e => e.RosterShift).Where(e => e.StaffId == me && e.ShiftDate >= DateTime.Today).OrderBy(e => e.ShiftDate).ThenBy(e => e.RosterShift.StartTime).FirstOrDefaultAsync();
            return Ok(new
            {
                appointmentsToday = await MayAsync("ViewAppointments") ? await MyAppointments(DateTime.Today).CountAsync(a => a.Status != "Cancelled") : 0, patients = await patients.Distinct().CountAsync(),
                tasks = await Db.CareTasks.CountAsync(t => t.Status == CareTask.Pending && patients.Contains(t.PatientId)), overdue = await Db.CareTasks.CountAsync(t => t.Status == CareTask.Pending && t.DueAt < now && patients.Contains(t.PatientId)),
                messages = await Db.InternalMessages.CountAsync(m => m.RecipientId == me && !m.IsRead && !m.IsDeletedByRecipient), unread = await Db.SystemNotifications.CountAsync(n => n.UserId == me && !n.IsRead),
                nextShift = shift == null ? null : new { date = shift.ShiftDate, name = shift.RosterShift.Name, department = shift.Department }
            });
        }

        [HttpGet("appointments")]
        public async Task<IActionResult> Appointments(DateTime? day)
        {
            if (!await MayAsync("ViewAppointments")) return Problem(403, "forbidden", "You have no right to see appointments.");
            return Ok(await MyAppointments((day ?? DateTime.Today).Date).OrderBy(a => a.AppointmentTime).Take(200)
                .Select(a => new { id = a.Id, time = a.AppointmentTime, patient = a.Patient.FirstName + " " + a.Patient.LastName, patientId = a.PatientId, number = a.Patient.PatientId, doctor = a.Doctor.FirstName + " " + a.Doctor.LastName, status = a.Status, reason = a.Symptoms }).ToListAsync());
        }

        [HttpGet("patients")]
        public async Task<IActionResult> Patients(string? q)
        {
            if (!await MayAsync("Patient.View")) return Problem(403, "forbidden", "You have no right to see patients.");
            var term = q?.Trim() ?? "";
            if (term.Length < 2) return Ok(Array.Empty<object>());
            if (term.Length > 100) throw new ClinicalException("The search text is too long.");
            return Ok(await Db.Patients.AsNoTracking().Where(p => p.IsActive && ((p.FirstName + " " + p.LastName).Contains(term) || p.PatientId.Contains(term) || p.Phone.Contains(term)))
                .OrderBy(p => p.PatientId == term ? 0 : 1).ThenBy(p => p.FirstName).ThenBy(p => p.LastName).Take(20).Select(p => new { id = p.Id, number = p.PatientId, name = p.FirstName + " " + p.LastName, born = p.DateOfBirth, gender = p.Gender }).ToListAsync());
        }

        /// <summary>What matters at the bedside. The whole chart stays on the website.</summary>
        [HttpGet("patients/{id:int}"), Authorize(Roles = ClinicalRoles.ChartReaders)]
        public async Task<IActionResult> Patient(int id, [FromServices] ChartService charts)
        {
            await charts.RequireAccessAsync(id);
            var p = await Db.Patients.AsNoTracking().FirstAsync(x => x.Id == id);
            var vital = await Db.VitalSigns.AsNoTracking().Where(v => v.PatientId == id && !v.IsStruckOut).OrderByDescending(v => v.RecordedAt).FirstOrDefaultAsync();
            var stay = await Db.IPDAdmissions.AsNoTracking().Where(a => a.PatientId == id && a.Status == "Admitted").Select(a => new { ward = a.Bed.Ward.Name, bed = a.Bed.BedNumber, since = a.AdmissionDate, doctor = a.Doctor.FirstName + " " + a.Doctor.LastName, diagnosis = a.Diagnosis }).FirstOrDefaultAsync();
            await Audit.LogActivityAsync(UserId, "VIEW", "PatientChart", id.ToString(), null, "Mobile app");
            return Ok(new
            {
                id = p.Id, number = p.PatientId, name = $"{p.FirstName} {p.LastName}".Trim(), born = p.DateOfBirth, gender = p.Gender, bloodGroup = p.BloodGroup, phone = p.Phone, stay,
                allergies = await Db.PatientAllergies.AsNoTracking().Where(a => a.PatientId == id && a.Status == "Active").OrderBy(a => a.Substance).Select(a => new { substance = a.Substance, reaction = a.Reaction, severity = a.Severity }).ToListAsync(),
                problems = await Db.PatientProblems.AsNoTracking().Where(x => x.PatientId == id && x.Status == "Active").Select(x => x.Description).ToListAsync(),
                medicines = await Db.MedicationOrders.AsNoTracking().Where(m => m.PatientId == id && m.Status == "Active").Select(m => new { name = m.MedicineName, dose = m.Dose, frequency = m.Frequency }).ToListAsync(),
                vitals = vital == null ? null : new { at = vital.RecordedAt, temperature = vital.Temperature, pulse = vital.Pulse, systolic = vital.SystolicBp, diastolic = vital.DiastolicBp, respiration = vital.RespiratoryRate, oxygen = vital.OxygenSaturation }
            });
        }

        [HttpGet("tasks"), Authorize(Roles = ClinicalRoles.Ward)]
        public async Task<IActionResult> Tasks()
        {
            var patients = MyStays().Select(a => a.PatientId);
            var now = DateTime.Now;
            return Ok(await Db.CareTasks.AsNoTracking().Where(t => t.Status == CareTask.Pending && patients.Contains(t.PatientId)).OrderBy(t => t.DueAt).Take(200)
                .Select(t => new { id = t.Id, title = t.Title, due = t.DueAt, isOverdue = t.DueAt < now, priority = t.Priority, patientId = t.PatientId, patient = t.Patient.FirstName + " " + t.Patient.LastName }).ToListAsync());
        }

        [HttpPost("tasks/{id:int}/finish"), Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Finish(int id, MobileTaskRequest r, [FromServices] NursingService nursing) { await nursing.FinishTaskAsync(id, r.Done, r.Outcome); return NoContent(); }

        [HttpGet("assignments"), Authorize(Roles = ClinicalRoles.Ward)]
        public async Task<IActionResult> Assignments()
        {
            var patients = MyStays();
            return Ok(await patients.OrderBy(a => a.Bed.Ward.Name).ThenBy(a => a.Bed.BedNumber).Take(200).Select(a => new
            {
                id = a.Id, patientId = a.PatientId, patient = a.Patient.FirstName + " " + a.Patient.LastName, number = a.Patient.PatientId, ward = a.Bed.Ward.Name, bed = a.Bed.BedNumber, doctor = a.Doctor.FirstName + " " + a.Doctor.LastName,
                tasks = Db.CareTasks.Count(t => t.PatientId == a.PatientId && t.Status == CareTask.Pending)
            }).ToListAsync());
        }

        [HttpGet("shifts")]
        public async Task<IActionResult> Shifts()
        {
            var me = UserId;
            return Ok(await Db.RosterEntries.IgnoreQueryFilters().AsNoTracking().Where(e => e.StaffId == me && e.ShiftDate >= DateTime.Today.AddDays(-1)).OrderBy(e => e.ShiftDate).ThenBy(e => e.RosterShift.StartTime).Take(60)
                .Select(e => new { id = e.Id, date = e.ShiftDate, name = e.RosterShift.Name, from = e.RosterShift.StartTime, to = e.RosterShift.EndTime, department = e.Department, notes = e.Notes }).ToListAsync());
        }

        [HttpGet("messages")]
        public async Task<IActionResult> Messages()
        {
            var me = UserId;
            return Ok(await (from m in Db.InternalMessages.AsNoTracking() where (m.RecipientId == me || m.IsBroadcast) && !m.IsDeletedByRecipient
                             join u in Db.Users on m.SenderId equals u.Id into senders from u in senders.DefaultIfEmpty() orderby m.SentAt descending
                             select new { id = m.Id, @from = u == null ? "" : (u.FirstName + " " + u.LastName).Trim(), subject = m.Subject, at = m.SentAt, isRead = m.IsRead || m.IsBroadcast }).Take(100).ToListAsync());
        }

        [HttpGet("messages/{id:int}")]
        public async Task<IActionResult> Message(int id)
        {
            var me = UserId;
            var m = await Db.InternalMessages.FirstOrDefaultAsync(x => x.Id == id && (x.RecipientId == me || x.SenderId == me || x.IsBroadcast));
            if (m == null) return Problem(404, "not_found", "The message was not found.");
            if (m.RecipientId == me && !m.IsRead) { m.IsRead = true; m.ReadAt = DateTime.Now; await Db.SaveChangesAsync(); }
            var sender = await Db.Users.AsNoTracking().Where(u => u.Id == m.SenderId).Select(u => (u.FirstName + " " + u.LastName).Trim()).FirstOrDefaultAsync();
            return Ok(new { id = m.Id, from = sender ?? "", senderId = m.SenderId, subject = m.Subject, body = m.Body, at = m.SentAt, canReply = m.SenderId != me });
        }

        [HttpGet("colleagues")]
        public async Task<IActionResult> Colleagues(string? q)
        {
            var term = q?.Trim() ?? "";
            if (term.Length is < 2 or > 100) return Ok(Array.Empty<object>());
            var me = UserId;
            return Ok(await StaffUsers().Where(u => u.Id != me && ((u.FirstName + " " + u.LastName).Contains(term) || u.UserName!.Contains(term))).OrderBy(u => u.FirstName).ThenBy(u => u.LastName).Take(20)
                .Select(u => new { id = u.Id, name = (u.FirstName + " " + u.LastName).Trim() == "" ? u.UserName : (u.FirstName + " " + u.LastName).Trim() }).ToListAsync());
        }

        private IQueryable<ApplicationUser> StaffUsers() =>
            Db.Users.AsNoTracking().Where(u => u.IsActive && Db.UserRoles.Any(x => x.UserId == u.Id && Db.Set<Microsoft.AspNetCore.Identity.IdentityRole>().Any(r => r.Id == x.RoleId && r.Name != "Patient")));

        [HttpPost("messages")]
        public async Task<IActionResult> Send(MobileMessageRequest r)
        {
            var me = UserId;
            var subject = ClinicalStore.Required(r.Subject, "The subject", 200);
            var body = r.Body?.Trim() ?? "";
            if (body.Length is 0 or > 4000) throw new ClinicalException("Write a message of at most 4000 characters.");
            if (string.IsNullOrEmpty(r.RecipientId) || r.RecipientId == me || !await StaffUsers().AnyAsync(u => u.Id == r.RecipientId)) throw new ClinicalException("Choose a colleague.");
            if (r.ReplyTo != null && !await Db.InternalMessages.AnyAsync(m => m.Id == r.ReplyTo && (m.RecipientId == me || m.SenderId == me || m.IsBroadcast))) throw new ClinicalException("The message you answer was not found.");
            var message = new InternalMessage { SenderId = me, RecipientId = r.RecipientId, Subject = subject, Body = body, ParentMessageId = r.ReplyTo, SentAt = DateTime.Now };
            Db.InternalMessages.Add(message);
            await Db.SaveChangesAsync();
            await Audit.LogActivityAsync(me, "SEND", "InternalMessage", message.Id.ToString(), null, "Mobile app");
            return Ok(new { id = message.Id });
        }
    }
}
