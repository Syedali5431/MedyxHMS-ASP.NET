using System.Globalization;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: SMS to patients about appointments: only when the hospital has switched them on, the patient has agreed and the number
// can be used. The texts hold no doctor, department or reason, because anybody who holds the phone can read them.
namespace MedyxHMS.Services.Clinical
{
    public class PatientSmsService
    {
        public const string Switch = "Notification:Sms:AppointmentReminders", CountryCode = "Notification:Sms:CountryCode";
        public const string ReminderTemplate = "Notification:Templates:AppointmentReminder:SmsBody", OfferTemplate = "Notification:Templates:WaitingListOffer:SmsBody";
        public const string DefaultReminder = "{{HospitalName}}: Your appointment is on {{Date}} at {{Time}}. If you cannot come, please call {{SupportPhone}}.";
        public const string DefaultOffer = "{{HospitalName}}: A time on {{Date}} at {{Time}} is free for you. Please answer until {{AnswerBy}} in the patient portal or call {{SupportPhone}}.";
        /// <summary>Nobody is woken: messages leave between these hours only.</summary>
        public const int FirstHour = 8, LastHour = 20;
        private const int MostAttempts = 3;

        private readonly ApplicationDbContext _db;
        private readonly ISmsNotificationProvider _provider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PatientSmsService> _logger;
        internal Func<DateTime> Clock { get; set; } = () => DateTime.Now;

        public PatientSmsService(ApplicationDbContext db, ISmsNotificationProvider provider, IConfiguration configuration, ILogger<PatientSmsService> logger)
        {
            _db = db;
            _provider = provider;
            _configuration = configuration;
            _logger = logger;
        }

        private async Task<string> SettingAsync(string key)
        {
            var value = await _db.Settings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync();
            return (string.IsNullOrWhiteSpace(value) ? _configuration[key] : value)?.Trim() ?? "";
        }

        private async Task<bool> IsOnAsync(string key) => bool.TryParse(await SettingAsync(key), out var on) && on;

        /// <summary>Are SMS about appointments switched on, and does the provider really send?</summary>
        public async Task<bool> IsReadyAsync()
        {
            if (!await IsOnAsync("EnableSMSNotifications") || !await IsOnAsync(Switch)) return false;
            var provider = (await SettingAsync("Notification:Sms:Provider")).Equals("AfricaTalking", StringComparison.OrdinalIgnoreCase) ? "AfricaTalking" : "Twilio";
            return await IsOnAsync($"Notification:Sms:{provider}:EnableLiveSend");
        }

        // ── The patient's choice ──
        public Task<PatientSmsChoice?> ChoiceAsync(int patientId) =>
            _db.PatientSmsChoices.AsNoTracking().Where(c => c.PatientId == patientId).OrderByDescending(c => c.RecordedAt).ThenByDescending(c => c.Id).FirstOrDefaultAsync();

        public async Task<bool> SaveChoiceAsync(int patientId, bool allowed, string how, string by)
        {
            if ((await ChoiceAsync(patientId))?.Allowed == allowed) return false;
            _db.PatientSmsChoices.Add(new PatientSmsChoice { PatientId = patientId, Allowed = allowed, How = how, RecordedBy = by });
            await _db.SaveChangesAsync();
            return true;
        }

        /// <summary>The number with its country, as the providers need it. Null when the country is not known.</summary>
        public static string? International(string? phone, string? countryCode)
        {
            var text = Regex.Replace(phone ?? "", @"[\s().\-/]", "");
            var country = Regex.Replace(countryCode ?? "", @"\D", "");
            if (text.StartsWith("00")) text = "+" + text[2..];
            else if (text.StartsWith('0') && country.Length > 0) text = "+" + country + text[1..];
            return Regex.IsMatch(text, @"^\+[1-9][0-9]{7,14}$") ? text : null;
        }

        /// <summary>Why this patient gets no SMS, or null when one can be sent.</summary>
        public async Task<string?> WhyNotAsync(int patientId)
        {
            if (!await IsReadyAsync()) return "SMS about appointments are switched off.";
            var choice = await ChoiceAsync(patientId);
            if (choice?.Allowed != true) return choice == null ? "The patient was not asked about SMS yet." : "The patient does not want SMS.";
            var phone = await _db.Patients.Where(p => p.Id == patientId).Select(p => p.Phone).FirstOrDefaultAsync();
            return International(phone, await SettingAsync(CountryCode)) == null ? "The phone number cannot be used for SMS." : null;
        }

        // ── Sending ──
        /// <returns>True when the provider has accepted the message, now or earlier.</returns>
        private async Task<bool> SendAsync(string key, string kind, int patientId, int? hospitalId, string phone, DateTime at, string template, string fallback, DateTime? answerBy = null)
        {
            var row = await _db.AppointmentSms.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.MessageKey == key);
            if (row != null && (row.Status != AppointmentSms.Failed || row.Attempts >= MostAttempts)) return row.Status == AppointmentSms.Sent;
            if (row == null) _db.AppointmentSms.Add(row = new AppointmentSms { MessageKey = key, Kind = kind, PatientId = patientId, HospitalId = hospitalId, AppointmentAt = at });
            row.Status = AppointmentSms.Sending;
            row.Attempts++;
            row.LastTriedAt = DateTime.Now;
            // Saved before sending: a second server finds the row, and nobody gets the same message twice.
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { _db.Entry(row).State = EntityState.Detached; return false; }

            var sent = false;
            try
            {
                var hospital = await _db.Hospitals.IgnoreQueryFilters().AsNoTracking().Where(h => h.Id == hospitalId).Select(h => new { h.Name, h.Phone }).FirstOrDefaultAsync();
                var text = await SettingAsync(template);
                if (text.Length == 0) text = fallback;
                var support = await SettingAsync("PublicSitePhone");
                foreach (var (token, value) in new[] { ("HospitalName", hospital?.Name ?? "MedyxHMS"), ("SupportPhone", string.IsNullOrWhiteSpace(hospital?.Phone) ? support : hospital.Phone),
                    ("Date", at.ToString("d MMM yyyy", CultureInfo.InvariantCulture)), ("Time", at.ToString("HH:mm", CultureInfo.InvariantCulture)), ("AnswerBy", answerBy?.ToString("d MMM HH:mm", CultureInfo.InvariantCulture) ?? "") })
                    text = text.Replace("{{" + token + "}}", value, StringComparison.OrdinalIgnoreCase);
                sent = await _provider.SendAsync(phone, text);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "SMS {Key} could not be sent", key); }
            row.Status = sent ? AppointmentSms.Sent : AppointmentSms.Failed;
            await _db.SaveChangesAsync();
            return sent;
        }

        /// <returns>Null when the SMS was sent, otherwise the reason why the patient must be called.</returns>
        public async Task<string?> OfferAsync(WaitingListOffer offer, int patientId, int? hospitalId)
        {
            if (await WhyNotAsync(patientId) is { } why) return why;
            if (Clock().Hour is < FirstHour or >= LastHour) return $"SMS are sent between {FirstHour}:00 and {LastHour}:00 only.";
            var phone = International(await _db.Patients.Where(p => p.Id == patientId).Select(p => p.Phone).FirstAsync(), await SettingAsync(CountryCode))!;
            return await SendAsync($"O:{offer.Id}", "Offer", patientId, hospitalId, phone, offer.StartsAt, OfferTemplate, DefaultOffer, offer.AnswerBy) ? null : "The SMS could not be sent.";
        }

        /// <summary>Reminds of the appointments of the next day. Called every few minutes; every appointment gets one message for each date and time.</summary>
        public async Task<int> RemindAsync(DateTime now)
        {
            if (now.Hour is < FirstHour or >= LastHour || !await IsReadyAsync()) return 0;
            DateTime day = now.Date.AddDays(1), after = day.AddDays(1);
            var country = await SettingAsync(CountryCode);
            var due = await _db.Appointments.IgnoreQueryFilters().AsNoTracking()
                .Where(a => a.AppointmentDate >= day && a.AppointmentDate < after && (a.Status == "Scheduled" || a.Status == "Confirmed" || a.Status == "Rescheduled" || a.Status == "Pending") && a.Patient.IsActive
                    && !_db.DeathRecords.IgnoreQueryFilters().Any(d => d.PatientId == a.PatientId)
                    && _db.PatientSmsChoices.Where(c => c.PatientId == a.PatientId).OrderByDescending(c => c.RecordedAt).ThenByDescending(c => c.Id).Select(c => c.Allowed).FirstOrDefault()
                    && !_db.PatientPreferences.Any(p => p.UserId == a.Patient.UserId && !p.AppointmentReminders))
                .Select(a => new { a.Id, a.PatientId, a.HospitalId, a.AppointmentDate, a.AppointmentTime, a.Patient.Phone }).ToListAsync();
            var sent = 0;
            foreach (var a in due)
            {
                var at = a.AppointmentDate.Date + a.AppointmentTime;
                // The time is part of the key: a moved appointment is reminded again.
                var key = $"R:{a.Id}:{at:yyyyMMddHHmm}";
                if (International(a.Phone, country) is not { } phone || await _db.AppointmentSms.IgnoreQueryFilters().AnyAsync(m => m.MessageKey == key && (m.Status != AppointmentSms.Failed || m.Attempts >= MostAttempts))) continue;
                if (await SendAsync(key, "Reminder", a.PatientId, a.HospitalId, phone, at, ReminderTemplate, DefaultReminder)) sent++;
            }
            return sent;
        }
    }

    /// <summary>Ends offers that nobody answered, sends the reminders by SMS and reports messages of patients that wait too long.</summary>
    public sealed class WaitingListWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<WaitingListWorker> _logger;
        public WaitingListWorker(IServiceScopeFactory scopes, ILogger<WaitingListWorker> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(45), stop);
                using var timer = new PeriodicTimer(TimeSpan.FromMinutes(2));
                do
                {
                    await RunAsync("Offers of the waiting list could not be ended", s => s.GetRequiredService<WaitingListService>().ExpireAsync());
                    await RunAsync("Old drafts of notes could not be cleared", s => DraftService.ClearOldAsync(s.GetRequiredService<MedyxHMS.Data.ApplicationDbContext>(), DateTime.Now));
                    await RunAsync("Reminders by SMS could not be sent", s => s.GetRequiredService<PatientSmsService>().RemindAsync(DateTime.Now));
                    await RunAsync("Messages of patients without an answer could not be reported", s => s.GetRequiredService<PatientMessageService>().OverdueAsync(DateTime.Now));
                } while (await timer.WaitForNextTickAsync(stop));
            }
            catch (OperationCanceledException) { }
        }

        private async Task RunAsync(string problem, Func<IServiceProvider, Task> work)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await work(scope.ServiceProvider);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "{Problem}", problem); }
        }
    }
}
