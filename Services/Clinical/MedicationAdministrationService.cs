using System.Globalization;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Electronic medication administration record (eMAR): which doses are due, and what happened to each of them.
namespace MedyxHMS.Services.Clinical
{
    /// <summary>One dose on the chart. State: Charted, Overdue, Due, Upcoming.</summary>
    public sealed record DoseSlot(MedicationOrder Order, DateTime DueAt, MedicationAdministration? Record, string State);

    public sealed class ChartDoseRequest : SecondPersonInput
    {
        public int OrderId { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public string? Outcome { get; set; }
        public string? DoseGiven { get; set; }
        public string? Reason { get; set; }
        /// <summary>Scanned or typed from the wristband.</summary>
        public string? PatientCode { get; set; }
        /// <summary>Scanned or typed from the dose label.</summary>
        public string? DoseCode { get; set; }
        /// <summary>As-needed doses: the prescriber agreed to more than the limit for 24 hours.</summary>
        public bool AboveLimitAgreed { get; set; }
        /// <summary>The nurse confirms patient, medicine, dose, route and time were checked by hand.</summary>
        public bool ManualCheck { get; set; }
        public string? WitnessName { get; set; }
        /// <summary>Controlled medicine: the register the dose was taken from; 0 = not from a register.</summary>
        public int? RegisterId { get; set; }
        public decimal? TakenQuantity { get; set; }
        public decimal? DiscardedQuantity { get; set; }
        /// <summary>Nobody could sign as second person; the reason is checked by a supervisor.</summary>
        public bool NoSecondPerson { get; set; }
        public string? NoSecondReason { get; set; }
    }

    public class MedicationAdministrationService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly ControlledMedicineService _controlled;
        private readonly Data.ApplicationDbContext _db;

        public MedicationAdministrationService(ClinicalStore store, ChartService chart, DecisionSupportService support, ControlledMedicineService controlled)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _controlled = controlled;
            _db = store.Db;
        }

        public Task<int> WindowMinutesAsync() => _store.IntSettingAsync("Clinical:DoseWindowMinutes", 60);

        /// <summary>Due times of an order between two moments (never before its start or after its end).</summary>
        public static IEnumerable<DateTime> DueTimes(MedicationOrder order, DateTime from, DateTime to)
        {
            if (order.IsPrn || order.Status == MedicationOrder.Pending || string.IsNullOrEmpty(order.ScheduleTimes)) yield break;
            var times = order.ScheduleTimes.Split(',').Select(t => TimeSpan.ParseExact(t, @"hh\:mm", CultureInfo.InvariantCulture)).ToList();
            var last = new[] { to, order.EndAt ?? to, order.StoppedAt ?? to }.Min();
            for (var day = from.Date; day <= last.Date; day = day.AddDays(1))
                foreach (var time in times)
                {
                    var due = day + time;
                    if (due >= from && due >= TrimToMinute(order.StartAt) && due <= last) yield return due;
                }
        }

        private static DateTime TrimToMinute(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, t.Kind);

        public static List<DoseSlot> Slots(IEnumerable<MedicationOrder> orders, DateTime from, DateTime to, DateTime now, int windowMinutes) =>
            orders.SelectMany(o => DueTimes(o, from, to).Select(due =>
            {
                var record = o.Administrations.FirstOrDefault(a => a.ScheduledAt == due);
                var state = record != null ? "Charted" : now > due.AddMinutes(windowMinutes) ? "Overdue" : now >= due.AddMinutes(-windowMinutes) ? "Due" : "Upcoming";
                return new DoseSlot(o, due, record, state);
            })).OrderBy(s => s.DueAt).ThenBy(s => s.Order.MedicineName).ToList();

        /// <summary>
        /// The doses of one day. Today's chart also shows the open doses of the last 24 hours and those after midnight that can
        /// be recorded already: the ward list counts them, so the chart it leads to must show them.
        /// </summary>
        public static List<DoseSlot> DaySlots(IEnumerable<MedicationOrder> orders, DateTime day, DateTime now, int windowMinutes)
        {
            var list = orders.ToList();
            var slots = Slots(list, day.Date, day.Date.AddDays(1).AddTicks(-1), now, windowMinutes);
            if (day.Date != now.Date) return slots;
            return slots.Concat(Slots(list, now.AddHours(-24), now.AddMinutes(windowMinutes), now, windowMinutes)
                .Where(s => s.DueAt.Date != day.Date && s.Record == null && s.Order.Status == MedicationOrder.Active)).OrderBy(s => s.DueAt).ThenBy(s => s.Order.MedicineName).ToList();
        }

        /// <summary>Doses of several patients that are due or overdue, for the ward list.</summary>
        public async Task<List<DoseSlot>> DueListAsync(IReadOnlyCollection<int>? patientIds = null, int hoursAhead = 4)
        {
            var now = DateTime.Now;
            var query = _db.MedicationOrders.AsNoTracking().Include(o => o.Patient).Include(o => o.Administrations.Where(a => a.AdministeredAt > now.AddDays(-2)))
                .Where(o => o.Status == MedicationOrder.Active && !o.IsPrn && o.StartAt <= now.AddHours(hoursAhead) && (o.EndAt == null || o.EndAt > now.AddDays(-1)));
            // Orders of a stay that has ended are not part of the round, also those from before the discharge ended them.
            query = query.Where(o => o.EncounterType != EncounterTypes.Ipd || !_db.IPDAdmissions.Any(a => a.Id == o.EncounterId && a.Status == "Discharged"));
            if (patientIds != null) query = query.Where(o => patientIds.Contains(o.PatientId));
            return Slots(await query.ToListAsync(), now.AddHours(-24), now.AddHours(hoursAhead), now, await WindowMinutesAsync()).Where(s => s.State != "Charted").ToList();
        }

        public async Task<List<MedicationOrder>> OrdersAsync(int patientId)
        {
            await _chart.RequireAccessAsync(patientId);
            return await _db.MedicationOrders.AsNoTracking().Include(o => o.Administrations).Where(o => o.PatientId == patientId)
                .OrderBy(o => o.Status == MedicationOrder.Active ? 0 : o.Status == MedicationOrder.Pending ? 1 : 2).ThenBy(o => o.MedicineName).ToListAsync();
        }

        /// <summary>Records one dose. The same scheduled dose can never be recorded twice.</summary>
        public async Task ChartAsync(ChartDoseRequest request)
        {
            _store.User.RequireClinician();
            var order = await _db.MedicationOrders.Include(o => o.Patient).FirstOrDefaultAsync(o => o.Id == request.OrderId) ?? throw new ClinicalException("The medicine order was not found.");
            await _chart.RequireAccessAsync(order.PatientId);
            var outcome = ClinicalStore.OneOf(request.Outcome, "Outcome", MedicationAdministration.Outcomes);
            var now = DateTime.Now;
            if (order.Status == MedicationOrder.Pending) throw new ClinicalException("A doctor has not authorised this medicine yet.");

            if (order.IsPrn)
            {
                if (outcome != "Given" && outcome != "Refused") throw new ClinicalException("An as-needed medicine is recorded as given or refused.");
                if (order.Status != MedicationOrder.Active || order.EndAt < now) throw new ClinicalException("This medicine has been stopped.");
                request.ScheduledAt = null;
            }
            else
            {
                var due = request.ScheduledAt ?? throw new ClinicalException("Choose the dose on the chart.");
                if (!DueTimes(order, due, due).Contains(due)) throw new ClinicalException("This time is not on the medicine's schedule.");
                if (await _db.MedicationAdministrations.AnyAsync(a => a.MedicationOrderId == order.Id && a.ScheduledAt == due)) throw new ClinicalException("This dose has already been recorded.");
                if (order.Status != MedicationOrder.Active && outcome == "Given") throw new ClinicalException("This medicine has been stopped and must not be given.");
                var window = await WindowMinutesAsync();
                if (outcome != "Withheld" && due > now.AddMinutes(window)) throw new ClinicalException($"This dose is due at {due:HH:mm}. It can be recorded from {due.AddMinutes(-window):HH:mm}.");
            }

            var reason = ClinicalStore.Cut(request.Reason, 500);
            if (outcome != "Given") reason = ClinicalStore.Required(request.Reason, $"A reason why the dose was {outcome.ToLowerInvariant()}", 500);
            var method = "";
            if (outcome == "Given")
            {
                method = Verify(order, request);
                // A dose that differs from the order is only recorded with an explanation.
                if (!string.IsNullOrWhiteSpace(request.DoseGiven) && !Same(request.DoseGiven, order.Dose) && reason.Length == 0)
                    throw new ClinicalException($"The order says {order.Dose}. Enter a reason for giving {request.DoseGiven.Trim()}.");
                // An allergy recorded after the order was written stops the dose until the prescriber decides.
                var allergy = (await _support.CheckMedicineAsync(order.PatientId, order.MedicineName, order.GenericName, order.Id, order.MedicineId)).FirstOrDefault(f => f.AlertType == "Allergy");
                if (allergy != null && !await _db.ClinicalAlerts.AnyAsync(a => a.SourceType == "MedicationOrder" && a.SourceId == order.Id && a.AlertType == "Allergy" && a.Status == ClinicalAlert.Overridden))
                    throw new ClinicalException($"Do not give this dose. {allergy.Message} Contact the prescriber.");
            }

            // As-needed doses add up over the day, whatever the order says.
            if (outcome == "Given" && order.IsPrn && !(request.AboveLimitAgreed && reason.Length > 0) && await _support.DayTotalAsync(order, string.IsNullOrWhiteSpace(request.DoseGiven) ? order.Dose : request.DoseGiven, now) is { } tooMuch)
                throw new ClinicalException($"{tooMuch} Contact the prescriber. If the dose was agreed, tick that and write with whom and why.");

            // A controlled medicine leaves the cupboard with an entry in its register, signed by two people.
            var controlled = outcome == "Given" ? await _controlled.CheckDoseAsync(order, request, reason) : null;

            await using var turn = order.IsPrn ? await TakeTurnAsync(order.Id, now) : controlled != null && _db.Database.IsRelational() && _db.Database.CurrentTransaction == null ? await _db.Database.BeginTransactionAsync() : null;
            var given = new MedicationAdministration
            {
                MedicationOrderId = order.Id, ScheduledAt = request.ScheduledAt, Outcome = outcome, AdministeredAt = now,
                DoseGiven = outcome == "Given" ? ClinicalStore.Cut(string.IsNullOrWhiteSpace(request.DoseGiven) ? order.Dose : request.DoseGiven, 100) : "",
                Reason = reason, VerificationMethod = method, NurseUserId = _store.User.Id, NurseName = _store.User.Name, WitnessName = controlled?.Second?.Name ?? ClinicalStore.Cut(request.WitnessName, 256)
            };
            _db.MedicationAdministrations.Add(given);
            try
            {
                await _db.SaveChangesAsync();
                if (controlled != null) await _controlled.WriteDoseAsync(controlled, order, given);
                if (turn != null) await turn.CommitAsync();
            }
            catch (DbUpdateException)
            {
                // Two people charted the same dose at the same moment: the unique index keeps the first one.
                _db.ChangeTracker.Clear();
                throw new ClinicalException("This dose has just been recorded by someone else. Reload the chart.");
            }
            if (controlled != null) await _controlled.TellAboutDoseAsync(controlled, order);
            await _store.AuditAsync("ADMINISTER", "MedicationOrder", order.Id, $"{order.MedicineName}, {outcome}{(request.ScheduledAt.HasValue ? $", due {request.ScheduledAt:yyyy-MM-dd HH:mm}" : ", as needed")}{(method == "" ? "" : ", " + method)}{(reason == "" ? "" : ", " + reason)}");
        }

        private static bool Same(string a, string b) => string.Concat(a.Where(c => !char.IsWhiteSpace(c))).Equals(string.Concat(b.Where(c => !char.IsWhiteSpace(c))), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// As-needed doses have no due time that could be unique. The order is locked while one is recorded, and a second
        /// record within two minutes is refused: it is the same dose, sent twice or by two nurses.
        /// </summary>
        private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> TakeTurnAsync(int orderId, DateTime now)
        {
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? turn = null;
            if (_db.Database.IsRelational() && _db.Database.CurrentTransaction == null)
            {
                turn = await _db.Database.BeginTransactionAsync();
                await _db.Database.ExecuteSqlAsync($"UPDATE MedicationOrders SET Status = Status WHERE Id = {orderId}");
            }
            if (await _db.MedicationAdministrations.AnyAsync(a => a.MedicationOrderId == orderId && a.ScheduledAt == null && a.AdministeredAt > now.AddMinutes(-2)))
            {
                if (turn != null) await turn.DisposeAsync();
                throw new ClinicalException("A dose of this as-needed medicine was recorded a moment ago. Reload the chart before you record another one.");
            }
            return turn;
        }

        /// <summary>Both barcodes must match; without barcodes the nurse confirms the checks by hand.</summary>
        private static string Verify(MedicationOrder order, ChartDoseRequest request)
        {
            var patient = (request.PatientCode ?? "").Trim();
            var dose = (request.DoseCode ?? "").Trim();
            if (patient.Length > 0 && !patient.Equals(order.Patient.PatientId, StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("Wrong patient: the wristband does not belong to this chart. Nothing was recorded.");
            if (dose.Length > 0 && !dose.Equals(order.Barcode, StringComparison.OrdinalIgnoreCase)) throw new ClinicalException("Wrong medicine: the dose label does not belong to this order. Nothing was recorded.");
            if (patient.Length > 0 && dose.Length > 0) return "Barcode";
            if (!request.ManualCheck) throw new ClinicalException("Scan the wristband and the dose label, or confirm that you checked patient, medicine, dose, route and time yourself.");
            return "Manual";
        }

        public async Task StopAsync(int id, string? reason)
        {
            _store.User.RequireDoctor("stop a medicine");
            var order = await _db.MedicationOrders.FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The medicine order was not found.");
            await _chart.RequireAccessAsync(order.PatientId);
            if (order.Status != MedicationOrder.Active) throw new ClinicalException("This medicine is not active.");
            order.StopReason = ClinicalStore.Required(reason, "A reason", 500);
            order.Status = MedicationOrder.Stopped;
            order.StoppedAt = DateTime.Now;
            order.StoppedBy = _store.User.Name;
            var parent = await _db.ClinicalOrders.Include(o => o.Events).FirstOrDefaultAsync(o => o.MedicationOrderId == id);
            if (parent is { IsOpen: true })
            {
                parent.Status = ClinicalOrder.Completed;
                parent.CompletedAt = DateTime.Now;
                parent.Outcome = "Stopped: " + order.StopReason;
                parent.Events.Add(new ClinicalOrderEvent { Status = "Stopped", Details = order.StopReason, UserName = _store.User.Name });
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync("STOP", "MedicationOrder", id, order.StopReason);
        }

        public async Task PharmacistVerifyAsync(int id)
        {
            if (!_store.User.IsInRole("Pharmacist")) throw new ClinicalException("Only a pharmacist can do this.");
            var order = await _db.MedicationOrders.FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The medicine order was not found.");
            if (order.PharmacistVerifiedAt != null) throw new ClinicalException("This order has already been checked by a pharmacist.");
            order.PharmacistName = _store.User.Name;
            order.PharmacistVerifiedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("VERIFY", "MedicationOrder", id, order.MedicineName);
        }
    }
}
