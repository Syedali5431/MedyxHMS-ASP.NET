using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: The strip at the top of every clinical page: who the patient is and which allergies they have, so that nobody
// works on the wrong chart.
namespace MedyxHMS.Components
{
    public sealed record PatientBannerModel(Patient Patient, List<PatientAllergy> Allergies, List<string> LegacyAllergies, bool Restricted, IPDAdmission? Admission, int OpenAlerts, string? TestedGroup, bool Reaction, List<string> EarlierNumbers, ResuscitationStatus? Care, DietOrder? Diet);

    public class PatientBannerViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        public PatientBannerViewComponent(ApplicationDbContext db) => _db = db;

        public async Task<IViewComponentResult> InvokeAsync(int patientId, bool allergiesOnly = false)
        {
            var patient = await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId);
            if (patient == null) return Content("");
            var stay = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Bed).ThenInclude(b => b.Ward).Include(a => a.Doctor).FirstOrDefaultAsync(a => a.PatientId == patientId && a.Status == "Admitted");
            // The desk sees the banner too, but not decisions about care.
            var clinical = ClinicalRoles.ChartReaders.Split(',').Any(HttpContext.User.IsInRole);
            return View(allergiesOnly ? "Allergies" : "Default", new PatientBannerModel(patient,
                await _db.PatientAllergies.AsNoTracking().Where(a => a.PatientId == patientId && a.Status == "Active").OrderBy(a => a.Substance).ToListAsync(),
                MedyxHMS.Services.Clinical.DecisionSupportService.LegacyAllergies(patient.Allergies).ToList(),
                await _db.PatientRestrictions.AnyAsync(r => r.PatientId == patientId && r.IsActive),
                stay,
                await _db.ClinicalAlerts.CountAsync(a => a.PatientId == patientId && a.Status == ClinicalAlert.Open),
                await _db.BloodGroupTests.Where(t => t.PatientId == patientId && t.Status == BloodGroupTest.Confirmed).OrderByDescending(t => t.ConfirmedAt).Select(t => t.BloodGroup).FirstOrDefaultAsync(),
                await _db.TransfusionReactions.IgnoreQueryFilters().AnyAsync(r => r.PatientId == patientId),
                await _db.PatientMerges.Where(m => m.KeptPatientId == patientId && m.UndoneAt == null).Select(m => m.RemovedNumber).ToListAsync(),
                clinical ? (await CareDecisionService.StatusOfAsync(_db, new[] { (patientId, stay?.AdmissionDate) }))[patientId] : null,
                clinical && stay != null ? DietService.Current(await _db.DietOrders.AsNoTracking().Where(o => o.IPDAdmissionId == stay.Id && o.CancelledAt == null).ToListAsync(), DateTime.Now) : null));
        }
    }
}
