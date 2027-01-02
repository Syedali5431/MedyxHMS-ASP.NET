using MedyxHMS.Extensions;
using System.Globalization;
using ClosedXML.Excel;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: A patient's own choices and a copy of the information the hospital holds about a patient.
namespace MedyxHMS.Services.Privacy
{
    public sealed class PatientDataService
    {
        private readonly ApplicationDbContext _db;
        public PatientDataService(ApplicationDbContext db) => _db = db;

        public async Task<PatientPreference> PreferencesAsync(string userId) =>
            await _db.PatientPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId) ?? new PatientPreference { UserId = userId };

        public async Task SavePreferencesAsync(string userId, PatientPreference chosen)
        {
            var row = await _db.PatientPreferences.FirstOrDefaultAsync(p => p.UserId == userId);
            if (row == null) _db.PatientPreferences.Add(row = new PatientPreference { UserId = userId });
            row.EmailNotifications = chosen.EmailNotifications;
            row.AppointmentReminders = chosen.AppointmentReminders;
            row.BillNotifications = chosen.BillNotifications;
            row.TestResultNotifications = chosen.TestResultNotifications;
            row.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
        }

        /// <summary>Does this person want this kind of notice? Staff have no preferences and get every notice.</summary>
        public static bool Wants(PatientPreference? p, string type)
        {
            if (p == null) return true;
            if (type.StartsWith("Invoice", StringComparison.OrdinalIgnoreCase) || type.StartsWith("Bill", StringComparison.OrdinalIgnoreCase)) return p.BillNotifications;
            if (type is "LabNote" or "DoctorNote" or "PatientDocument") return p.TestResultNotifications;
            return type != "AppointmentReminder" || p.AppointmentReminders;
        }

        // What belongs to the copy. The patient downloads the first part in the portal; the hospital adds the second part when it
        // answers a request, after a doctor has checked that nothing in it endangers somebody or concerns another person.
        private static readonly (string Title, Type Type)[] OwnPart =
        {
            ("Australian details", typeof(PatientNationalDetail)), ("Appointments", typeof(Appointment)), ("Visits", typeof(OPDVisit)), ("Hospital stays", typeof(IPDAdmission)), ("Medical records", typeof(MedicalRecord)),
            ("Laboratory", typeof(LabResult)), ("Imaging", typeof(RadiologyResult)), ("Allergies", typeof(PatientAllergy)), ("Vaccinations", typeof(Immunization)),
            ("Consents", typeof(PatientConsent)), ("Bills", typeof(Bill)), ("Documents", typeof(PatientDocument)), ("Privacy requests", typeof(PrivacyRequest)), ("Messages", typeof(PatientMessage))
        };
        private static readonly (string Title, Type Type)[] HospitalPart =
        {
            ("Problems", typeof(PatientProblem)), ("History", typeof(PatientHistoryEntry)), ("Vital signs", typeof(VitalSign)), ("Growth", typeof(GrowthMeasurement)), ("Resuscitation decisions", typeof(ResuscitationDecision)), ("Advance care documents", typeof(AdvanceCareDocument)), ("Kidney values", typeof(KidneyValue)), ("Diets", typeof(DietOrder)), ("Weeks at birth", typeof(GestationRecord)), ("Planned admissions", typeof(PlannedAdmission)), ("Notes", typeof(ClinicalNote)), ("Drafts of notes", typeof(NoteDraft)),
            ("Forms", typeof(ClinicalFormEntry)), ("Emergency visits", typeof(EmergencyVisit)), ("Orders", typeof(ClinicalOrder)), ("Order sets placed", typeof(OrderSetUse)), ("Waiting list", typeof(WaitingListEntry)), ("Conversations", typeof(PatientConversation)), ("Parents and carers", typeof(PortalAccess)), ("Choice about SMS", typeof(PatientSmsChoice)), ("SMS about appointments", typeof(AppointmentSms)), ("Medication orders", typeof(MedicationOrder)), ("Home medicines", typeof(HomeMedicine)), ("Controlled medicines", typeof(ControlledEntry)), ("Early warning scores", typeof(EarlyWarningScore)),
            ("Fluids", typeof(FluidRecord)), ("Care plans", typeof(NursingCarePlan)), ("Specialty", typeof(SpecialtyCase)), ("Insurance", typeof(PatientInsurance)), ("Charges for tests", typeof(TestCharge)),
            ("Blood group tests", typeof(BloodGroupTest)), ("Transfusions", typeof(BloodTransfusion)), ("Transfusion reactions", typeof(TransfusionReaction))
        };

        private static readonly string[] Internal =
        {
            "UserId", "HospitalId", "FileName", "StoredFileName", "FilePath", "StoredName", "SignatureHash", "ImagePath", "Sha256", "ContentHash", "ProfileImagePath", "RowVersion", "IsActive"
        };

        public async Task<byte[]> CopyOfRecordAsync(int patientId, bool everything)
        {
            var patient = await _db.Patients.IgnoreQueryFilters().AsNoTracking().FirstAsync(p => p.Id == patientId);
            var doctors = await _db.Doctors.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.FirstName} {d.LastName}".Trim());
            using var book = new XLWorkbook();
            var first = book.AddWorksheet("Personal details");
            var line = 1;
            foreach (var property in _db.Model.FindEntityType(typeof(Patient))!.GetProperties().Where(p => p.Name != "Id" && !Internal.Contains(p.Name)))
            {
                first.Cell(line, 1).Value = Title(property.Name);
                first.Cell(line++, 2).Value = Text(property.PropertyInfo?.GetValue(patient)).KeepApostrophe();
            }
            first.Column(1).Style.Font.Bold = true;
            first.Columns().AdjustToContents(1, 40);

            foreach (var (title, type) in everything ? OwnPart.Concat(HospitalPart) : OwnPart)
            {
                var rows = await (Task<List<object>>)GetType().GetMethod(nameof(RowsAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(type).Invoke(this, new object[] { patientId })!;
                // The copy the patient makes alone holds released results only. In the answer of the hospital a doctor has checked everything.
                if (!everything && type == typeof(LabResult)) rows = (await new ReleasedResults(_db).LabsAsync(patientId)).Where(r => r.Status != ReleasedResults.Waiting).Cast<object>().ToList();
                if (!everything && type == typeof(RadiologyResult)) rows = (await new ReleasedResults(_db).ImagingAsync(patientId)).Where(r => r.Status != ReleasedResults.Waiting).Cast<object>().ToList();
                // Notes of the staff and what a carer wrote may concern another person: only in the checked answer of the hospital.
                if (!everything && type == typeof(PatientMessage))
                {
                    var own = (await _db.PatientConversations.IgnoreQueryFilters().Where(c => c.PatientId == patientId && !c.WithCarer).Select(c => c.Id).ToListAsync()).ToHashSet();
                    rows = rows.Cast<PatientMessage>().Where(m => m.Kind != PatientMessage.Note && own.Contains(m.PatientConversationId)).Cast<object>().ToList();
                }
                if (rows.Count == 0) continue;
                var columns = _db.Model.FindEntityType(type)!.GetProperties().Where(p => p.PropertyInfo != null && p.Name != "Id" && p.Name != "PatientId" && !Internal.Contains(p.Name)
                    && (p.Name == "DoctorId" || !p.IsForeignKey()) && !p.Name.EndsWith("UserId") && p.ClrType != typeof(byte[])).ToList();
                var sheet = book.AddWorksheet(title);
                for (var c = 0; c < columns.Count; c++)
                {
                    sheet.Cell(1, c + 1).Value = Title(columns[c].Name.EndsWith("Id") ? columns[c].Name[..^2] : columns[c].Name);
                    for (var r = 0; r < rows.Count; r++)
                    {
                        var value = columns[c].PropertyInfo!.GetValue(rows[r]);
                        if (columns[c].Name == "DoctorId" && value is int id) value = doctors.GetValueOrDefault(id, "");
                        sheet.Cell(r + 2, c + 1).Value = Text(value).KeepApostrophe();
                    }
                }
                sheet.Row(1).Style.Font.Bold = true;
                sheet.SheetView.FreezeRows(1);
                sheet.Columns().AdjustToContents(1, Math.Min(rows.Count + 1, 50), 8, 60);
            }
            if (everything) await CulturesAsync(book, patientId);
            using var stream = new MemoryStream();
            book.SaveAs(stream);
            return stream.ToArray();
        }

        // One line for each antibiotic of every report given out, also the lines that the laboratory kept off the report.
        private async Task CulturesAsync(XLWorkbook book, int patientId)
        {
            var releases = await _db.CultureReleases.IgnoreQueryFilters().AsNoTracking().Include(r => r.CultureReport).ThenInclude(c => c.LabResult).Where(r => r.CultureReport.LabResult.PatientId == patientId).OrderBy(r => r.CultureReportId).ThenBy(r => r.Number).ToListAsync();
            if (releases.Count == 0) return;
            var lines = new List<object?[]> { new object?[] { "Sample", "Report", "Kind", "Given out", "Given out by", "Site", "Microscopy", "Growth", "Comment", "Organism", "Amount", "Meaning", "Comment on the organism", "Antibiotic", "Result", "MIC", "Kept off the report" } };
            foreach (var release in releases)
            {
                var c = Clinical.MicrobiologyService.Read(release);
                var head = new object?[] { release.CultureReport.LabResult.AccessionNumber, release.Number, release.Kind, release.ReleasedAt, release.ReleasedBy, c.Site, c.Microscopy, c.Growth, c.Comment };
                if (c.Isolates.Count == 0) lines.Add(head);
                foreach (var i in c.Isolates)
                {
                    var organism = head.Concat(new object?[] { i.Organism, i.Quantity, i.Meaning, i.Comment }).ToArray();
                    if (i.Lines.Count == 0) lines.Add(organism);
                    lines.AddRange(i.Lines.Select(l => organism.Concat(new object?[] { l.Antibiotic, l.Result, l.Mic, l.Withheld }).ToArray()));
                }
            }
            var sheet = book.AddWorksheet("Cultures");
            for (var r = 0; r < lines.Count; r++)
                for (var c = 0; c < lines[r].Length; c++) sheet.Cell(r + 1, c + 1).Value = Text(lines[r][c]).KeepApostrophe();
            sheet.Row(1).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents(1, Math.Min(lines.Count, 50), 8, 60);
        }

        private async Task<List<object>> RowsAsync<T>(int patientId) where T : class =>
            (await _db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(e => EF.Property<int?>(e, "PatientId") == patientId).ToListAsync()).Cast<object>().ToList();

        private static string Title(string name) =>
            System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ") is var t ? char.ToUpper(t[0]) + t[1..].ToLowerInvariant() : name;

        // Always as text: a value that starts with "=" must not become a formula when the file is opened.
        private static string Text(object? value) => value switch
        {
            null => "",
            DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd") : d.ToString("yyyy-MM-dd HH:mm"),
            bool b => b ? "Yes" : "No",
            decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
            string s => s.Length > 32_000 ? s[..32_000] : s,
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
        };
    }

    /// <summary>Puts a reminder in the portal (and, when wanted, an e-mail) the day before an appointment.</summary>
    public sealed class AppointmentReminderHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<AppointmentReminderHostedService> _logger;

        public AppointmentReminderHostedService(IServiceScopeFactory scopes, ILogger<AppointmentReminderHostedService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stop);
                using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
                do
                {
                    try
                    {
                        using var scope = _scopes.CreateScope();
                        await RemindAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), scope.ServiceProvider.GetRequiredService<Interfaces.ISystemNotificationService>(), DateTime.Today.AddDays(1));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "Appointment reminders could not be made"); }
                } while (await timer.WaitForNextTickAsync(stop));
            }
            catch (OperationCanceledException) { }
        }

        public static async Task<int> RemindAsync(ApplicationDbContext db, Interfaces.ISystemNotificationService notices, DateTime day)
        {
            var due = await db.Appointments.IgnoreQueryFilters().AsNoTracking()
                .Where(a => a.AppointmentDate >= day && a.AppointmentDate < day.AddDays(1) && a.Patient.UserId != null && a.Status != "Cancelled" && a.Status != "Completed")
                .Select(a => new { a.Id, a.AppointmentDate, a.AppointmentTime, a.Patient.UserId, Doctor = a.Doctor.FirstName + " " + a.Doctor.LastName }).ToListAsync();
            var made = 0;
            foreach (var a in due)
            {
                // The date is part of the check: a moved appointment is reminded again.
                var message = $"You have an appointment with {a.Doctor} on {a.AppointmentDate:dd MMM yyyy} at {a.AppointmentTime:hh\\:mm}.";
                var id = a.Id.ToString();
                if (await db.SystemNotifications.AnyAsync(n => n.UserId == a.UserId && n.Type == "AppointmentReminder" && n.RelatedEntityId == id && n.Message == message)) continue;
                await notices.CreateForUserAsync(a.UserId!, "Appointment tomorrow", message, "AppointmentReminder", "Appointment", id);
                made++;
            }
            return made;
        }
    }
}
