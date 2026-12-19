using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Purpose: Contains application code for PatientPortalService and its related runtime behavior.
namespace MedyxHMS.Services.Implementations
{
    public class PatientPortalService : IPatientPortalService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditService _auditService;
        private readonly IAuthorizationService _authorizationService;

        public PatientPortalService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuditService auditService,
            IAuthorizationService authorizationService)
        {
            _context = context;
            _userManager = userManager;
            _auditService = auditService;
            _authorizationService = authorizationService;
        }

        // Patient Account Management
        public async Task<Patient> RegisterPatientAsync(Patient patient, string password)
        {
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    if (patient.User == null || string.IsNullOrWhiteSpace(patient.User.UserName))
                    {
                        throw new Exception("User name is required.");
                    }

                    // Create application user
                    var user = new ApplicationUser
                    {
                        Id = await GetNextNumericUserIdAsync(),
                        Email = patient.User?.Email,
                        UserName = patient.User?.UserName,
                        PhoneNumber = patient.Phone,
                        FirstLoginDate = DateTime.Now
                    };

                    var normalizedUserName = _userManager.NormalizeName(user.UserName);
                    if (!string.IsNullOrWhiteSpace(normalizedUserName) &&
                        await _userManager.Users.AnyAsync(u => u.NormalizedUserName == normalizedUserName))
                    {
                        throw new Exception("User name already exists.");
                    }

                    var result = await _userManager.CreateAsync(user, password);
                    if (!result.Succeeded)
                    {
                        throw new Exception($"User creation failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    }

                    patient.UserId = user.Id;
                    patient.User = user;
                    patient.CreatedDate = DateTime.Now;
                    patient.IsActive = true;

                    // Assign Patient role
                    var patientRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Patient");
                    if (patientRole != null)
                    {
                        await _userManager.AddToRoleAsync(user, patientRole.Name);
                    }

                    _context.Patients.Add(patient);
                    await _context.SaveChangesAsync();

                    await _auditService.LogActivityAsync(user.Id, "PATIENT_REGISTRATION", "Patient", patient.Id.ToString());

                    await transaction.CommitAsync();
                    return patient;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Patient registration failed: {ex.Message}", ex);
                }
            }
        }

        public async Task<Patient?> GetPatientByIdAsync(string patientId)
        {
            return await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id.ToString() == patientId || p.PatientId == patientId || p.UserId == patientId);
        }

        private async Task<string> GetNextNumericUserIdAsync()
        {
            // ConvertToNumericUserId is a plain C# method and can't be translated to SQL, so the
            // ids must be materialized first and converted client-side before taking the max.
            var userIds = await _userManager.Users.Select(u => u.Id).ToListAsync();
            var maxId = userIds.Count == 0 ? 0 : userIds.Max(ConvertToNumericUserId);

            return (maxId + 1).ToString();
        }

        private static int ConvertToNumericUserId(string? rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId))
                return 0;

            return int.TryParse(rawId, out var numericId) ? numericId : 0;
        }

        public async Task<Patient> UpdatePatientProfileAsync(Patient patient)
        {
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var existingPatient = await _context.Patients
                        .Include(p => p.User)
                        .FirstOrDefaultAsync(p => p.Id == patient.Id);

                    if (existingPatient == null)
                        throw new Exception("Patient not found");

                    existingPatient.FirstName = patient.FirstName;
                    existingPatient.LastName = patient.LastName;
                    existingPatient.Phone = patient.Phone;
                    existingPatient.DateOfBirth = patient.DateOfBirth;
                    existingPatient.Gender = patient.Gender;
                    existingPatient.BloodGroup = patient.BloodGroup;
                    existingPatient.Address = patient.Address;
                    existingPatient.GuardianName = patient.GuardianName;
                    existingPatient.GuardianPhone = patient.GuardianPhone;
                    existingPatient.MaritalStatus = patient.MaritalStatus;
                    existingPatient.Occupation = patient.Occupation;
                    existingPatient.EmergencyContactName = patient.EmergencyContactName;
                    existingPatient.EmergencyContactPhone = patient.EmergencyContactPhone;
                    existingPatient.EmergencyContactRelation = patient.EmergencyContactRelation;

                    _context.Patients.Update(existingPatient);
                    await _context.SaveChangesAsync();

                    await _auditService.LogActivityAsync(existingPatient.UserId, "PROFILE_UPDATE", "Patient", existingPatient.Id.ToString());

                    await transaction.CommitAsync();
                    return existingPatient;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Profile update failed: {ex.Message}", ex);
                }
            }
        }

        public async Task<bool> ChangePatientPasswordAsync(string patientId, string currentPassword, string newPassword)
        {
            var patient = await GetPatientByIdAsync(patientId);
            if (patient == null)
                return false;

            var result = await _userManager.ChangePasswordAsync(patient.User, currentPassword, newPassword);
            if (result.Succeeded)
            {
                await _auditService.LogActivityAsync(patient.UserId, "PASSWORD_CHANGE", "Patient", patientId);
                return true;
            }

            return false;
        }

        public async Task<bool> ResetPatientPasswordAsync(string email, string newPassword)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return false;

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (result.Succeeded)
            {
                await _auditService.LogActivityAsync(user.Id, "PASSWORD_RESET", "Patient", user.Id);
                return true;
            }

            return false;
        }

        // Patient Dashboard
        public async Task<Dictionary<string, object>> GetPatientDashboardDataAsync(string patientId)
        {
            var upcomingCount = await GetUpcomingAppointmentsCountAsync(patientId);
            var pendingBills = await GetPendingBillsCountAsync(patientId);
            var outstandingAmount = await GetTotalOutstandingAmountAsync(patientId);

            return new Dictionary<string, object>
            {
                { "UpcomingAppointments", upcomingCount },
                { "PendingBills", pendingBills },
                { "OutstandingAmount", outstandingAmount },
                { "DashboardUpdated", DateTime.Now }
            };
        }

        public async Task<int> GetUpcomingAppointmentsCountAsync(string patientId)
        {
            return await _context.Appointments
                .Where(a => a.PatientId.ToString() == patientId && a.AppointmentDate > DateTime.Now && a.Status != "Cancelled")
                .CountAsync();
        }

        public async Task<int> GetPendingBillsCountAsync(string patientId)
        {
            return await _context.Bills
                .Where(b => b.PatientId.ToString() == patientId && b.Status != "Paid" && b.Status != "Cancelled" && b.TotalAmount > b.PaidAmount)
                .CountAsync();
        }

        public async Task<decimal> GetTotalOutstandingAmountAsync(string patientId)
        {
            return await _context.Bills
                .Where(b => b.PatientId.ToString() == patientId && b.Status != "Paid" && b.Status != "Cancelled" && b.TotalAmount > b.PaidAmount)
                .SumAsync(b => b.TotalAmount - b.PaidAmount);
        }

        // Patient Appointments
        public async Task<IEnumerable<Appointment>> GetPatientAppointmentsAsync(string patientId, string filter = "all")
        {
            var query = _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => a.PatientId.ToString() == patientId);

            query = filter switch
            {
                "upcoming" => query.Where(a => a.AppointmentDate > DateTime.Now && a.Status != "Cancelled"),
                "past" => query.Where(a => a.AppointmentDate <= DateTime.Now && a.Status != "Cancelled"),
                "cancelled" => query.Where(a => a.Status == "Cancelled"),
                _ => query
            };

            return await query.OrderByDescending(a => a.AppointmentDate).ToListAsync();
        }

        public async Task<Appointment?> GetAppointmentDetailsAsync(string appointmentId)
        {
            return await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.Id.ToString() == appointmentId);
        }

        public async Task<Appointment> BookAppointmentAsync(Appointment appointment)
        {
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    appointment.Status = "Pending";
                    appointment.CreatedDate = DateTime.Now;

                    _context.Appointments.Add(appointment);
                    await _context.SaveChangesAsync();

                    // AuditLogs.UserId is a FK to AspNetUsers.Id, not the Patient.Id - resolve the
                    // patient's linked account before logging (best-effort; skip if unlinked).
                    var bookingUserId = await GetPatientUserIdAsync(appointment.PatientId);
                    if (!string.IsNullOrEmpty(bookingUserId))
                    {
                        await _auditService.LogActivityAsync(bookingUserId, "APPOINTMENT_BOOKED", "Appointment", appointment.Id.ToString());
                    }

                    await transaction.CommitAsync();
                    return appointment;
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Appointment booking failed: {ex.Message}", ex);
                }
            }
        }

        /// <summary>
        /// True when the doctor already has a (not cancelled) appointment at that date and time in any hospital
        /// of the group - the same rule the staff appointment screens use.
        /// </summary>
        public async Task<bool> IsDoctorSlotTakenAsync(int doctorId, DateTime date, TimeSpan time, int? excludeAppointmentId = null)
        {
            var day = date.Date;
            var nextDay = day.AddDays(1);
            return await _context.Appointments.IgnoreQueryFilters().AnyAsync(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= day && a.AppointmentDate < nextDay &&
                a.AppointmentTime == time &&
                a.Status != "Cancelled" &&
                (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value));
        }

        public async Task<bool> RescheduleAppointmentAsync(string appointmentId, DateTime newDate, TimeSpan newTime)
        {
            var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id.ToString() == appointmentId);
            if (appointment == null || !Appointment.IsOpenStatus(appointment.Status))
                return false;

            appointment.AppointmentDate = newDate.Add(newTime);
            appointment.AppointmentTime = newTime;
            appointment.Status = "Rescheduled";

            _context.Appointments.Update(appointment);
            await _context.SaveChangesAsync();

            var rescheduleUserId = await GetPatientUserIdAsync(appointment.PatientId);
            if (!string.IsNullOrEmpty(rescheduleUserId))
            {
                await _auditService.LogActivityAsync(rescheduleUserId, "APPOINTMENT_RESCHEDULED", "Appointment", appointmentId);
            }

            return true;
        }

        public async Task<bool> CancelAppointmentAsync(string appointmentId, string cancelReason)
        {
            var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id.ToString() == appointmentId);
            if (appointment == null || !Appointment.IsOpenStatus(appointment.Status))
                return false;

            appointment.Status = "Cancelled";
            // The earlier notes stay: staff may have written something important there.
            appointment.Notes = $"{appointment.Notes}\nCancelled by patient. Reason: {(string.IsNullOrWhiteSpace(cancelReason) ? "not given" : cancelReason.Trim())}".Trim();

            _context.Appointments.Update(appointment);
            await _context.SaveChangesAsync();

            var cancelUserId = await GetPatientUserIdAsync(appointment.PatientId);
            if (!string.IsNullOrEmpty(cancelUserId))
            {
                await _auditService.LogActivityAsync(cancelUserId, "APPOINTMENT_CANCELLED", "Appointment", appointmentId);
            }

            return true;
        }

        private async Task<string?> GetPatientUserIdAsync(int patientId)
        {
            return await _context.Patients
                .Where(p => p.Id == patientId)
                .Select(p => p.UserId)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Staff>> GetAvailableDoctorsAsync(DateTime date)
        {
            return await _context.Staff
                .Where(s => s.IsActive && s.StaffRoles.Any(sr => sr.Role.Name == "Doctor"))
                .Include(s => s.User)
                .ToListAsync();
        }

        public async Task<List<TimeSpan>> GetAvailableTimeSlotAsync(string doctorId, DateTime date)
        {
            // Generate time slots (e.g., 30-minute intervals from 9 AM to 5 PM)
            var timeSlots = new List<TimeSpan>();
            var startTime = new TimeSpan(9, 0, 0);
            var endTime = new TimeSpan(17, 0, 0);

            for (var time = startTime; time < endTime; time = time.Add(TimeSpan.FromMinutes(30)))
            {
                // Check if slot is already booked
                var isBooked = await _context.Appointments
                    .AnyAsync(a => a.StaffId.ToString() == doctorId && 
                                   a.AppointmentDate.Date == date.Date &&
                                   a.AppointmentDate.TimeOfDay == time &&
                                   a.Status != "Cancelled");

                if (!isBooked)
                {
                    timeSlots.Add(time);
                }
            }

            return timeSlots;
        }

        // Patient Medical Records
        public async Task<IEnumerable<MedicalRecord>> GetPatientMedicalRecordsAsync(string patientId, DateTime? startDate = null, DateTime? endDate = null)
        {
            if (int.TryParse(patientId, out var id))
            {
                await new MedicalRecordService(_context).EnsureRecordsAsync(id);
            }

            var query = _context.MedicalRecords
                .Where(m => m.PatientId.ToString() == patientId);

            if (startDate.HasValue)
                query = query.Where(m => m.RecordDate >= startDate.Value.Date);

            if (endDate.HasValue)
                query = query.Where(m => m.RecordDate < endDate.Value.Date.AddDays(1));

            return await query
                .Include(m => m.Doctor)
                .OrderByDescending(m => m.RecordDate)
                .ToListAsync();
        }

        public async Task<MedicalRecord?> GetMedicalRecordDetailsAsync(string recordId)
        {
            return await _context.MedicalRecords
                .Include(m => m.Doctor)
                .Include(m => m.Patient)
                .FirstOrDefaultAsync(m => m.Id.ToString() == recordId);
        }

        public async Task<IEnumerable<TestResult>> GetPatientTestResultsAsync(string patientId, DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.TestResults
                .Where(t => t.PatientId.ToString() == patientId);

            if (startDate.HasValue)
                query = query.Where(t => t.TestDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.TestDate <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate.Value));

            return await query.OrderByDescending(t => t.TestDate).ToListAsync();
        }

        public async Task<TestResult?> GetTestResultDetailsAsync(string testResultId)
        {
            return await _context.TestResults
                .FirstOrDefaultAsync(t => t.Id.ToString() == testResultId);
        }

        public Task<byte[]> DownloadTestReportAsync(string testResultId)
        {
            // Implementation would depend on how reports are stored
            // This is a placeholder for future implementation
            throw new NotImplementedException("Test report download functionality not yet implemented");
        }

        // Patient Bills and Payments
        public async Task<IEnumerable<Bill>> GetPatientBillsAsync(string patientId, string filter = "all")
        {
            var query = _context.Bills
                .Where(b => b.PatientId.ToString() == patientId);

            // Bills are Unpaid / Partially Paid / Paid; "overdue" means not paid and past the due date.
            var today = DateTime.Today;
            query = filter switch
            {
                "pending" => query.Where(b => b.Status != "Paid" && b.Status != "Cancelled" && b.DueDate >= today),
                "paid" => query.Where(b => b.Status == "Paid"),
                "overdue" => query.Where(b => b.Status != "Paid" && b.Status != "Cancelled" && b.DueDate < today),
                _ => query
            };

            return await query.OrderByDescending(b => b.BillDate).ToListAsync();
        }

        public async Task<Bill?> GetBillDetailsAsync(string billId)
        {
            return await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Payments)
                .Include(b => b.BillItems)
                .FirstOrDefaultAsync(b => b.Id.ToString() == billId);
        }

        public async Task<IEnumerable<Payment>> GetPaymentHistoryAsync(string patientId)
        {
            return await _context.Payments
                .Where(p => p.Bill.PatientId.ToString() == patientId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalOutstandingAsync(string patientId)
        {
            return await _context.Bills
                .Where(b => b.PatientId.ToString() == patientId && (b.Status == "Pending" || b.Status == "Overdue"))
                .SumAsync(b => b.TotalAmount - b.PaidAmount);
        }

        public async Task<int> GetOverdueBillsCountAsync(string patientId)
        {
            return await _context.Bills
                .Where(b => b.PatientId.ToString() == patientId && b.Status == "Overdue")
                .CountAsync();
        }

        // Doctor Information
        // Sources from the Doctors table (int Id) rather than Staff (string ApplicationUser Id):
        // Appointment.DoctorId is an int FK into Doctors, so patient-portal booking must use the
        // same identity space as the staff-side Appointment/Create flow, not the Staff/RBAC one.
        public async Task<IEnumerable<Doctor>> GetAvailableDoctorsForBookingAsync(string departmentFilter = null)
        {
            IQueryable<Doctor> query = _context.Doctors
                .Where(d => d.IsActive)
                .Include(d => d.Department);

            if (!string.IsNullOrEmpty(departmentFilter))
            {
                query = query.Where(d => d.Department != null && d.Department.Name == departmentFilter);
            }

            return await query.OrderBy(d => d.FirstName).ToListAsync();
        }

        public async Task<Doctor?> GetDoctorDetailsAsync(int doctorId)
        {
            return await _context.Doctors
                .Include(d => d.Department)
                .FirstOrDefaultAsync(d => d.Id == doctorId);
        }

        public Task<List<DoctorAvailability>> GetDoctorAvailabilityAsync(string doctorId)
        {
            // This would typically come from a schedule/availability table
            // For now, returning default availability
            var availability = new List<DoctorAvailability>
            {
                new DoctorAvailability { DayOfWeek = "Monday", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Tuesday", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Wednesday", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Thursday", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Friday", StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Saturday", StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(14, 0, 0), IsAvailable = true },
                new DoctorAvailability { DayOfWeek = "Sunday", StartTime = TimeSpan.Zero, EndTime = TimeSpan.Zero, IsAvailable = false }
            };

            return Task.FromResult(availability);
        }

        // Patient Notifications
        public async Task<IEnumerable<Notification>> GetPatientNotificationsAsync(string patientId)
        {
            var patient = await GetPatientByIdAsync(patientId);
            if (patient?.UserId == null)
            {
                return Enumerable.Empty<Notification>();
            }

            var notifications = await _context.SystemNotifications
                .Where(n => n.UserId == patient.UserId)
                .OrderByDescending(n => n.CreatedAtUtc)
                .Take(50)
                .ToListAsync();

            return notifications.Select(n => new Notification
            {
                Id = n.Id.ToString(),
                PatientId = patientId,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                IsRead = n.IsRead,
                CreatedDate = n.CreatedAtUtc,
                RelatedEntityId = n.RelatedEntityId
            });
        }

        public async Task<bool> MarkNotificationAsReadAsync(string notificationId)
        {
            if (!long.TryParse(notificationId, out var id))
                return false;

            var notification = await _context.SystemNotifications.FirstOrDefaultAsync(n => n.Id == id);
            if (notification == null)
                return false;

            notification.IsRead = true;
            notification.ReadAtUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteNotificationAsync(string notificationId)
        {
            if (!long.TryParse(notificationId, out var id))
                return false;

            var notification = await _context.SystemNotifications.FirstOrDefaultAsync(n => n.Id == id);
            if (notification == null)
                return false;

            _context.SystemNotifications.Remove(notification);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
