using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: The one rule for which test results a patient may see: laboratory results after a pathologist has signed them, imaging
// reports after the radiologist has authorised them. Before that the patient sees that the test is being worked on, without values.
namespace MedyxHMS.Services.Privacy
{
    public sealed class ReleasedResults
    {
        public const string Waiting = "Not released yet";
        /// <summary>For hospitals without a pathologist in the system: finished results count as released without a signature.</summary>
        public const string UnsignedSetting = "Portal:ShowUnsignedResults";
        private readonly ApplicationDbContext _db;
        public ReleasedResults(ApplicationDbContext db) => _db = db;

        public static bool IsReleased(LabResult r, bool unsignedToo) => r.Status == "Completed" && (unsignedToo || r.SignedOffAt != null);
        /// <summary>Reports from before the imaging worklist have no study record; there the finished report is the release.</summary>
        public static bool IsReleased(RadiologyResult r, bool hasStudy, bool authorised) => r.Status == "Completed" && (!hasStudy || authorised);

        public async Task<List<LabResult>> LabsAsync(int patientId)
        {
            var unsignedToo = await _db.Settings.AsNoTracking().Where(s => s.Key == UnsignedSetting).Select(s => s.Value).FirstOrDefaultAsync() == "true";
            var all = await _db.LabResults.AsNoTracking().Include(r => r.LabTest).Where(r => r.PatientId == patientId).OrderByDescending(r => r.ResultDate ?? r.OrderDate).ToListAsync();
            foreach (var r in all.Where(r => !IsReleased(r, unsignedToo)))
            {
                r.ResultValue = r.Interpretation = r.Notes = r.PerformedBy = r.VerifiedBy = string.Empty;
                if (r.Status != "Cancelled") r.Status = Waiting;
            }
            return all;
        }

        public async Task<List<RadiologyResult>> ImagingAsync(int patientId)
        {
            var all = await _db.RadiologyResults.AsNoTracking().Include(r => r.RadiologyTest).Where(r => r.PatientId == patientId).OrderByDescending(r => r.ResultDate ?? r.OrderDate).ToListAsync();
            var ids = all.Select(r => r.Id).ToList();
            var studies = await _db.ImagingStudies.IgnoreQueryFilters().AsNoTracking().Where(s => ids.Contains(s.RadiologyResultId)).Select(s => new { s.RadiologyResultId, Authorised = s.AuthorisedAt != null }).ToListAsync();
            foreach (var r in all)
            {
                var mine = studies.Where(s => s.RadiologyResultId == r.Id).ToList();
                if (IsReleased(r, mine.Count > 0, mine.Any(s => s.Authorised))) continue;
                r.Findings = r.Impression = r.Notes = r.ImagePath = r.PerformedBy = r.VerifiedBy = string.Empty;
                if (r.Status != "Cancelled") r.Status = Waiting;
            }
            return all;
        }
    }
}
