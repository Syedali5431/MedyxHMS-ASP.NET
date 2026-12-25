using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Contains application code for BillingService and its related runtime behavior.
namespace MedyxHMS.Services.Implementations
{
    public class BillingService : IBillingService
    {
        private readonly ApplicationDbContext _context;
        private readonly ISystemNotificationService _systemNotificationService;

        public BillingService(ApplicationDbContext context, ISystemNotificationService systemNotificationService)
        {
            _context = context;
            _systemNotificationService = systemNotificationService;
        }

        public async Task<IEnumerable<Bill>> GetAllBillsAsync()
        {
            return await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.BillItems)
                .Include(b => b.Payments)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();
        }

        public async Task<Bill> GetBillByIdAsync(int id)
        {
            return await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.BillItems)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        private const string VisitNote = "OPD consultation bill for OPD Visit ID: ";

        /// <summary>The note that connects a bill with the visit it was made for.</summary>
        public static string NoteForVisit(int visitId) => VisitNote + visitId;

        private static int? VisitOf(Bill bill) =>
            bill.Notes != null && bill.Notes.StartsWith(VisitNote, StringComparison.Ordinal) && int.TryParse(bill.Notes.AsSpan(VisitNote.Length), out var id) ? id : null;

        public async Task<Bill> CreateBillAsync(Bill bill)
        {
            bill.BillNumber = GenerateBillNumber();
            bill.CreatedDate = DateTime.Now;
            // Nothing is paid on a new bill: money is booked with ProcessPaymentAsync, so it is always in the income reports.
            bill.Status = "Unpaid";
            bill.PaidAmount = 0;
            bill.PendingAmount = bill.TotalAmount;

            _context.Bills.Add(bill);
            await _context.SaveChangesAsync();

            await NotifyInvoiceChangeAsync(bill, "Invoice generated", "InvoiceCreated");

            return bill;
        }

        public async Task<Bill> UpdateBillAsync(Bill bill)
        {
            var existingBill = await _context.Bills.FindAsync(bill.Id);
            if (existingBill == null)
                return null;

            existingBill.TotalAmount = bill.TotalAmount;
            existingBill.PaidAmount = bill.PaidAmount;
            existingBill.PendingAmount = bill.TotalAmount - bill.PaidAmount;
            existingBill.Status = GetBillStatus(existingBill.PendingAmount, existingBill.TotalAmount);
            existingBill.Notes = bill.Notes;

            await _context.SaveChangesAsync();

            await NotifyInvoiceChangeAsync(existingBill, "Invoice updated", "InvoiceUpdated");
            return existingBill;
        }

        private async Task NotifyInvoiceChangeAsync(Bill bill, string title, string notificationType)
        {
            var persistedBill = await _context.Bills
                .Include(b => b.Patient)
                .FirstOrDefaultAsync(b => b.Id == bill.Id);

            if (persistedBill == null)
                return;

            var message = $"{title}: {persistedBill.BillNumber} for patient {persistedBill.Patient?.FirstName} {persistedBill.Patient?.LastName}.";

            if (persistedBill.Patient?.UserId != null)
            {
                await _systemNotificationService.CreateForUserAsync(
                    persistedBill.Patient.UserId,
                    title,
                    message,
                    notificationType,
                    "Bill",
                    persistedBill.Id.ToString(),
                    persistedBill.PatientId);
            }

            await _systemNotificationService.NotifyRolesAsync(
                new[] { "Admin", "SuperAdmin", "Receptionist", "Accountant" },
                title,
                message,
                notificationType,
                "Bill",
                persistedBill.Id.ToString());
        }

        public async Task<bool> DeleteBillAsync(int id)
        {
            var bill = await _context.Bills.FindAsync(id);
            if (bill == null)
                return false;

            _context.Bills.Remove(bill);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Bill>> GetBillsByPatientAsync(int patientId)
        {
            return await _context.Bills
                .Include(b => b.BillItems)
                .Include(b => b.Payments)
                .Where(b => b.PatientId == patientId)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> ProcessPaymentAsync(Payment payment, bool notMoreThanOwed = false)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                payment.PaymentDate = DateTime.Now;
                payment.Status = "Completed";

                // Update bill
                // The row is locked until the end: two payments at the same moment must not overwrite each other's sum.
                await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Bills WITH (UPDLOCK, HOLDLOCK) WHERE Id = {payment.BillId}");
                var bill = await _context.Bills.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == payment.BillId);
                if (bill != null) await _context.Entry(bill).ReloadAsync();
                // Without its bill a payment would be money nobody can explain. A refund is booked as an amount below zero.
                if (bill == null || payment.Amount == 0 || (notMoreThanOwed && (payment.Amount < 0 || payment.Amount > bill.TotalAmount - bill.PaidAmount)))
                {
                    await transaction.RollbackAsync();
                    _context.Entry(payment).State = EntityState.Detached;
                    return false;
                }
                _context.Payments.Add(payment);
                bill.PaidAmount += payment.Amount;
                bill.PendingAmount = bill.TotalAmount - bill.PaidAmount;
                bill.Status = GetBillStatus(bill.PendingAmount, bill.TotalAmount);

                // The visit shows what happened to the bill of its consultation.
                if (VisitOf(bill) is { } visitId && await _context.OPDVisits.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == visitId && v.PatientId == bill.PatientId) is { } visit)
                    visit.PaymentStatus = bill.Status == "Paid" ? "Paid" : "Pending";

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<decimal> GetTotalRevenueAsync(DateTime startDate, DateTime endDate)
        {
            // A date without a time means the whole day.
            if (endDate.TimeOfDay == TimeSpan.Zero) endDate = endDate.AddDays(1).AddTicks(-1);
            return await _context.Payments
                .Where(p => p.PaymentDate >= startDate && p.PaymentDate <= endDate && p.Status == "Completed")
                .SumAsync(p => p.Amount);
        }

        private string GenerateBillNumber()
        {
            // Generate bill number: BILL + YYYYMMDD + sequential number
            var datePart = DateTime.Now.ToString("yyyyMMdd");
            var lastBill = _context.Bills
                .IgnoreQueryFilters() // bill numbers are unique across all hospitals of the group
                .Where(b => b.BillNumber.StartsWith($"BILL{datePart}"))
                .OrderByDescending(b => b.Id)
                .FirstOrDefault();

            int sequentialNumber = 1;
            if (lastBill != null)
            {
                var lastNumber = lastBill.BillNumber.Substring(12); // Remove "BILLYYYYMMDD"
                if (int.TryParse(lastNumber, out int num))
                    sequentialNumber = num + 1;
            }

            return $"BILL{datePart}{sequentialNumber:D4}";
        }

        private string GetBillStatus(decimal pendingAmount, decimal totalAmount = 0)
        {
            if (pendingAmount <= 0)
                return "Paid";
            else if (totalAmount > 0 && pendingAmount < totalAmount)
                return "Partially Paid";
            else
                return "Unpaid";
        }
    }
}
