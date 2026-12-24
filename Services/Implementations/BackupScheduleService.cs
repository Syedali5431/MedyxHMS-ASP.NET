using System.IO.Compression;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Backups on a schedule: the database and the uploaded files, how long they are kept, and a message when one fails or is missing.
namespace MedyxHMS.Services.Implementations
{
    public sealed record BackupPlan(string Repeat, TimeSpan At, DayOfWeek Day, int KeepDays, string FilesFolder)
    {
        public const string Off = "Off", Daily = "Daily", Weekly = "Weekly";
        public static readonly string[] Repeats = { Off, Daily, Weekly };
        public bool IsOn => Repeat != Off;

        /// <summary>The last planned time that has passed.</summary>
        public DateTime? LastDue(DateTime now)
        {
            if (!IsOn) return null;
            var due = now.Date + At;
            if (Repeat == Weekly) due = due.AddDays(-(((int)now.DayOfWeek - (int)Day + 7) % 7));
            return due <= now ? due : due.AddDays(Repeat == Weekly ? -7 : -1);
        }

        public DateTime? NextDue(DateTime now) => LastDue(now)?.AddDays(Repeat == Weekly ? 7 : 1);
        /// <summary>Without a good backup for this long something is wrong, even if no run reported a failure.</summary>
        public TimeSpan Overdue => TimeSpan.FromDays(Repeat == Weekly ? 8 : 2);
    }

    public sealed record BackupHealth(BackupPlan Plan, DateTime? LastGood, DateTime? NextDue, bool IsOverdue, bool LastFailed);

    public sealed class BackupScheduleService
    {
        /// <summary>The name in "By" of a scheduled backup. Only these are ever deleted.</summary>
        public const string Author = "Schedule";
        public const string Deleted = "Deleted";
        /// <summary>So many good backups always stay, however old they are.</summary>
        public const int AlwaysKeep = 3;
        private const int TriesPerRun = 3;

        private readonly ApplicationDbContext _db;
        private readonly IDatabaseBackupService _backups;
        private readonly ISystemNotificationService _notices;
        private readonly IAuditService _audit;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<BackupScheduleService> _log;

        public BackupScheduleService(ApplicationDbContext db, IDatabaseBackupService backups, ISystemNotificationService notices, IAuditService audit, IWebHostEnvironment environment, ILogger<BackupScheduleService> log)
        {
            _db = db;
            _backups = backups;
            _notices = notices;
            _audit = audit;
            _environment = environment;
            _log = log;
        }

        public async Task<BackupPlan> PlanAsync() => Read(await _db.Settings.AsNoTracking().Where(s => s.Category == "Backup").ToDictionaryAsync(s => s.Key, s => s.Value ?? ""));

        public static BackupPlan Read(IReadOnlyDictionary<string, string> v)
        {
            string Of(string key) => v.TryGetValue("Backup:" + key, out var x) ? x.Trim() : "";
            return new BackupPlan(BackupPlan.Repeats.Contains(Of("Repeat")) ? Of("Repeat") : BackupPlan.Off, TimeSpan.TryParseExact(Of("At"), "hh\\:mm", null, out var at) ? at : TimeSpan.FromHours(2),
                Enum.TryParse<DayOfWeek>(Of("Day"), out var day) ? day : DayOfWeek.Sunday, int.TryParse(Of("KeepDays"), out var keep) && keep is >= 1 and <= 3650 ? keep : 30, Of("FilesFolder"));
        }

        public async Task SaveAsync(string? repeat, string? at, string? day, int keepDays, string? filesFolder)
        {
            repeat = ClinicalStore.OneOf(repeat, "How often", BackupPlan.Repeats);
            if (!TimeSpan.TryParseExact(at, "hh\\:mm", null, out _)) throw new ClinicalException("Enter the time as hours and minutes, for example 02:00.");
            if (!Enum.TryParse<DayOfWeek>(day, out var weekday) || !Enum.IsDefined(weekday)) throw new ClinicalException("Choose a day of the week.");
            if (keepDays is < 1 or > 3650) throw new ClinicalException("Backups can be kept for 1 to 3650 days.");
            filesFolder = ClinicalStore.Cut(filesFolder, 400);
            if (filesFolder.Length > 0)
            {
                if (!Path.IsPathFullyQualified(filesFolder) || filesFolder.IndexOfAny(Path.GetInvalidPathChars()) >= 0) throw new ClinicalException("Enter the full path of the folder for the files, for example D:\\Backups\\Files.");
                // Inside the program folder the archive could be downloaded, would pack itself and would be lost together with the program.
                var root = Path.GetFullPath(_environment.ContentRootPath).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                if ((Path.GetFullPath(filesFolder) + Path.DirectorySeparatorChar).StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("The folder for the files must be outside the program folder.");
            }
            var values = new Dictionary<string, string> { ["Backup:Repeat"] = repeat, ["Backup:At"] = at!, ["Backup:Day"] = weekday.ToString(), ["Backup:KeepDays"] = keepDays.ToString(), ["Backup:FilesFolder"] = filesFolder };
            foreach (var row in await _db.Settings.Where(s => s.Category == "Backup").ToListAsync()) if (values.TryGetValue(row.Key, out var value)) row.Value = value;
            await _db.SaveChangesAsync();
        }

        public async Task<BackupHealth> HealthAsync(DateTime now)
        {
            var plan = await PlanAsync();
            var name = _backups.DatabaseName;
            var mine = _db.DatabaseBackups.AsNoTracking().Where(b => b.DatabaseName == name && b.FileName.EndsWith(".bak"));
            var good = await mine.Where(b => b.Status == "Succeeded" && b.Verified).MaxAsync(b => (DateTime?)b.StartedAt);
            var last = await mine.OrderByDescending(b => b.StartedAt).Select(b => b.Status).FirstOrDefaultAsync();
            return new BackupHealth(plan, good, plan.NextDue(now), plan.IsOn && (good == null || now - good > plan.Overdue), last == "Failed");
        }

        /// <summary>Called every minute. Makes the backup that is due, once; a failed one is tried again after 20 minutes.</summary>
        public async Task<bool> RunDueAsync(DateTime now, CancellationToken stop)
        {
            var plan = await PlanAsync();
            if (plan.LastDue(now) is not { } due) return false;
            var name = _backups.DatabaseName;
            var tries = await _db.DatabaseBackups.AsNoTracking().Where(b => b.DatabaseName == name && b.CreatedBy == Author && b.FileName.EndsWith(".bak") && b.StartedAt >= due).OrderByDescending(b => b.StartedAt).ToListAsync(stop);
            if (tries.Any(t => t.Status is "Succeeded" or Deleted) || tries.Count >= TriesPerRun || (tries.Count > 0 && now - tries[0].StartedAt < TimeSpan.FromMinutes(20))) return false;
            await RunAsync(plan, now, stop);
            return true;
        }

        public async Task RunAsync(BackupPlan plan, DateTime now, CancellationToken stop)
        {
            var result = await _backups.BackupNowAsync(Author);
            var problems = new List<string>();
            if (result.Status != "Succeeded") problems.Add("The database backup failed: " + result.Message);
            if (plan.FilesFolder.Length > 0 && await BackupFilesAsync(plan.FilesFolder, stop) is { Status: "Failed" } files) problems.Add("The backup of the uploaded files failed: " + files.Message);
            if (result.Status == "Succeeded") problems.AddRange(await RemoveOldAsync(plan, now));
            if (problems.Count > 0)
                await _notices.NotifyRolesAsync(new[] { "SuperAdmin" }, "Backup needs attention", ClinicalStore.Cut(string.Join(" ", problems), 1900) + " See Security & Backups.", "Backup", "DatabaseBackup", result.Id.ToString());
        }

        /// <summary>The folders that hold what people have uploaded. The key files are left out on purpose: together with the database they would open every stored secret.</summary>
        private IEnumerable<(string Folder, string Name)> FileFolders()
        {
            yield return (Path.Combine(_environment.WebRootPath, "uploads"), "wwwroot/uploads");
            foreach (var name in new[] { "PatientDocuments", "QualityDocuments", "GeneratedReports" })
                yield return (Path.Combine(_environment.ContentRootPath, "App_Data", name), "App_Data/" + name);
        }

        public async Task<DatabaseBackup> BackupFilesAsync(string folder, CancellationToken stop)
        {
            var name = $"{_backups.DatabaseName}_files_{DateTime.Now:yyyyMMdd_HHmmss}.zip";
            var record = new DatabaseBackup { DatabaseName = _backups.DatabaseName, FileName = name, FilePath = Path.Combine(folder, name), StartedAt = DateTime.Now, CreatedBy = Author };
            _db.DatabaseBackups.Add(record);
            await _db.SaveChangesAsync(stop);
            try
            {
                Directory.CreateDirectory(folder);
                var count = 0;
                using (var zip = ZipFile.Open(record.FilePath, ZipArchiveMode.Create))
                    foreach (var (source, inside) in FileFolders().Where(f => Directory.Exists(f.Folder)))
                        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
                        {
                            stop.ThrowIfCancellationRequested();
                            zip.CreateEntryFromFile(file, inside + "/" + Path.GetRelativePath(source, file).Replace('\\', '/'), CompressionLevel.Fastest);
                            count++;
                        }
                // Reads every file again; the check sum of each entry is compared while reading.
                using (var zip = ZipFile.OpenRead(record.FilePath))
                {
                    if (zip.Entries.Count != count) throw new InvalidDataException("Files are missing in the archive.");
                    foreach (var entry in zip.Entries) { await using var s = entry.Open(); await s.CopyToAsync(Stream.Null, stop); }
                }
                record.SizeBytes = new FileInfo(record.FilePath).Length;
                record.Verified = true;
                record.Status = "Succeeded";
                record.Message = $"{count} files saved and read again.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "The backup of the uploaded files failed");
                record.Status = "Failed";
                record.Message = ClinicalStore.Cut(ex.Message, 900);
            }
            record.CompletedAt = DateTime.Now;
            await _db.SaveChangesAsync(CancellationToken.None);
            await _audit.LogActivityAsync(null, record.Status == "Succeeded" ? "FILES_BACKUP" : "FILES_BACKUP_FAILED", "DatabaseBackup", record.Id.ToString(), null, record.FilePath);
            return record;
        }

        /// <summary>Which scheduled backups are old enough to go. The newest good ones always stay.</summary>
        public static List<DatabaseBackup> TooOld(IEnumerable<DatabaseBackup> all, int keepDays, DateTime now) =>
            all.Where(b => b.CreatedBy == Author && b.Status == "Succeeded").GroupBy(b => Path.GetExtension(b.FileName))
                .SelectMany(kind => kind.OrderByDescending(b => b.StartedAt).Skip(AlwaysKeep)).Where(b => b.StartedAt < now.AddDays(-keepDays)).ToList();

        private async Task<List<string>> RemoveOldAsync(BackupPlan plan, DateTime now)
        {
            var problems = new List<string>();
            var name = _backups.DatabaseName;
            var rows = await _db.DatabaseBackups.Where(b => b.DatabaseName == name && b.CreatedBy == Author && b.Status == "Succeeded").ToListAsync();
            foreach (var old in TooOld(rows, plan.KeepDays, now))
            {
                try
                {
                    // A database server on another computer, or a folder this program may not read: say so instead of claiming it was deleted.
                    if (!File.Exists(old.FilePath)) { problems.Add($"The old backup {old.FileName} cannot be reached from here and was not deleted."); continue; }
                    File.Delete(old.FilePath);
                    old.Status = Deleted;
                    old.Message = $"Deleted after {plan.KeepDays} days.";
                    await _db.SaveChangesAsync();
                    await _audit.LogActivityAsync(null, "BACKUP_DELETED", "DatabaseBackup", old.Id.ToString(), null, old.FilePath);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    problems.Add($"The old backup {old.FileName} could not be deleted: {ex.Message}");
                }
            }
            return problems;
        }

        /// <summary>Once a day: is there a good backup at all? A schedule that never ran reports nothing by itself.</summary>
        public async Task WarnWhenOverdueAsync(DateTime now)
        {
            var health = await HealthAsync(now);
            if (!health.IsOverdue || await _db.SystemNotifications.AnyAsync(n => n.Type == "BackupOverdue" && n.CreatedAtUtc > DateTime.UtcNow.AddHours(-24))) return;
            await _notices.NotifyRolesAsync(new[] { "SuperAdmin" }, "No recent backup", $"The last good backup of the database is from {(health.LastGood is { } g ? g.ToString("dd MMM yyyy HH:mm") : "never")}. See Security & Backups.", "BackupOverdue", "DatabaseBackup", "");
        }
    }

    public sealed class BackupHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<BackupHostedService> _log;
        public BackupHostedService(IServiceScopeFactory scopes, ILogger<BackupHostedService> log)
        {
            _scopes = scopes;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            try
            {
                while (await timer.WaitForNextTickAsync(stop))
                {
                    try
                    {
                        using var scope = _scopes.CreateScope();
                        var service = scope.ServiceProvider.GetRequiredService<BackupScheduleService>();
                        if (!await service.RunDueAsync(DateTime.Now, stop)) await service.WarnWhenOverdueAsync(DateTime.Now);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _log.LogError(ex, "The backup schedule could not be checked"); }
                }
            }
            catch (OperationCanceledException) { /* shutting down */ }
        }
    }
}
