using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Contains application code for IPDService and its related runtime behavior.
namespace MedyxHMS.Services.Implementations
{
    public class IPDService : IIPDService
    {
        private readonly ApplicationDbContext _context;
        private const string IpdBillingNotePrefix = "IPD daily charges bill for IPD Admission ID:";

        private readonly MedicalRecordService _records;

        public IPDService(ApplicationDbContext context)
        {
            _context = context;
            // Each admission is also the patient's medical record of that stay.
            _records = new MedicalRecordService(context);
        }

        public async Task<IEnumerable<IPDAdmission>> GetAllIPDAdmissionsAsync()
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.Department)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .OrderByDescending(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<IPDAdmission> GetIPDAdmissionByIdAsync(int id)
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<IPDAdmission> CreateIPDAdmissionAsync(IPDAdmission admission)
        {
            admission.CreatedDate = DateTime.Now;
            admission.Status = "Admitted";

            // Update bed status if bed is assigned
            if (await _context.IPDAdmissions.IgnoreQueryFilters().AnyAsync(a => a.PatientId == admission.PatientId && a.Status == "Admitted"))
                throw new InvalidOperationException("This patient is already admitted. Discharge or transfer the open admission first.");
            if (admission.BedId.HasValue)
                await OccupyBedAsync(admission.BedId.Value, admission.PatientId);

            _context.IPDAdmissions.Add(admission);
            await _context.SaveChangesAsync();
            await _records.SyncIpdAdmissionAsync(admission.Id);
            return admission;
        }

        public async Task<IPDAdmission> UpdateIPDAdmissionAsync(IPDAdmission admission)
        {
            // Handle bed status changes
            // Read without tracking: the edited admission is usually the tracked one, and comparing it with itself hides a bed change.
            var existingAdmission = await _context.IPDAdmissions.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == admission.Id);

            if (existingAdmission != null)
            {
                // If bed changed, update bed statuses
                if (existingAdmission.BedId != admission.BedId)
                {
                    if (existingAdmission.BedId.HasValue)
                        await VacateBedAsync(existingAdmission.BedId.Value);
                    if (admission.BedId.HasValue && admission.Status == "Admitted")
                        await OccupyBedAsync(admission.BedId.Value, admission.PatientId);
                }

                // If discharging patient, free up bed
                if (admission.Status == "Discharged" && existingAdmission.Status != "Discharged")
                {
                    if (admission.BedId.HasValue)
                        await VacateBedAsync(admission.BedId.Value);
                    await MedyxHMS.Services.Clinical.MedicineReconciliationService.OnDischargeAsync(_context, admission);
                    await MedyxHMS.Services.Clinical.EarlyWarningService.OnDischargeAsync(_context, admission);
                }
            }

            _context.IPDAdmissions.Update(admission);
            await _context.SaveChangesAsync();
            await _records.SyncIpdAdmissionAsync(admission.Id);
            return admission;
        }

        /// <summary>Puts the patient in the bed. A bed is taken when it is free, reserved for this patient or already theirs.</summary>
        private async Task OccupyBedAsync(int bedId, int patientId)
        {
            var bed = await _context.Beds.FindAsync(bedId) ?? throw new InvalidOperationException("The chosen bed was not found.");
            if (bed.Status == "Reserved")
            {
                var reservation = await _context.BedReservations.FirstOrDefaultAsync(r => r.BedId == bedId && r.Status == "Active" && r.PatientId == patientId)
                    ?? throw new InvalidOperationException($"Bed {bed.BedNumber} is reserved for another patient. Choose another bed.");
                reservation.Status = "Used";
            }
            else if (bed.Status != "Available" && !(bed.Status == "Occupied" && bed.PatientId == patientId))
            {
                throw new InvalidOperationException($"Bed {bed.BedNumber} is no longer free (it is {bed.Status.ToLowerInvariant()}). Choose another bed.");
            }
            if (await BedService.OtherBedAsync(_context, patientId, bedId) is { } other)
                throw new InvalidOperationException($"This patient is already in bed {other}. Release that bed first.");
            bed.Status = "Occupied";
            bed.PatientId = patientId;
            bed.LastUpdated = DateTime.Now;
        }

        /// <summary>The patient leaves the bed: it must be cleaned before the next patient can be placed in it.</summary>
        private async Task VacateBedAsync(int bedId)
        {
            var bed = await _context.Beds.FindAsync(bedId);
            if (bed == null || bed.Status != "Occupied") return;
            bed.Status = "Cleaning";
            bed.PatientId = null;
            bed.LastUpdated = DateTime.Now;
        }

        public async Task<bool> DeleteIPDAdmissionAsync(int id)
        {
            var admission = await _context.IPDAdmissions.FindAsync(id);
            if (admission == null)
                return false;

            // Free up bed if occupied
            if (admission.BedId.HasValue && admission.Status == "Admitted")
                await VacateBedAsync(admission.BedId.Value);

            _context.IPDAdmissions.Remove(admission);
            await _records.RemoveForSourceAsync(MedicalRecordService.IpdSource, id);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<IPDAdmission>> GetIPDAdmissionsByPatientAsync(int patientId)
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .Where(a => a.PatientId == patientId)
                .OrderByDescending(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<IPDAdmission>> GetIPDAdmissionsByDoctorAsync(int doctorId)
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .Where(a => a.DoctorId == doctorId)
                .OrderByDescending(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<IPDAdmission>> GetIPDAdmissionsByStatusAsync(string status)
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .Where(a => a.Status == status)
                .OrderByDescending(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<IPDAdmission>> GetCurrentIPDAdmissionsAsync()
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .Where(a => a.Status == "Admitted")
                .OrderBy(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<bool> DischargePatientAsync(int admissionId, DateTime dischargeDate)
        {
            var admission = await _context.IPDAdmissions
                .Include(a => a.Bed)
                .FirstOrDefaultAsync(a => a.Id == admissionId);

            if (admission == null || admission.Status == "Discharged")
                return false;

            admission.DischargeDate = dischargeDate;
            admission.Status = "Discharged";

            await CreateOrUpdateDischargeBillAsync(admission);

            // Free up bed
            if (admission.BedId.HasValue)
                await VacateBedAsync(admission.BedId.Value);

            // The hospital orders end, and the home list becomes what was decided for home.
            await MedyxHMS.Services.Clinical.MedicineReconciliationService.OnDischargeAsync(_context, admission);
            await MedyxHMS.Services.Clinical.EarlyWarningService.OnDischargeAsync(_context, admission);

            await _context.SaveChangesAsync();
            await _records.SyncIpdAdmissionAsync(admission.Id);
            return true;
        }

        private async Task CreateOrUpdateDischargeBillAsync(IPDAdmission admission)
        {
            if (!admission.DischargeDate.HasValue)
            {
                return;
            }

            var admissionDays = Math.Max(1, (admission.DischargeDate.Value.Date - admission.AdmissionDate.Date).Days);
            var totalCharges = admission.DailyCharges * admissionDays;
            var noteMarker = $"{IpdBillingNotePrefix} {admission.Id}";

            // "Admission 1" must not find the bill of admission 12.
            var existingBill = (await _context.Bills
                .Include(b => b.BillItems)
                .Where(b => b.PatientId == admission.PatientId && b.BillType == "IPD" && b.Notes.Contains(noteMarker))
                .ToListAsync())
                .FirstOrDefault(b => System.Text.RegularExpressions.Regex.IsMatch(b.Notes, System.Text.RegularExpressions.Regex.Escape(noteMarker) + @"(?!\d)"));

            if (existingBill == null)
            {
                var bill = new Bill
                {
                    BillNumber = GenerateBillNumber(),
                    PatientId = admission.PatientId,
                    BillDate = admission.DischargeDate.Value,
                    DueDate = admission.DischargeDate.Value.Date,
                    TotalAmount = totalCharges,
                    PaidAmount = 0,
                    PendingAmount = totalCharges,
                    Status = "Unpaid",
                    BillType = "IPD",
                    Notes = noteMarker,
                    CreatedBy = admission.CreatedBy ?? "System",
                    BillItems = new List<BillItem>
                    {
                        new BillItem
                        {
                            ItemName = "IPD Daily Charges",
                            ItemType = "Service",
                            Quantity = admissionDays,
                            UnitPrice = admission.DailyCharges,
                            TotalPrice = totalCharges,
                            Description = $"Daily charges for {admissionDays} day(s), IPD Admission #{admission.Id}",
                            CreatedDate = DateTime.Now
                        }
                    }
                };

                _context.Bills.Add(bill);
                return;
            }

            existingBill.BillDate = admission.DischargeDate.Value;
            existingBill.DueDate = admission.DischargeDate.Value.Date;
            existingBill.Notes = noteMarker;
            existingBill.UpdatedDate = DateTime.Now;

            var dailyChargesItem = existingBill.BillItems.FirstOrDefault(i => i.ItemName == "IPD Daily Charges");
            if (dailyChargesItem == null)
            {
                existingBill.BillItems.Add(new BillItem
                {
                    ItemName = "IPD Daily Charges",
                    ItemType = "Service",
                    Quantity = admissionDays,
                    UnitPrice = admission.DailyCharges,
                    TotalPrice = totalCharges,
                    Description = $"Daily charges for {admissionDays} day(s), IPD Admission #{admission.Id}",
                    CreatedDate = DateTime.Now
                });
            }
            else
            {
                dailyChargesItem.Quantity = admissionDays;
                dailyChargesItem.UnitPrice = admission.DailyCharges;
                dailyChargesItem.TotalPrice = totalCharges;
                dailyChargesItem.Description = $"Daily charges for {admissionDays} day(s), IPD Admission #{admission.Id}";
            }

            // Other charges on the same bill stay part of the total, and a part payment stays visible.
            existingBill.TotalAmount = existingBill.BillItems.Sum(i => i.TotalPrice);
            existingBill.PendingAmount = Math.Max(0, existingBill.TotalAmount - existingBill.PaidAmount);
            existingBill.Status = existingBill.PendingAmount == 0 ? "Paid" : existingBill.PaidAmount > 0 ? "Partially Paid" : "Unpaid";
        }

        public async Task<IEnumerable<IPDAdmission>> GetIPDAdmissionsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.IPDAdmissions
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bed)
                    .ThenInclude(b => b.Ward)
                .Where(a => a.AdmissionDate >= startDate && a.AdmissionDate <= MedyxHMS.Extensions.DateRange.EndOfDay(endDate))
                .OrderByDescending(a => a.AdmissionDate)
                .ToListAsync();
        }

        public async Task<int> GetCurrentAdmissionCountAsync()
        {
            return await _context.IPDAdmissions
                .Where(a => a.Status == "Admitted")
                .CountAsync();
        }

        public async Task<decimal> GetIPDRevenueAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.IPDAdmissions
                .Where(a => a.DischargeDate.HasValue && a.DischargeDate >= startDate && a.DischargeDate <= endDate && a.Status == "Discharged")
                .SumAsync(a => (a.DischargeDate!.Value - a.AdmissionDate).Days * a.DailyCharges);
        }

        private string GenerateBillNumber()
        {
            var datePart = DateTime.Now.ToString("yyyyMMdd");
            var lastBill = _context.Bills
                .IgnoreQueryFilters() // bill numbers are unique across all hospitals of the group
                .Where(b => b.BillNumber.StartsWith($"BILL{datePart}"))
                .OrderByDescending(b => b.Id)
                .FirstOrDefault();

            var sequentialNumber = 1;
            if (lastBill != null)
            {
                var lastNumber = lastBill.BillNumber.Substring(12);
                if (int.TryParse(lastNumber, out var parsedNumber))
                {
                    sequentialNumber = parsedNumber + 1;
                }
            }

            return $"BILL{datePart}{sequentialNumber:D4}";
        }
    }
}
