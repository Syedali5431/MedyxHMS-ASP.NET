using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Emergency visits from arrival and triage to discharge, admission or transfer.
namespace MedyxHMS.Services.Clinical
{
    public class EmergencyService
    {
        public static readonly string[] ArrivalModes = { "Walk-in", "Ambulance", "Police", "Referral", "Transfer" };
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly IBedService _beds;
        private readonly IIPDService _ipd;
        private readonly IBillingService _billing;
        private readonly Data.ApplicationDbContext _db;

        public EmergencyService(ClinicalStore store, ChartService chart, DecisionSupportService support, IBedService beds, IIPDService ipd, IBillingService billing)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _beds = beds;
            _ipd = ipd;
            _billing = billing;
            _db = store.Db;
        }

        public async Task<EmergencyVisit> RegisterAsync(int patientId, string? arrivalMode, string? complaint, string? accompaniedBy)
        {
            if (!await _db.Patients.AnyAsync(p => p.Id == patientId && p.IsActive)) throw new ClinicalException("Choose the patient. Register a new patient first when the person has no record.");
            var open = await _db.EmergencyVisits.IgnoreQueryFilters().Where(v => v.PatientId == patientId && v.DispositionAt == null).Select(v => v.VisitNumber).FirstOrDefaultAsync();
            if (open != null) throw new ClinicalException($"This patient already has an open emergency visit ({open}).");
            var visit = new EmergencyVisit
            {
                PatientId = patientId,
                ArrivalMode = ClinicalStore.OneOf(arrivalMode, "Arrived by", ArrivalModes),
                PresentingComplaint = ClinicalStore.Required(complaint, "Presenting complaint", 500),
                AccompaniedBy = ClinicalStore.Cut(accompaniedBy, 150),
                CreatedBy = _store.User.Name
            };
            await _store.AddNumberedAsync(visit, "ED", (v, n) => v.VisitNumber = n, v => v.Id);
            await _store.AuditAsync("CREATE", "EmergencyVisit", visit.Id, $"{visit.VisitNumber}, patient {patientId}");
            return visit;
        }

        private async Task<EmergencyVisit> OpenVisitAsync(int id)
        {
            var visit = await _db.EmergencyVisits.Include(v => v.TriageCategory).FirstOrDefaultAsync(v => v.Id == id) ?? throw new ClinicalException("The emergency visit was not found.");
            await _chart.RequireAccessAsync(visit.PatientId);
            if (!visit.IsOpen) throw new ClinicalException("This emergency visit is closed.");
            return visit;
        }

        /// <summary>Triage, or triage again when the patient's condition changes; every assessment is kept in the audit trail.</summary>
        public async Task TriageAsync(int id, int categoryId, string? notes)
        {
            _store.User.RequireClinician();
            var visit = await OpenVisitAsync(id);
            var category = await _db.TriageCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive) ?? throw new ClinicalException("Choose a triage category.");
            var before = visit.TriageCategory?.Name ?? "none";
            visit.TriageCategoryId = category.Id;
            visit.TriageCategory = category;
            visit.TriageNotes = ClinicalStore.Required(notes, "Triage findings", 2000);
            visit.TriagedAt = DateTime.Now;
            visit.TriagedBy = _store.User.Name;
            visit.EscalatedAt = null;
            visit.EscalationLevel = 0;
            if (visit.Status == EmergencyVisit.AwaitingTriage) visit.Status = EmergencyVisit.Waiting;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("TRIAGE", "EmergencyVisit", id, $"{before} to {category.Name}: {visit.TriageNotes}");
        }

        /// <summary>A doctor starts treatment; the waiting clock stops.</summary>
        public async Task StartTreatmentAsync(int id, int doctorId)
        {
            _store.User.RequireClinician();
            var visit = await OpenVisitAsync(id);
            if (visit.TriagedAt == null) throw new ClinicalException("Triage the patient first.");
            if (!await _db.Doctors.AnyAsync(d => d.Id == doctorId && d.IsActive)) throw new ClinicalException("Choose the treating doctor.");
            visit.DoctorId = doctorId;
            visit.SeenAt ??= DateTime.Now;
            visit.Status = EmergencyVisit.InTreatment;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("TREAT", "EmergencyVisit", id, $"Doctor {doctorId}");
        }

        public async Task SetObservationAsync(int id, bool observe)
        {
            _store.User.RequireClinician();
            var visit = await OpenVisitAsync(id);
            if (visit.SeenAt == null) throw new ClinicalException("A doctor must see the patient first.");
            visit.Status = observe ? EmergencyVisit.Observation : EmergencyVisit.InTreatment;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "EmergencyVisit", id, visit.Status);
        }

        public async Task AssignBedAsync(int id, int bedId)
        {
            _store.User.RequireClinician();
            var visit = await OpenVisitAsync(id);
            await _store.InTransactionAsync(async () =>
            {
                if (visit.BedId.HasValue) await ReleaseBedAsync(visit.BedId.Value, visit.PatientId);
                Check(await _beds.AssignBedAsync(bedId, visit.PatientId, _store.User.IsManager ? "Admin" : _store.User.ClinicalRole));
                visit.BedId = bedId;
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("ASSIGN_BED", "EmergencyVisit", id, $"Bed {bedId}");
        }

        private async Task ReleaseBedAsync(int bedId, int patientId)
        {
            // Only free the bed when this patient is still in it.
            if (await _db.Beds.AnyAsync(b => b.Id == bedId && b.Status == "Occupied" && b.PatientId == patientId))
                Check(await _beds.ReleaseBedAsync(bedId));
        }

        private static void Check((bool Success, string Error) result)
        {
            if (!result.Success) throw new ClinicalException(result.Error);
        }

        public async Task DischargeAsync(int id, string? diagnosis, string? notes)
        {
            _store.User.RequireDoctor("discharge a patient from the emergency department");
            var visit = await OpenVisitAsync(id);
            if (visit.SeenAt == null) throw new ClinicalException("A doctor must see the patient before discharge.");
            await FinishAsync(visit, EmergencyVisit.Discharged, ClinicalStore.Required(diagnosis, "Diagnosis", 1000), ClinicalStore.Required(notes, "Discharge instructions", 4000));
        }

        public async Task TransferAsync(int id, string? diagnosis, string? destination, string? notes)
        {
            _store.User.RequireDoctor("transfer a patient");
            var visit = await OpenVisitAsync(id);
            visit.TransferredTo = ClinicalStore.Required(destination, "Destination", 200);
            await FinishAsync(visit, EmergencyVisit.Transferred, ClinicalStore.Required(diagnosis, "Diagnosis", 1000), ClinicalStore.Required(notes, "Handover notes", 4000));
        }

        public async Task LeftAsync(int id, string? notes)
        {
            var visit = await OpenVisitAsync(id);
            if (visit.SeenAt != null) throw new ClinicalException("The patient has been seen by a doctor. Use discharge or transfer.");
            await FinishAsync(visit, EmergencyVisit.LeftBeforeTreatment, visit.Diagnosis, ClinicalStore.Required(notes, "What happened", 4000));
        }

        /// <summary>Creates the in-patient admission and moves the patient to the ward bed.</summary>
        public async Task<int> AdmitAsync(int id, int doctorId, int bedId, string? diagnosis, string? notes)
        {
            _store.User.RequireDoctor("admit a patient");
            var visit = await OpenVisitAsync(id);
            if (visit.SeenAt == null) throw new ClinicalException("A doctor must see the patient before admission.");
            var text = ClinicalStore.Required(diagnosis, "Diagnosis", 1000);
            var plan = ClinicalStore.Required(notes, "Plan for the ward", 4000);
            if (!await _db.Doctors.AnyAsync(d => d.Id == doctorId && d.IsActive)) throw new ClinicalException("Choose the doctor for the ward.");
            if (await _db.IPDAdmissions.IgnoreQueryFilters().AnyAsync(a => a.PatientId == visit.PatientId && a.Status == "Admitted")) throw new ClinicalException("This patient is already admitted.");
            var bed = await _db.Beds.AsNoTracking().Include(b => b.Ward).FirstOrDefaultAsync(b => b.Id == bedId && b.IsActive) ?? throw new ClinicalException("Choose a bed.");
            if (bed.Status != "Available" && bedId != visit.BedId) throw new ClinicalException($"Bed {bed.BedNumber} is not free (it is {bed.Status.ToLowerInvariant()}).");
            if (bed.RequiresAdminApproval && !_store.User.IsManager) throw new ClinicalException("This bed needs an administrator's approval. Ask an administrator to admit the patient to it.");

            var admission = new IPDAdmission
            {
                PatientId = visit.PatientId, DoctorId = doctorId, BedId = bedId, AdmissionDate = DateTime.Now, AdmissionType = "Emergency", Diagnosis = text, Treatment = plan,
                Notes = $"Admitted from emergency visit {visit.VisitNumber}.", DailyCharges = bed.DailyCharges, CreatedBy = _store.User.Name
            };
            await _store.InTransactionAsync(async () =>
            {
                if (visit.BedId.HasValue && visit.BedId != bedId) await ReleaseBedAsync(visit.BedId.Value, visit.PatientId);
                await _ipd.CreateIPDAdmissionAsync(admission);
                visit.IPDAdmissionId = admission.Id;
                visit.BedId = null;
                await FinishCoreAsync(visit, EmergencyVisit.Admitted, text, plan);
            });
            await _store.AuditAsync("ADMIT", "EmergencyVisit", id, $"Admission {admission.Id}, bed {bedId}");
            return admission.Id;
        }

        private async Task FinishAsync(EmergencyVisit visit, string status, string diagnosis, string notes)
        {
            await _store.InTransactionAsync(async () =>
            {
                if (visit.BedId.HasValue) await ReleaseBedAsync(visit.BedId.Value, visit.PatientId);
                await FinishCoreAsync(visit, status, diagnosis, notes);
            });
            await _store.AuditAsync("DISPOSITION", "EmergencyVisit", visit.Id, $"{visit.VisitNumber}: {status}");
        }

        private async Task FinishCoreAsync(EmergencyVisit visit, string status, string diagnosis, string notes)
        {
            visit.Status = status;
            visit.Diagnosis = diagnosis;
            visit.DispositionNotes = notes;
            visit.DispositionAt = DateTime.Now;
            visit.DispositionBy = _store.User.Name;
            await _db.SaveChangesAsync();

            // Optional attendance charge set by the hospital; someone who left untreated is not charged.
            var feeText = await _store.SettingAsync("Emergency:VisitFee", "0");
            if (status != EmergencyVisit.LeftBeforeTreatment && decimal.TryParse(feeText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var fee) && fee > 0)
            {
                var bill = await _billing.CreateBillAsync(new Bill
                {
                    PatientId = visit.PatientId, HospitalId = visit.HospitalId, BillDate = DateTime.Now, DueDate = DateTime.Today, TotalAmount = fee, BillType = "Emergency",
                    Notes = $"Emergency visit {visit.VisitNumber}", CreatedBy = _store.User.Name,
                    BillItems = new List<BillItem> { new() { ItemName = "Emergency attendance", ItemType = "Service", Quantity = 1, UnitPrice = fee, TotalPrice = fee, Description = visit.VisitNumber } }
                });
                visit.BillId = bill.Id;
                await _db.SaveChangesAsync();
            }
        }

        /// <summary>Alerts the team when a triaged patient waits longer than the category allows, and again after each further period.</summary>
        public async Task<int> EscalateWaitsAsync()
        {
            var now = DateTime.Now;
            var waiting = await _db.EmergencyVisits.Include(v => v.TriageCategory).Where(v => v.DispositionAt == null && v.SeenAt == null && v.TriageCategoryId != null).ToListAsync();
            var count = 0;
            foreach (var visit in waiting.Where(v => v.IsOverdue(now)))
            {
                var repeat = Math.Max(15, visit.TriageCategory!.TargetMinutes);
                if (visit.EscalatedAt > now.AddMinutes(-repeat)) continue;
                visit.EscalatedAt = now;
                visit.EscalationLevel++;
                await _db.SaveChangesAsync();
                await _support.RaiseAsync(visit.PatientId, visit.HospitalId, new("Emergency wait", visit.TriageCategory.Level <= 2 ? "Critical" : "Warning",
                    $"{visit.VisitNumber}: triaged \"{visit.TriageCategory.Name}\", waiting {(int)(now - visit.ArrivedAt).TotalMinutes} minutes (target {visit.TriageCategory.TargetMinutes})."), "EmergencyVisit", visit.Id);
                count++;
            }
            return count;
        }

        public async Task SaveCategoryAsync(int id, int level, string? name, string? colour, int targetMinutes, string? description, bool isActive)
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can change triage categories.");
            if (level is < 1 or > 9) throw new ClinicalException("The level must be from 1 to 9.");
            if (targetMinutes is < 0 or > 1440) throw new ClinicalException("The target time must be from 0 to 1440 minutes.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(colour ?? "", "^#[0-9a-fA-F]{6}$")) throw new ClinicalException("Choose a colour.");
            var category = id == 0 ? new TriageCategory() : await _db.TriageCategories.FindAsync(id) ?? throw new ClinicalException("The category was not found.");
            category.Level = level;
            category.Name = ClinicalStore.Required(name, "Name", 60);
            category.Colour = colour!;
            category.TargetMinutes = targetMinutes;
            category.Description = ClinicalStore.Cut(description, 500);
            category.IsActive = isActive;
            if (id == 0) _db.TriageCategories.Add(category);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(id == 0 ? "CREATE" : "UPDATE", "TriageCategory", category.Id, $"{level} {category.Name}, {targetMinutes} minutes");
        }
    }
}
