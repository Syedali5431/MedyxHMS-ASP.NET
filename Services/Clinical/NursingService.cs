using MedyxHMS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: Ward nursing: who looks after whom, tasks, care plans, fluid balance and handovers.
namespace MedyxHMS.Services.Clinical
{
    public sealed record WardPatient(IPDAdmission Admission, string NurseName, int OpenTasks, int OverdueTasks, int DueDoses, int OverdueDoses, int OpenAlerts, VitalSign? LastVitals, bool HandoverWaiting);
    public sealed record FluidTotals(int Intake, int Output) { public int Balance => Intake - Output; }

    public class NursingService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly MedicationAdministrationService _medicines;
        private readonly Data.ApplicationDbContext _db;

        public NursingService(ClinicalStore store, ChartService chart, MedicationAdministrationService medicines)
        {
            _store = store;
            _chart = chart;
            _medicines = medicines;
            _db = store.Db;
        }

        /// <summary>The shift running now and the day it belongs to (a night shift belongs to the evening it started).</summary>
        public static (string Name, DateTime Date) CurrentShift(IEnumerable<RosterShift> shifts, DateTime now)
        {
            foreach (var shift in shifts.Where(s => s.IsActive))
            {
                var time = now.TimeOfDay;
                if (!shift.CrossesMidnight && time >= shift.StartTime && time < shift.EndTime) return (shift.Name, now.Date);
                if (shift.CrossesMidnight && time >= shift.StartTime) return (shift.Name, now.Date);
                if (shift.CrossesMidnight && time < shift.EndTime) return (shift.Name, now.Date.AddDays(-1));
            }
            return ("Day", now.Date);
        }

        public async Task<(string Name, DateTime Date)> CurrentShiftAsync() => CurrentShift(await _db.RosterShifts.AsNoTracking().ToListAsync(), DateTime.Now);

        public async Task<List<WardPatient>> WorklistAsync(bool onlyMine, int? wardId)
        {
            var shift = await CurrentShiftAsync();
            var userId = _store.User.Id;
            var admissions = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward)
                .Where(a => a.Status == "Admitted" && (wardId == null || a.Bed.WardId == wardId)).ToListAsync();
            var assignments = await _db.NurseAssignments.AsNoTracking().Where(n => n.ShiftDate == shift.Date && n.ShiftName == shift.Name).ToListAsync();
            if (onlyMine) admissions = admissions.Where(a => assignments.Any(n => n.IPDAdmissionId == a.Id && n.NurseUserId == userId)).ToList();

            var patients = admissions.Select(a => a.PatientId).Distinct().ToList();
            var ids = admissions.Select(a => a.Id).ToList();
            var now = DateTime.Now;
            var tasks = await _db.CareTasks.AsNoTracking().Where(t => t.Status == CareTask.Pending && patients.Contains(t.PatientId)).ToListAsync();
            var alerts = await _db.ClinicalAlerts.IgnoreQueryFilters().Where(a => a.Status == ClinicalAlert.Open && patients.Contains(a.PatientId)).GroupBy(a => a.PatientId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var latestIds = await _db.VitalSigns.Where(v => patients.Contains(v.PatientId) && !v.IsStruckOut).GroupBy(v => v.PatientId).Select(g => g.OrderByDescending(v => v.RecordedAt).Select(v => v.Id).First()).ToListAsync();
            var vitals = await _db.VitalSigns.AsNoTracking().Where(v => latestIds.Contains(v.Id)).ToDictionaryAsync(v => v.PatientId);
            var handovers = await _db.ShiftHandovers.Where(h => ids.Contains(h.IPDAdmissionId) && h.AcceptedAt == null).Select(h => h.IPDAdmissionId).ToListAsync();
            var doses = patients.Count == 0 ? new List<DoseSlot>() : await _medicines.DueListAsync(patients, 1);

            return admissions.Select(a => new WardPatient(a,
                    assignments.FirstOrDefault(n => n.IPDAdmissionId == a.Id)?.NurseName ?? "",
                    tasks.Count(t => t.PatientId == a.PatientId), tasks.Count(t => t.PatientId == a.PatientId && t.IsOverdue(now)),
                    doses.Count(d => d.Order.PatientId == a.PatientId && d.State == "Due"), doses.Count(d => d.Order.PatientId == a.PatientId && d.State == "Overdue"),
                    alerts.GetValueOrDefault(a.PatientId), vitals.GetValueOrDefault(a.PatientId), handovers.Contains(a.Id)))
                .OrderBy(w => w.Admission.Bed?.Ward?.Name).ThenBy(w => w.Admission.Bed?.BedNumber).ToList();
        }

        /// <summary>Active users with the Nurse role, for the assignment list.</summary>
        public async Task<List<(string Id, string Name)>> NursesAsync()
        {
            var roleId = await _db.Set<IdentityRole>().Where(r => r.Name == "Nurse").Select(r => r.Id).FirstOrDefaultAsync();
            var users = await _db.Set<IdentityUserRole<string>>().Where(r => r.RoleId == roleId).Join(_db.Users, r => r.UserId, u => u.Id, (r, u) => u).OrderBy(u => u.UserName).ToListAsync();
            return users.Select(u => (u.Id, u.UserName ?? u.Email ?? u.Id)).ToList();
        }

        public async Task AssignNurseAsync(int admissionId, string? nurseUserId, DateTime shiftDate, string? shiftName)
        {
            if (!_store.User.IsManager && !_store.User.IsNurse) throw new ClinicalException("Only a nurse or an administrator can assign nurses.");
            var admission = await AdmissionAsync(admissionId);
            var nurse = (await NursesAsync()).FirstOrDefault(n => n.Id == nurseUserId);
            if (nurse.Id == null) throw new ClinicalException("Choose a nurse.");
            var shifts = await _db.RosterShifts.Where(s => s.IsActive).Select(s => s.Name).ToArrayAsync();
            var name = ClinicalStore.OneOf(shiftName, "Shift", shifts);
            if (shiftDate.Date < DateTime.Today.AddDays(-1)) throw new ClinicalException("The shift date is in the past.");
            var current = await _db.NurseAssignments.FirstOrDefaultAsync(n => n.IPDAdmissionId == admission.Id && n.ShiftDate == shiftDate.Date && n.ShiftName == name);
            if (current == null) _db.NurseAssignments.Add(current = new NurseAssignment { IPDAdmissionId = admission.Id, ShiftDate = shiftDate.Date, ShiftName = name });
            current.NurseUserId = nurse.Id;
            current.NurseName = nurse.Name;
            current.AssignedBy = _store.User.Name;
            current.AssignedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ASSIGN_NURSE", "IPDAdmission", admission.Id, $"{nurse.Name}, {name} {shiftDate:yyyy-MM-dd}");
        }

        private async Task<IPDAdmission> AdmissionAsync(int id, bool open = true)
        {
            var admission = await _db.IPDAdmissions.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id) ?? throw new ClinicalException("The admission was not found.");
            if (open && admission.Status != "Admitted") throw new ClinicalException("The patient is no longer admitted.");
            await _chart.RequireAccessAsync(admission.PatientId);
            return admission;
        }

        // ── Tasks ────────────────────────────────────────────────
        public async Task AddTaskAsync(int admissionId, string? title, DateTime dueAt, string? priority)
        {
            _store.User.RequireClinician();
            var admission = await AdmissionAsync(admissionId);
            if (dueAt < DateTime.Now.AddHours(-1)) throw new ClinicalException("The due time is in the past.");
            var task = new CareTask
            {
                PatientId = admission.PatientId, HospitalId = admission.HospitalId, EncounterId = admission.Id, Title = ClinicalStore.Required(title, "Task", 300), DueAt = dueAt,
                Priority = ClinicalStore.OneOf(priority, "Priority", "Routine", "Urgent"), CreatedBy = _store.User.Name
            };
            _db.CareTasks.Add(task);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "CareTask", task.Id, task.Title);
        }

        public async Task FinishTaskAsync(int id, bool done, string? outcome)
        {
            _store.User.RequireClinician();
            var task = await _db.CareTasks.FirstOrDefaultAsync(t => t.Id == id) ?? throw new ClinicalException("The task was not found.");
            await _chart.RequireAccessAsync(task.PatientId);
            if (task.Status != CareTask.Pending) throw new ClinicalException("This task is already closed.");
            task.Outcome = done ? ClinicalStore.Cut(outcome, 1000) : ClinicalStore.Required(outcome, "A reason", 1000);
            task.Status = done ? CareTask.Done : CareTask.Cancelled;
            task.CompletedBy = _store.User.Name;
            task.CompletedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(done ? "COMPLETE" : "CANCEL", "CareTask", id, task.Outcome);
        }

        // ── Care plans ───────────────────────────────────────────
        public async Task AddPlanAsync(int admissionId, string? problem, string? goal, string? interventions, DateTime? review)
        {
            _store.User.RequireClinician();
            var admission = await AdmissionAsync(admissionId);
            if (review < DateTime.Today) throw new ClinicalException("The review date is in the past.");
            var plan = new NursingCarePlan
            {
                PatientId = admission.PatientId, IPDAdmissionId = admission.Id, Problem = ClinicalStore.Required(problem, "Problem", 300), Goal = ClinicalStore.Required(goal, "Goal", 500),
                Interventions = ClinicalStore.Required(interventions, "Nursing actions", 2000), ReviewDate = review, CreatedBy = _store.User.Name
            };
            _db.NursingCarePlans.Add(plan);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "NursingCarePlan", plan.Id, plan.Problem);
        }

        public async Task EvaluatePlanAsync(int id, string? status, string? evaluation, DateTime? review)
        {
            _store.User.RequireClinician();
            var plan = await _db.NursingCarePlans.FirstOrDefaultAsync(p => p.Id == id) ?? throw new ClinicalException("The care plan was not found.");
            await _chart.RequireAccessAsync(plan.PatientId);
            if (plan.Status != "Active") throw new ClinicalException("This care plan is closed.");
            var text = ClinicalStore.Required(evaluation, "Evaluation", 600);
            plan.Status = ClinicalStore.OneOf(status, "Status", "Active", "Goal met", "Stopped");
            // Evaluations are added below each other, so the course of the plan stays readable.
            plan.Evaluation = ClinicalStore.Cut($"{DateTime.Now:yyyy-MM-dd HH:mm} {_store.User.Name}: {text}\n{plan.Evaluation}", 2000);
            plan.ReviewDate = review ?? plan.ReviewDate;
            plan.UpdatedBy = _store.User.Name;
            plan.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("EVALUATE", "NursingCarePlan", id, $"{plan.Status}: {text}");
        }

        // ── Fluid balance ────────────────────────────────────────
        public async Task AddFluidAsync(int admissionId, string? direction, string? type, int volumeMl, DateTime recordedAt, string? notes)
        {
            _store.User.RequireClinician();
            var admission = await AdmissionAsync(admissionId);
            if (volumeMl is < 1 or > 10000) throw new ClinicalException("The volume must be from 1 to 10000 ml.");
            if (recordedAt > DateTime.Now.AddMinutes(5) || recordedAt < admission.AdmissionDate.AddHours(-1)) throw new ClinicalException("The time must be during this admission and not in the future.");
            var record = new FluidRecord
            {
                PatientId = admission.PatientId, IPDAdmissionId = admission.Id, Direction = ClinicalStore.OneOf(direction, "Direction", "Intake", "Output"),
                FluidType = ClinicalStore.Required(type, "Type", 50), VolumeMl = volumeMl, RecordedAt = recordedAt, Notes = ClinicalStore.Cut(notes, 300), RecordedBy = _store.User.Name
            };
            _db.FluidRecords.Add(record);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "FluidRecord", record.Id, $"{record.Direction} {volumeMl} ml");
        }

        public async Task StrikeOutFluidAsync(int id)
        {
            _store.User.RequireClinician();
            var record = await _db.FluidRecords.FirstOrDefaultAsync(f => f.Id == id) ?? throw new ClinicalException("The entry was not found.");
            await _chart.RequireAccessAsync(record.PatientId);
            record.IsStruckOut = true;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("STRIKE_OUT", "FluidRecord", id, "");
        }

        public static FluidTotals Totals(IEnumerable<FluidRecord> records, DateTime from, DateTime to)
        {
            var valid = records.Where(r => !r.IsStruckOut && r.RecordedAt >= from && r.RecordedAt < to).ToList();
            return new FluidTotals(valid.Where(r => r.Direction == "Intake").Sum(r => r.VolumeMl), valid.Where(r => r.Direction == "Output").Sum(r => r.VolumeMl));
        }

        // ── Handover ─────────────────────────────────────────────
        public async Task AddHandoverAsync(ShiftHandover input)
        {
            _store.User.RequireClinician();
            var admission = await AdmissionAsync(input.IPDAdmissionId);
            var handover = new ShiftHandover
            {
                IPDAdmissionId = admission.Id, PatientId = admission.PatientId, HandoverType = ClinicalStore.OneOf(input.HandoverType, "Handover for", "Shift", "Transfer"),
                Situation = ClinicalStore.Required(input.Situation, "Situation", 2000), Background = ClinicalStore.Cut(input.Background, 2000), Assessment = ClinicalStore.Cut(input.Assessment, 2000),
                Recommendation = ClinicalStore.Required(input.Recommendation, "Recommendation", 2000), FromUserId = _store.User.Id, FromName = _store.User.Name
            };
            _db.ShiftHandovers.Add(handover);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "ShiftHandover", handover.Id, $"Admission {admission.Id}");
        }

        public async Task AcceptHandoverAsync(int id)
        {
            _store.User.RequireClinician();
            var handover = await _db.ShiftHandovers.FirstOrDefaultAsync(h => h.Id == id) ?? throw new ClinicalException("The handover was not found.");
            await _chart.RequireAccessAsync(handover.PatientId);
            if (handover.AcceptedAt != null) throw new ClinicalException("This handover has already been accepted.");
            if (handover.FromUserId == _store.User.Id) throw new ClinicalException("The person taking over must accept the handover.");
            handover.AcceptedBy = _store.User.Name;
            handover.AcceptedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ACCEPT", "ShiftHandover", id, "");
        }
    }

    /// <summary>Runs the safety checks every minute: new results, unanswered critical results and emergency waits.</summary>
    public class ClinicalMonitorHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ClinicalMonitorHostedService> _logger;

        public ClinicalMonitorHostedService(IServiceScopeFactory scopes, ILogger<ClinicalMonitorHostedService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunAsync("results", s => s.GetRequiredService<ResultReviewService>().SyncAsync());
                await RunAsync("critical result reminders", s => s.GetRequiredService<ResultReviewService>().EscalateAsync());
                await RunAsync("emergency waits", s => s.GetRequiredService<EmergencyService>().EscalateWaitsAsync());
                await RunAsync("early warning scores", s => s.GetRequiredService<EarlyWarningService>().EscalateAsync());
                await RunAsync("counts of controlled medicines", s => s.GetRequiredService<ControlledMedicineService>().RemindAsync());
                await RunAsync("reviews of order sets", s => s.GetRequiredService<OrderSetService>().RemindAsync());
                await RunAsync("medicine comparisons", s => s.GetRequiredService<MedicineReconciliationService>().RemindAsync());
                await RunAsync("bed reservations", s => s.GetRequiredService<OperationsService>().ExpireReservationsAsync());
            }
        }

        // Each check has its own scope, so a failure in one never stops the others.
        private async Task RunAsync(string name, Func<IServiceProvider, Task<int>> check)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await check(scope.ServiceProvider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Clinical monitor: checking {Check} failed", name);
            }
        }
    }
}
