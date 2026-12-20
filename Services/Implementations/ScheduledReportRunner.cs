using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: Produces the reports people have scheduled. The file is kept in the archive (App_Data/GeneratedReports, outside
// wwwroot); notices only say that it is ready, so no figures leave the system by e-mail.
namespace MedyxHMS.Services.Implementations
{
    public class ScheduledReportRunner
    {
        // The report types offered on the schedule page and the report each one stands for.
        private static readonly Dictionary<string, string> Reports = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Department"] = "R41", ["Financial"] = "R42", ["Occupancy"] = "R43", ["Staff"] = "R44", ["Payroll"] = "R28"
        };

        private readonly ApplicationDbContext _db;
        private readonly IHospitalContext _hospital;
        private readonly IServiceProvider _services;
        private readonly ILogger<ScheduledReportRunner> _logger;

        public ScheduledReportRunner(ApplicationDbContext db, IHospitalContext hospital, IServiceProvider services, ILogger<ScheduledReportRunner> logger)
        {
            _db = db;
            _hospital = hospital;
            _services = services;
            _logger = logger;
        }

        public static string FileOf(IWebHostEnvironment environment, int reportId) =>
            Path.Combine(environment.ContentRootPath, "App_Data", "GeneratedReports", reportId + ".pdf");

        /// <summary>The completed period a report covers when it runs at the given time.</summary>
        public static (DateTime From, DateTime To) Period(string recurrence, DateTime runAt)
        {
            var yesterday = runAt.Date.AddDays(-1);
            var month = new DateTime(runAt.Year, runAt.Month, 1);
            return recurrence switch
            {
                "Weekly" => (runAt.Date.AddDays(-7), yesterday),
                "Monthly" => (month.AddMonths(-1), month.AddDays(-1)),
                "Quarterly" => (month.AddMonths(-(runAt.Month - 1) % 3 - 3), month.AddMonths(-(runAt.Month - 1) % 3).AddDays(-1)),
                "Yearly" => (new DateTime(runAt.Year - 1, 1, 1), new DateTime(runAt.Year - 1, 12, 31)),
                _ => (yesterday, yesterday)
            };
        }

        /// <summary>Ids of the schedules whose time has come.</summary>
        public Task<List<int>> DueAsync() =>
            _db.ReportSchedules.Where(s => s.IsActive && s.NextRunDate != null && s.NextRunDate <= DateTime.Now).Select(s => s.Id).ToListAsync();

        /// <summary>Runs one schedule. Call it in a scope of its own: the hospital filter is set for the person who made the schedule.</summary>
        public async Task RunAsync(int scheduleId)
        {
            var schedule = await _db.ReportSchedules.FirstOrDefaultAsync(s => s.Id == scheduleId);
            if (schedule?.NextRunDate == null) return;

            // The next date is stored first: a report that fails is not tried again every few minutes.
            var runAt = schedule.NextRunDate.Value;
            schedule.NextRunDate = ReportService.NextRunDate(schedule, DateTime.Now);
            schedule.LastRunDate = DateTime.Now;
            await _db.SaveChangesAsync();

            var owner = await _db.Users.FirstOrDefaultAsync(u => u.Id == schedule.CreatedBy && u.IsActive);
            var roles = await (from ur in _db.Set<IdentityUserRole<string>>() join r in _db.Set<IdentityRole>() on ur.RoleId equals r.Id where ur.UserId == schedule.CreatedBy select r.Name).ToListAsync();
            if (owner == null || !roles.Any(r => r is "Admin" or "SuperAdmin") || !Reports.TryGetValue(schedule.ReportType, out var key))
            {
                _logger.LogWarning("Scheduled report {Id} was not produced: its owner is no longer an administrator, or the report is unknown", schedule.Id);
                return;
            }
            await LimitToHospitalAsync(schedule.CreatedBy, roles.Contains("SuperAdmin"));

            var (from, to) = Period(schedule.RecurrencePattern, runAt);
            var document = await _services.GetRequiredService<IReportEngine>().BuildAsync(key, new ReportParameters { StartDate = from, EndDate = to, Date = to, Month = to });
            var file = _services.GetRequiredService<IExportService>().BuildReportPdf(document!);

            var report = new GeneratedReport
            {
                ReportName = schedule.ReportName, ReportType = schedule.ReportType, FromDate = from, ToDate = to, FileFormat = "PDF", FileSize = file.Length, GeneratedBy = schedule.CreatedBy,
                Description = $"{schedule.RecurrencePattern} report, {(_hospital.FilterEnabled ? _hospital.ActiveHospitalName : "all hospitals")}", FilePath = "archive"
            };
            _db.GeneratedReports.Add(report);
            await _db.SaveChangesAsync();
            var path = FileOf(_services.GetRequiredService<IWebHostEnvironment>(), report.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, file);

            await _services.GetRequiredService<ISystemNotificationService>().CreateForUserAsync(schedule.CreatedBy, "Scheduled report ready", $"{schedule.ReportName} is in the archive under Generated Reports.", "Report", nameof(GeneratedReport), report.Id.ToString());
            await TellRecipientsAsync(schedule);
            _logger.LogInformation("Scheduled report {Id} produced as generated report {ReportId}", schedule.Id, report.Id);
        }

        // The figures are limited to the hospital of the owner. Only a SuperAdmin gets the figures of the whole group.
        private async Task LimitToHospitalAsync(string userId, bool superAdmin)
        {
            if (_hospital is not HospitalContext context) return;
            context.AllHospitals = await _db.Hospitals.Select(h => new HospitalOption(h.Id, h.Code, h.Name, h.IsActive, h.IsDefault, h.City)).ToListAsync();
            context.DefaultHospitalId = (context.AllHospitals.FirstOrDefault(h => h.IsDefault) ?? context.AllHospitals.FirstOrDefault())?.Id;
            if (superAdmin || context.AllHospitals.Count <= 1) return;
            context.ActiveHospitalId = await _db.UserHospitalAccesses.Where(a => a.UserId == userId).OrderByDescending(a => a.IsDefault).ThenBy(a => a.HospitalId).Select(a => (int?)a.HospitalId).FirstOrDefaultAsync() ?? context.DefaultHospitalId;
            context.FilterEnabled = true;
        }

        private async Task TellRecipientsAsync(ReportSchedule schedule)
        {
            foreach (var address in (schedule.EmailRecipients ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                try
                {
                    await _services.GetRequiredService<IEmailNotificationProvider>().SendAsync(address, "MedyxHMS: a report is ready", $"The report \"{schedule.ReportName}\" is ready. Sign in to MedyxHMS and ask the person who scheduled it, or open Reports > Generated Reports.");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "A notice about scheduled report {Id} could not be sent", schedule.Id);
                }
            }
        }
    }

    public class ScheduledReportHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ScheduledReportHostedService> _logger;

        public ScheduledReportHostedService(IServiceScopeFactory scopes, ILogger<ScheduledReportHostedService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    List<int> due;
                    using (var scope = _scopes.CreateScope()) due = await scope.ServiceProvider.GetRequiredService<ScheduledReportRunner>().DueAsync();
                    foreach (var id in due)
                    {
                        using var scope = _scopes.CreateScope();
                        try { await scope.ServiceProvider.GetRequiredService<ScheduledReportRunner>().RunAsync(id); }
                        catch (Exception ex) { _logger.LogError(ex, "Scheduled report {Id} failed", id); }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Checking the scheduled reports failed");
                }
            }
        }
    }
}
