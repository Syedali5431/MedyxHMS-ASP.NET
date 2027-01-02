using System.Data;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Brings an existing database up to the clinical model. Tables are created from EF Core's own script, so the
// code model is the only definition. Only missing tables are created; existing tables and data are never changed.
namespace MedyxHMS.Services.Clinical
{
    public static class ClinicalSchema
    {
        private static readonly Regex BatchSeparator = new(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Target = new(@"^\s*(?:CREATE TABLE|CREATE (?:UNIQUE )?INDEX \[[^\]]+\] ON)\s+(?:\[dbo\]\.)?\[(?<table>[^\]]+)\]", RegexOptions.Compiled);

        /// <summary>Creates the missing clinical tables and returns their names. Everything or nothing is created.</summary>
        public static async Task<List<string>> EnsureAsync(ApplicationDbContext db)
        {
            var wanted = ApplicationDbContext.ClinicalEntities
                .Select(t => db.Model.FindEntityType(t)!.GetTableName()!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var existing = await db.Database.SqlQueryRaw<string>("SELECT name AS [Value] FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo')").ToListAsync();
            var missing = wanted.Except(existing, StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (missing.Count == 0)
            {
                return new List<string>();
            }

            var statements = BatchSeparator.Split(db.Database.GenerateCreateScript())
                .Where(s => Target.Match(s) is { Success: true } m && missing.Contains(m.Groups["table"].Value))
                .ToList();

            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            foreach (var statement in statements)
            {
                // A command is used directly: braces in the script must not be read as parameters.
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.Transaction = Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(transaction);
                command.CommandText = statement;
                await command.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
            return missing.OrderBy(n => n).ToList();
        }

        /// <summary>Starting values a new installation needs. Nothing is overwritten once the hospital has its own.</summary>
        public static async Task SeedAsync(ApplicationDbContext db)
        {
            if (!await db.TriageCategories.AnyAsync())
            {
                const string note = "Starting value. To be reviewed by the hospital's clinical lead before use.";
                db.TriageCategories.AddRange(
                    new TriageCategory { Level = 1, Name = "Immediate", Colour = "#c0392b", TargetMinutes = 0, Description = note },
                    new TriageCategory { Level = 2, Name = "Very urgent", Colour = "#d35400", TargetMinutes = 10, Description = note },
                    new TriageCategory { Level = 3, Name = "Urgent", Colour = "#b7950b", TargetMinutes = 60, Description = note },
                    new TriageCategory { Level = 4, Name = "Standard", Colour = "#1e8449", TargetMinutes = 120, Description = note },
                    new TriageCategory { Level = 5, Name = "Non-urgent", Colour = "#2471a3", TargetMinutes = 240, Description = note });
            }

            await TriageScaleService.AddFirstVersionAsync(db);

            if (!await db.RosterShifts.AnyAsync())
            {
                db.RosterShifts.AddRange(
                    new RosterShift { Name = "Morning", StartTime = new TimeSpan(7, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                    new RosterShift { Name = "Evening", StartTime = new TimeSpan(15, 0, 0), EndTime = new TimeSpan(23, 0, 0) },
                    new RosterShift { Name = "Night", StartTime = new TimeSpan(23, 0, 0), EndTime = new TimeSpan(7, 0, 0) });
            }

            await RuleGovernanceService.AddFirstVersionsAsync(db);
            await ChartService.AddFirstAllergyReviewsAsync(db);

            var settings = new (string Key, string Value, string Type, string Category, string Description)[]
            {
                ("Clinical:CriticalResultEscalationMinutes", "30", "int", "Clinical", "Minutes after which an unanswered critical result is escalated again."),
                ("Clinical:ResultReviewDays", "30", "int", "Clinical", "Results completed in this many past days are placed in the review list."),
                ("Clinical:DoseWindowMinutes", "60", "int", "Clinical", "Minutes after the due time at which a dose is shown as late."),
                ("Clinical:ReconciliationHours", "24", "int", "Clinical", "Hours after an admission at which an alert reminds that the home medicines were not compared (0 = no alert)."),
                ("Clinical:ControlledCountMinutes", "60", "int", "Clinical", "Minutes after the start of a shift or day at which a missing count of controlled medicines is reported (0 = never)."),
                ("Clinical:EmergencyAccessMinutes", "60", "int", "Clinical", "How long emergency access to a confidential chart lasts."),
                ("BloodBank:CrossMatchHours", "72", "int", "Clinical", "Hours after the sample was taken during which a cross-match allows the issue of a bag. To be approved by the transfusion lead."),
                ("Emergency:VisitFee", "0", "decimal", "Clinical", "Emergency attendance charge added to the bill at disposition (0 = no charge)."),
                (TestChargeService.Setting, "true", "bool", "Billing", "Laboratory tests and imaging examinations go on the patient's bill when they are ordered."),
                ("Telemedicine:OpenMinutesBefore", "15", "int", "Clinical", "Minutes before a video consultation at which its room opens."),
                ("Telemedicine:CloseMinutesAfter", "30", "int", "Clinical", "Minutes after the planned end at which the room closes."),
                ("Telemedicine:StunUrl", "", "string", "Clinical", "STUN server for video consultations over the internet, for example stun:turn.example:3478"),
                ("Telemedicine:TurnUrl", "", "string", "Clinical", "TURN server for video consultations over the internet, for example turns:turn.example:5349"),
                ("Telemedicine:Turn:Secret", "", "string", "Clinical", "Shared secret of the TURN server, stored encrypted."),
                ("Sso:Enabled", "false", "bool", "Sso", "Staff may sign in with the account of the organisation (OpenID Connect)."),
                ("Sso:Name", "", "string", "Sso", "Text on the sign-in button, for example the name of the organisation."),
                ("Sso:Authority", "", "string", "Sso", "Address of the identity provider (issuer)."),
                ("Sso:ClientId", "", "string", "Sso", "Client ID of MedyxHMS at the identity provider."),
                ("Sso:ClientSecret", "", "string", "Sso", "Client secret at the identity provider, stored encrypted."),
                ("Sso:GroupClaim", "groups", "string", "Sso", "Claim that holds the groups of the person."),
                ("Sso:RoleMap", "", "string", "Sso", "Which group proposes which role for a new account, one per line: group = role."),
                ("Sso:AllowRequests", "true", "bool", "Sso", "People without an account may ask for one. An administrator approves it."),
                ("Languages:Enabled", "en", "string", "Languages", "Languages people can choose for the interface."),
                ("Languages:Default", "en", "string", "Languages", "Language of the interface for people who have not chosen one."),
                ("Mobile:Enabled", "false", "bool", "Mobile", "Patients and staff may use the mobile app."),
                ("Portal:MessageAnswerHours", "48", "int", "Portal", "Hours after which a message of a patient without an answer is reported to the administrators."),
                ("Growth:CorrectUntilMonths", "24", "int", "Clinical", "Age in months until which children born before 37 weeks are compared by their corrected age. The medical board decides."),
                (DecisionSupportService.WeightDays, "180", "int", "Clinical", "Days for which the weight of an adult is used for dose limits. To be approved by the hospital."),
                (DecisionSupportService.ChildWeightDays, "30", "int", "Clinical", "Days for which the weight of a patient under 18 is used for dose limits. To be approved by the hospital."),
                (DecisionSupportService.KidneyDays, "90", "int", "Clinical", "Days for which a kidney value is used for dose limits. To be approved by the hospital."),
                (DecisionSupportService.KidneyTest, "0", "int", "Clinical", "Laboratory test whose result is the kidney value (chosen under Dose Limits, 0 = none)."),
                ("Drafts:Enabled", "false", "bool", "Clinical", "Doctors may ask for a draft of a note, written by the language model on the hospital's own computer. Only after the hospital has approved it."),
                ("Drafts:KeepDays", "30", "int", "Clinical", "Days after which the working text of a draft is removed. What the doctor saved stays."),
                ("Drafts:ApprovedBy", "", "string", "Clinical", "Who approved the use of drafts in the hospital."),
                ("Portal:EmergencyNumber", "000", "string", "Portal", "Emergency number shown above the messages of patients."),
                ("Portal:ParentAccessUntilAge", "14", "int", "Portal", "Birthday at which the access of a parent or guardian to the portal of a child ends by itself. To be approved by the hospital."),
                ("Portal:CarerAccessMonths", "12", "int", "Portal", "Longest access of a carer of an adult before it must be given again."),
                ("Portal:ShowUnsignedResults", "false", "bool", "Portal", "Patients see finished laboratory results without the signature of a pathologist. Only for hospitals that do not sign results here."),
                ("Backup:Repeat", "Off", "string", "Backup", "Backups on a schedule: Off, Daily or Weekly."),
                ("Backup:At", "02:00", "string", "Backup", "Time of the scheduled backup."),
                ("Backup:Day", "Sunday", "string", "Backup", "Day of a weekly backup."),
                ("Backup:KeepDays", "30", "int", "Backup", "Days a scheduled backup is kept."),
                ("Backup:FilesFolder", "", "string", "Backup", "Folder for the backup of uploaded files. Empty: files are not saved."),
                ("Pacs:Enabled", "false", "bool", "Imaging", "Connect to a PACS through DICOMweb (QIDO-RS)."),
                ("Pacs:DicomWebUrl", "", "string", "Imaging", "DICOMweb base address, for example https://pacs.example/dicom-web"),
                ("Pacs:SignIn", "None", "string", "Imaging", "Sign-in at the PACS: None, Basic or Bearer."),
                ("Pacs:Username", "", "string", "Imaging", "User name at the PACS."),
                ("Pacs:Password", "", "string", "Imaging", "Password or access token at the PACS, stored encrypted."),
                ("Pacs:ViewerUrlTemplate", "", "string", "Imaging", "Web viewer address with {StudyUid}, for example https://viewer.example/viewer?StudyInstanceUIDs={StudyUid}"),
            };
            var known = await db.Settings.Select(s => s.Key).ToListAsync();
            foreach (var s in settings.Where(s => !known.Contains(s.Key)))
            {
                db.Settings.Add(new Setting
                {
                    Key = s.Key, Value = s.Value, Type = s.Type, Category = s.Category, Description = s.Description,
                    IsSystem = true, CreatedDate = DateTime.Now, ModifiedBy = "System"
                });
            }
            await db.SaveChangesAsync();
        }
    }
}
