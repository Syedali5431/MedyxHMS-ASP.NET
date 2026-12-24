using System.Globalization;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Clinical orders. A doctor's order is authorised at once; a nurse's order waits for a doctor. Authorising creates
// the record the laboratory, radiology or ward already works with, so those departments keep their existing screens.
namespace MedyxHMS.Services.Clinical
{
    public sealed class OrderRequest
    {
        public int PatientId { get; set; }
        public string? EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        public string? OrderType { get; set; }
        public string? Priority { get; set; } = "Routine";
        public string? ClinicalReason { get; set; }
        public int? LabTestId { get; set; }
        public int? RadiologyTestId { get; set; }
        /// <summary>Procedure orders only.</summary>
        public string? Description { get; set; }
        // Medication orders
        public int? MedicineId { get; set; }
        public string? Dose { get; set; }
        public string? Route { get; set; }
        public string? Frequency { get; set; }
        public string? ScheduleTimes { get; set; }
        public bool IsPrn { get; set; }
        public DateTime? StartAt { get; set; }
        public DateTime? EndAt { get; set; }
        public string? Instructions { get; set; }
        /// <summary>Reason for continuing in spite of a critical alert.</summary>
        public string? OverrideReason { get; set; }
    }

    /// <summary>The order was not saved because critical alerts need a reason first.</summary>
    public sealed class OverrideNeededException : ClinicalException
    {
        public IReadOnlyList<CheckFinding> Findings { get; }
        public OverrideNeededException(IReadOnlyList<CheckFinding> findings)
            : base("An alert needs your decision. Choose another medicine, or enter a reason to continue.") => Findings = findings;
    }

    public class OrderService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly ILabService _lab;
        private readonly IRadiologyService _radiology;
        private readonly Data.ApplicationDbContext _db;

        public OrderService(ClinicalStore store, ChartService chart, DecisionSupportService support, ILabService lab, IRadiologyService radiology)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _lab = lab;
            _radiology = radiology;
            _db = store.Db;
        }

        public async Task<ClinicalOrder> PlaceAsync(OrderRequest request)
        {
            _store.User.RequireClinician();
            await _chart.RequireAccessAsync(request.PatientId);
            var order = new ClinicalOrder
            {
                PatientId = request.PatientId,
                EncounterType = ClinicalStore.OneOf(request.EncounterType, "Encounter", EncounterTypes.All),
                EncounterId = request.EncounterId,
                OrderType = ClinicalStore.OneOf(request.OrderType, "Order type", ClinicalOrder.Types),
                Priority = ClinicalStore.OneOf(request.Priority, "Priority", "Routine", "Urgent", "STAT"),
                ClinicalReason = ClinicalStore.Cut(request.ClinicalReason, 1000),
                OrderedByUserId = _store.User.Id,
                OrderedBy = _store.User.Name
            };
            MedicationOrder? medication = null;
            var findings = new List<CheckFinding>();
            var overrideReason = "";
            switch (order.OrderType)
            {
                case ClinicalOrder.Laboratory:
                    var lab = await _db.LabTests.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.LabTestId && t.IsActive) ?? throw new ClinicalException("Choose a laboratory test.");
                    order.LabTestId = lab.Id;
                    order.Description = ClinicalStore.Cut(lab.TestName, 300);
                    await RequireNoOpenTwinAsync(order);
                    break;
                case ClinicalOrder.Imaging:
                    var imaging = await _db.RadiologyTests.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.RadiologyTestId && t.IsActive) ?? throw new ClinicalException("Choose an imaging examination.");
                    order.RadiologyTestId = imaging.Id;
                    order.Description = ClinicalStore.Cut(imaging.TestName, 300);
                    await RequireNoOpenTwinAsync(order);
                    break;
                case ClinicalOrder.Procedure:
                    order.Description = ClinicalStore.Required(request.Description, "The procedure", 300);
                    break;
                default:
                    medication = await BuildMedicationAsync(request, order);
                    findings = await _support.CheckMedicineAsync(order.PatientId, medication.MedicineName, medication.GenericName, null, medication.MedicineId);
                    if (findings.Any(f => f.NeedsOverride))
                    {
                        if (string.IsNullOrWhiteSpace(request.OverrideReason)) throw new OverrideNeededException(findings);
                        _store.User.RequireDoctor("continue in spite of this alert");
                        overrideReason = ClinicalStore.Required(request.OverrideReason, "The reason", 1000);
                    }
                    order.Description = ClinicalStore.Cut($"{medication.MedicineName} {medication.Dose} {medication.Route.ToLowerInvariant()}, {medication.Frequency}", 300);
                    break;
            }

            await _store.InTransactionAsync(async () =>
            {
                if (medication != null)
                {
                    _db.MedicationOrders.Add(medication);
                    await _db.SaveChangesAsync();
                    order.MedicationOrderId = medication.Id;
                }
                await _store.AddNumberedAsync(order, "ORD", (o, n) => o.OrderNumber = n, o => o.Id);
                // Every alert shown to the prescriber is kept, with the reason when it was overridden.
                foreach (var f in findings)
                {
                    _db.ClinicalAlerts.Add(new ClinicalAlert
                    {
                        PatientId = order.PatientId, HospitalId = order.HospitalId, AlertType = f.AlertType, Severity = f.Severity,
                        Message = ClinicalStore.Cut($"{medication!.MedicineName}: {f.Message}", 1500), ClinicalRuleId = f.RuleId,
                        SourceType = "MedicationOrder", SourceId = medication.Id,
                        Status = f.NeedsOverride ? ClinicalAlert.Overridden : ClinicalAlert.Acknowledged,
                        AnsweredBy = _store.User.Name, AnsweredAt = DateTime.Now,
                        AnswerNote = f.NeedsOverride ? overrideReason : "Shown to the prescriber when the order was placed."
                    });
                }
                AddEvent(order, "Ordered", $"{order.Priority}. {order.ClinicalReason}".Trim());
                if (_store.User.IsDoctor) await AuthoriseCoreAsync(order);
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("CREATE", "ClinicalOrder", order.Id, $"{order.OrderNumber}: {order.OrderType}, patient {order.PatientId}, {order.Status}{(overrideReason == "" ? "" : ". Alert overridden: " + overrideReason)}");
            if (order.Status == ClinicalOrder.AwaitingAuthorisation)
                await _store.NotifyCareTeamAsync(order.PatientId, "Order awaiting authorisation", $"Order {order.OrderNumber} needs a doctor's authorisation.", "Clinical", "ClinicalOrder", order.Id);
            return order;
        }

        private async Task RequireNoOpenTwinAsync(ClinicalOrder order)
        {
            var twin = await _db.ClinicalOrders.Where(o => o.PatientId == order.PatientId && o.LabTestId == order.LabTestId && o.RadiologyTestId == order.RadiologyTestId
                    && (o.Status == ClinicalOrder.AwaitingAuthorisation || o.Status == ClinicalOrder.Authorised || o.Status == ClinicalOrder.InProgress) && o.OrderType == order.OrderType)
                .Select(o => o.OrderNumber).FirstOrDefaultAsync();
            if (twin != null) throw new ClinicalException($"{order.Description} is already ordered for this patient and not finished (order {twin}).");
        }

        private async Task<MedicationOrder> BuildMedicationAsync(OrderRequest request, ClinicalOrder order)
        {
            var medicine = await _db.Medicines.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MedicineId && m.IsActive) ?? throw new ClinicalException("Choose a medicine from the pharmacy list.");
            var start = request.StartAt ?? DateTime.Now;
            if (start < DateTime.Today.AddDays(-1)) throw new ClinicalException("The start cannot be more than one day in the past.");
            if (request.EndAt <= start) throw new ClinicalException("The stop time must be after the start.");
            var times = request.IsPrn ? "" : NormaliseTimes(request.ScheduleTimes);
            if (!request.IsPrn && times.Length == 0) throw new ClinicalException("Enter the times the medicine is given, or tick \"As needed\".");
            return new MedicationOrder
            {
                PatientId = order.PatientId, EncounterType = order.EncounterType, EncounterId = order.EncounterId, MedicineId = medicine.Id,
                MedicineName = ClinicalStore.Cut($"{medicine.Name} {medicine.Strength}", 250), GenericName = ClinicalStore.Cut(medicine.GenericName, 250),
                Dose = ClinicalStore.Required(request.Dose, "Dose", 100), Route = ClinicalStore.OneOf(request.Route, "Route", MedicationOrder.Routes),
                Frequency = ClinicalStore.Required(request.IsPrn && string.IsNullOrWhiteSpace(request.Frequency) ? "As needed" : request.Frequency, "Frequency", 60),
                ScheduleTimes = times, IsPrn = request.IsPrn, StartAt = start, EndAt = request.EndAt, Instructions = ClinicalStore.Cut(request.Instructions, 1000),
                PrescriberUserId = _store.User.Id, PrescriberName = _store.User.Name
            };
        }

        /// <summary>"8:00, 20:00 ,08:00" becomes "08:00,20:00".</summary>
        public static string NormaliseTimes(string? text)
        {
            var times = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var part in (text ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!TimeOnly.TryParseExact(part, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
                    throw new ClinicalException($"\"{part}\" is not a time. Write times as 08:00, 20:00.");
                times.Add(t.ToString("HH:mm", CultureInfo.InvariantCulture));
            }
            if (times.Count > 24) throw new ClinicalException("At most 24 times a day can be entered.");
            return string.Join(",", times);
        }

        public async Task AuthoriseAsync(int id)
        {
            _store.User.RequireDoctor("authorise an order");
            var order = await FindAsync(id);
            if (order.Status != ClinicalOrder.AwaitingAuthorisation) throw new ClinicalException("This order is not waiting for authorisation.");
            await _store.InTransactionAsync(async () =>
            {
                await AuthoriseCoreAsync(order);
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("AUTHORISE", "ClinicalOrder", id, order.OrderNumber);
            await _store.NotifyUserAsync(order.OrderedByUserId, "Order authorised", $"Order {order.OrderNumber} was authorised.", "Clinical", "ClinicalOrder", order.Id);
        }

        private async Task AuthoriseCoreAsync(ClinicalOrder order)
        {
            order.Status = ClinicalOrder.Authorised;
            order.AuthorisedBy = _store.User.Name;
            order.AuthorisedAt = DateTime.Now;
            AddEvent(order, ClinicalOrder.Authorised, "");
            var note = ClinicalStore.Cut($"{order.OrderNumber} ({order.Priority}) {order.ClinicalReason}", 1000);
            if (order.OrderType == ClinicalOrder.Laboratory)
            {
                var test = await _db.LabTests.AsNoTracking().FirstAsync(t => t.Id == order.LabTestId);
                var result = await _lab.CreateLabResultAsync(new LabResult { PatientId = order.PatientId, HospitalId = order.HospitalId, LabTestId = test.Id, OrderDate = DateTime.Now, NormalRange = test.NormalRange, Unit = test.Unit, Notes = note });
                order.LabResultId = result.Id;
            }
            else if (order.OrderType == ClinicalOrder.Imaging)
            {
                var result = await _radiology.CreateRadiologyResultAsync(new RadiologyResult { PatientId = order.PatientId, HospitalId = order.HospitalId, RadiologyTestId = order.RadiologyTestId!.Value, OrderDate = DateTime.Now, Notes = note });
                order.RadiologyResultId = result.Id;
                _db.ImagingStudies.Add(new ImagingStudy { RadiologyResultId = result.Id, HospitalId = order.HospitalId, UpdatedBy = _store.User.Name });
            }
            else if (order.OrderType == ClinicalOrder.Medication)
            {
                var medication = await _db.MedicationOrders.FirstAsync(m => m.Id == order.MedicationOrderId);
                // Something may have changed while a nurse's order was waiting.
                if (medication.PrescriberUserId != _store.User.Id)
                {
                    var findings = await _support.CheckMedicineAsync(order.PatientId, medication.MedicineName, medication.GenericName, medication.Id, medication.MedicineId);
                    if (findings.Any(f => f.NeedsOverride)) throw new ClinicalException("An alert now applies: " + findings.First(f => f.NeedsOverride).Message + " Reject this order and write a new one.");
                    medication.PrescriberUserId = _store.User.Id;
                    medication.PrescriberName = _store.User.Name;
                }
                medication.Status = MedicationOrder.Active;
                medication.HospitalId ??= order.HospitalId;
            }
        }

        public async Task RejectAsync(int id, string? reason)
        {
            _store.User.RequireDoctor("reject an order");
            var order = await FindAsync(id);
            if (order.Status != ClinicalOrder.AwaitingAuthorisation) throw new ClinicalException("This order is not waiting for authorisation.");
            await CloseAsync(order, ClinicalOrder.Rejected, ClinicalStore.Required(reason, "A reason", 500));
            await _store.NotifyUserAsync(order.OrderedByUserId, "Order rejected", $"Order {order.OrderNumber} was rejected. Open the order to read the reason.", "Clinical", "ClinicalOrder", order.Id);
        }

        public async Task CancelAsync(int id, string? reason)
        {
            _store.User.RequireClinician();
            var order = await FindAsync(id);
            if (!order.IsOpen) throw new ClinicalException("This order is already closed.");
            if (!_store.User.IsDoctor && order.OrderedByUserId != _store.User.Id) throw new ClinicalException("Only a doctor or the person who ordered it can cancel an order.");
            if (!_store.User.IsDoctor && order.Status != ClinicalOrder.AwaitingAuthorisation) throw new ClinicalException("Only a doctor can cancel an authorised order.");
            var text = ClinicalStore.Required(reason, "A reason", 500);
            if (order.LabResultId.HasValue)
            {
                var result = await _db.LabResults.FirstAsync(r => r.Id == order.LabResultId);
                if (result.Status != "Ordered" || result.CollectedAt != null) throw new ClinicalException("The sample has been collected. Ask the laboratory to cancel the test.");
                result.Status = "Cancelled";
                result.SampleStatus = "Cancelled";
            }
            if (order.RadiologyResultId.HasValue)
            {
                var result = await _db.RadiologyResults.FirstAsync(r => r.Id == order.RadiologyResultId);
                if (result.Status != "Ordered") throw new ClinicalException("The examination has started. Ask radiology to cancel it.");
                result.Status = "Cancelled";
            }
            await CloseAsync(order, ClinicalOrder.Cancelled, text);
        }

        private async Task CloseAsync(ClinicalOrder order, string status, string reason)
        {
            order.Status = status;
            order.CancelReason = reason;
            AddEvent(order, status, reason);
            if (order.MedicationOrderId.HasValue)
            {
                var medication = await _db.MedicationOrders.FirstAsync(m => m.Id == order.MedicationOrderId);
                if (medication.Status is MedicationOrder.Active or MedicationOrder.Pending)
                {
                    medication.Status = MedicationOrder.Stopped;
                    medication.StoppedAt = DateTime.Now;
                    medication.StoppedBy = _store.User.Name;
                    medication.StopReason = reason;
                }
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync(status.ToUpperInvariant(), "ClinicalOrder", order.Id, $"{order.OrderNumber}: {reason}");
        }

        /// <summary>Records the outcome of a procedure order. Other orders are completed by the department's result or the last dose.</summary>
        public async Task CompleteProcedureAsync(int id, string? outcome)
        {
            _store.User.RequireClinician();
            var order = await FindAsync(id);
            if (order.OrderType != ClinicalOrder.Procedure) throw new ClinicalException("This order is completed by the department that performs it.");
            if (order.Status is not (ClinicalOrder.Authorised or ClinicalOrder.InProgress)) throw new ClinicalException("Only an authorised order can be completed.");
            order.Outcome = ClinicalStore.Required(outcome, "The outcome", 4000);
            order.Status = ClinicalOrder.Completed;
            order.CompletedAt = DateTime.Now;
            AddEvent(order, ClinicalOrder.Completed, ClinicalStore.Cut(order.Outcome, 1000));
            await _db.SaveChangesAsync();
            await _store.AuditAsync("COMPLETE", "ClinicalOrder", id, order.OrderNumber);
        }

        private async Task<ClinicalOrder> FindAsync(int id)
        {
            var order = await _db.ClinicalOrders.Include(o => o.Events).FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The order was not found.");
            await _chart.RequireAccessAsync(order.PatientId);
            return order;
        }

        private void AddEvent(ClinicalOrder order, string status, string details) =>
            order.Events.Add(new ClinicalOrderEvent { Status = status, Details = ClinicalStore.Cut(details, 1000), UserName = _store.User.Name });
    }
}
