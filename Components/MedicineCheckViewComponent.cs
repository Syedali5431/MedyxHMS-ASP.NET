using MedyxHMS.Data;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: The line on pages of a hospital stay that says whether the medicines still have to be compared.
namespace MedyxHMS.Components
{
    public class MedicineCheckViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        private readonly MedicineReconciliationService _medicines;
        private readonly MedyxHMS.Services.Interfaces.INavAccessService _nav;
        public MedicineCheckViewComponent(ApplicationDbContext db, MedicineReconciliationService medicines, MedyxHMS.Services.Interfaces.INavAccessService nav)
        {
            _db = db;
            _medicines = medicines;
            _nav = nav;
        }

        public async Task<IViewComponentResult> InvokeAsync(int patientId = 0, int admissionId = 0, bool leaving = false)
        {
            if (!await _nav.CanAccessAsync("/MedicineReconciliation")) return Content("");
            if (admissionId > 0) patientId = await _db.IPDAdmissions.Where(a => a.Id == admissionId).Select(a => a.PatientId).FirstOrDefaultAsync();
            var stay = (await _medicines.OpenStaysAsync(patientId)).FirstOrDefault();
            ViewBag.Leaving = leaving;
            return stay == null ? Content("") : View(stay);
        }
    }
}
