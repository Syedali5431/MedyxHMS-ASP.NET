using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Prescriptions of outpatients in the form the checks compare. An order, an order set and a new prescription are
// all compared with the prescriptions whose days are not over, because the patient may still take these medicines.
namespace MedyxHMS.Services.Clinical
{
    public partial class DecisionSupportService
    {
        /// <summary>
        /// A prescription has words for the dose and the frequency, and no route. The words are only compared when they are
        /// understood in full, and the empty route makes a limit for one route "not checked".
        /// </summary>
        public static MedicationOrder AsOrder(int patientId, Medicine medicine, string dosage, string frequency)
        {
            var order = OrderService.Named(medicine);
            (order.PatientId, order.Dose, order.Frequency, order.Route, order.IsPrn) = (patientId, dosage, frequency, "", true);
            return order;
        }

        /// <summary>The prescriptions whose days are not over, of every hospital of the group. They are compared like open orders.</summary>
        public async Task<List<MedicationOrder>> CurrentPrescriptionsAsync(int patientId)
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
    }
}
