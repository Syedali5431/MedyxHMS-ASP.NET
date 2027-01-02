using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: The safety checks of a prescription for an outpatient: the same ones as for an order on the chart. An alert that
// needs a decision stops the prescription until a doctor gives a reason; every alert is kept with the prescription.
namespace MedyxHMS.Services.Clinical
{
    public sealed class PrescriptionRequest
    {
        /// <summary>0: today's open bill of the patient, or a new one.</summary>
        public int PharmacyBillId { get; set; }
        public int? PatientId { get; set; }
        /// <summary>The hospital of a new bill.</summary>
        public int? HospitalId { get; set; }
        public int MedicineId { get; set; }
        public string? Dosage { get; set; }
        public string? Frequency { get; set; }
        public int Duration { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string? Instructions { get; set; }
        /// <summary>Reason of the doctor for continuing in spite of an alert.</summary>
        public string? OverrideReason { get; set; }
        /// <summary>Fingerprint of the alerts that were on the page when the reason was written.</summary>
        public string? AlertsSeen { get; set; }
    }

    public sealed record PrescriptionSaved(Prescription Prescription, string BillNumber, IReadOnlyList<CheckFinding> Findings, bool HasDoseLimit);

    public class PrescriptionSafetyService
    {
        public const string AlertSource = "Prescription";
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly IPrescriptionService _pharmacy;
        private readonly Data.ApplicationDbContext _db;

        public PrescriptionSafetyService(ClinicalStore store, ChartService chart, DecisionSupportService support, IPrescriptionService pharmacy)
        {
            (_store, _chart, _support, _pharmacy) = (store, chart, support, pharmacy);
            _db = store.Db;
        }

        /// <summary>What the checks of the last call found; also there when the prescription was not saved.</summary>
        public IReadOnlyList<CheckFinding> Findings { get; private set; } = Array.Empty<CheckFinding>();

        /// <summary>Changes as soon as one of the alerts that need a decision changes.</summary>
        public static string Fingerprint(IEnumerable<CheckFinding> findings) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join('\n', findings.Where(f => f.NeedsOverride).Select(f => $"{f.AlertType}|{f.Message}").Order(StringComparer.Ordinal)))), 0, 16);

        /// <summary>
        /// A prescription has words for the dose and the frequency, and no route. The words are only compared when they are
        /// understood in full, and the empty route makes a limit for one route "not checked".
        /// </summary>
        private static MedicationOrder AsOrder(int patientId, Medicine medicine, string dosage, string frequency)
        {
            var order = OrderService.Named(medicine);
            (order.PatientId, order.Dose, order.Frequency, order.Route, order.IsPrn) = (patientId, dosage, frequency, "", true);
            return order;
        }

        /// <summary>The prescriptions whose days are not over, of every hospital of the group. They are compared like open orders.</summary>
        public async Task<List<MedicationOrder>> CurrentAsync(int patientId)
        {
            var since = DateTime.Today.AddDays(-366);
            var lines = await _db.Prescriptions.IgnoreQueryFilters().AsNoTracking().Include(p => p.Medicine)
                .Where(p => p.PharmacyBill.PatientId == patientId && p.PharmacyBill.Status != "Cancelled" && p.CreatedDate >= since).ToListAsync();
            return lines.Where(p => p.Medicine != null && p.CreatedDate.Date.AddDays(Math.Max(p.Duration, 1)) > DateTime.Today).Select(p =>
            {
                var order = AsOrder(patientId, p.Medicine, p.Dosage ?? "", p.Frequency ?? "");
                order.Origin = $"prescription of {p.CreatedDate:dd-MMM-yyyy}";
                return order;
            }).ToList();
        }

        public async Task<PrescriptionSaved> PrescribeAsync(PrescriptionRequest request)
        {
            Findings = Array.Empty<CheckFinding>();
            var patientId = request.PharmacyBillId > 0
                ? await _db.PharmacyBills.Where(b => b.Id == request.PharmacyBillId && b.Status != "Cancelled").Select(b => (int?)b.PatientId).FirstOrDefaultAsync() ?? throw new ClinicalException("Choose an open pharmacy bill.")
                : request.PatientId ?? throw new ClinicalException("Choose the patient.");
            await _chart.RequireAccessAsync(patientId);
            var medicine = await _db.Medicines.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MedicineId && m.IsActive) ?? throw new ClinicalException("Choose a medicine.");
            if (await _pharmacy.IsControlledAsync(medicine.Id))
                throw new ClinicalException($"{medicine.Name} is a controlled medicine. It is given out under Pharmacy > Controlled Medicines, signed by two people.");
            var dosage = ClinicalStore.Required(request.Dosage, "The dosage", 100);
            var frequency = ClinicalStore.Required(request.Frequency, "The frequency", 100);

            var order = AsOrder(patientId, medicine, dosage, frequency);
            var current = await CurrentAsync(patientId);
            var findings = await _support.CheckMedicineAsync(patientId, order.MedicineName, order.GenericName, null, medicine.Id, current);
            findings.AddRange(await _support.CheckDoseAsync(patientId, order, current));
            Findings = findings;
            var hasLimit = (await _support.DoseLimitsInForceAsync()).Any(l => Dosing.IsFor(l, order.MedicineName, order.GenericName));
            var reason = Decide(findings, request);

            var line = new Prescription
            {
                MedicineId = medicine.Id, Dosage = dosage, Frequency = frequency, Duration = request.Duration, Quantity = request.Quantity,
                UnitPrice = request.UnitPrice, Instructions = request.Instructions ?? ""
            };
            var billNumber = "";
            try
            {
                // All or nothing: a prescription without its alerts, or an empty bill, must not remain.
                await _store.InTransactionAsync(async () =>
                {
                    var bill = request.PharmacyBillId > 0
                        ? await _db.PharmacyBills.FirstAsync(b => b.Id == request.PharmacyBillId)
                        : await _pharmacy.GetOrOpenPharmacyBillAsync(patientId, request.HospitalId, _store.User.Name);
                    (line.PharmacyBillId, billNumber) = (bill.Id, bill.BillNumber);
                    await _pharmacy.CreatePrescriptionAsync(line);
                    foreach (var f in findings)
                        _db.ClinicalAlerts.Add(new ClinicalAlert
                        {
                            PatientId = patientId, HospitalId = bill.HospitalId, AlertType = f.AlertType, Severity = f.Severity, ClinicalRuleId = f.RuleId,
                            Message = ClinicalStore.Cut(f.Message.StartsWith(order.MedicineName, StringComparison.Ordinal) ? f.Message : $"{order.MedicineName}: {f.Message}", 1500),
                            SourceType = AlertSource, SourceId = line.Id,
                            Status = f.NeedsOverride ? ClinicalAlert.Overridden : ClinicalAlert.Acknowledged,
                            AnsweredBy = _store.User.Name, AnsweredAt = DateTime.Now,
                            AnswerNote = f.NeedsOverride ? reason : "Shown to the person who wrote the prescription."
                        });
                    await _db.SaveChangesAsync();
                });
            }
            catch
            {
                _db.ChangeTracker.Clear();
                throw;
            }
            await _store.AuditAsync("CREATE", "Prescription", line.Id, $"Medicine: {line.MedicineId}, Dosage: {line.Dosage}, Quantity: {line.Quantity}{(reason == "" ? "" : ". Alert overridden: " + reason)}");
            return new(line, billNumber, findings, hasLimit);
        }

        /// <summary>The reason of the doctor, or empty when nothing needs a decision. A reason only counts for the alerts it was written for.</summary>
        private string Decide(IReadOnlyList<CheckFinding> findings, PrescriptionRequest request)
        {
            if (!findings.Any(f => f.NeedsOverride)) return "";
            if (!_store.User.IsDoctor) throw new OverrideNeededException(findings, "An alert needs the decision of a doctor. Nothing was saved. Choose another medicine, or ask a doctor to write this prescription.");
            var reason = request.OverrideReason?.Trim() ?? "";
            if (reason == "") throw new OverrideNeededException(findings);
            if (reason.Length > 1000) throw new OverrideNeededException(findings, "The reason is too long (at most 1000 characters).");
            if (request.AlertsSeen != Fingerprint(findings)) throw new OverrideNeededException(findings, "The alerts are not the ones your reason was written for. Read them again and confirm the reason.");
            return reason;
        }

        /// <summary>General staff may write prescriptions but not read charts: they see that there is an alert, not what it says about the patient.</summary>
        public async Task<bool> MayReadAsync(int patientId)
        {
            if (!ClinicalRoles.ChartReaders.Split(',').Any(_store.User.IsInRole)) return false;
            try { await _chart.RequireAccessAsync(patientId); return true; }
            catch (ClinicalException) { return false; }
        }

        public Task<List<ClinicalAlert>> AlertsAsync(int prescriptionId) =>
            _db.ClinicalAlerts.AsNoTracking().Where(a => a.SourceType == AlertSource && a.SourceId == prescriptionId).OrderBy(a => a.Id).ToListAsync();
    }
}
