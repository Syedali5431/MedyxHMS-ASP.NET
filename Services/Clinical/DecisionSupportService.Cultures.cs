using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Compares a medicine with the reported cultures of the patient. Nothing is concluded from groups or names: only an
// antibiotic the laboratory itself reported as resistant, and only for the medicines the hospital has linked to it.
namespace MedyxHMS.Services.Clinical
{
    public partial class DecisionSupportService
    {
        public const string CultureDays = "Clinical:CultureAlertDays";

        /// <param name="labResultId">Only this culture; null: all of the last days.</param>
        public async Task<List<CheckFinding>> ResistanceFindingsAsync(int patientId, int? medicineId, int? labResultId = null)
        {
            var findings = new List<CheckFinding>();
            if (medicineId == null) return findings;
            // As with allergies, a culture of another hospital of the group counts too.
            var antibiotics = await _db.AntibioticMedicines.IgnoreQueryFilters().AsNoTracking().Where(l => l.MedicineId == medicineId).Select(l => new { l.AntibioticId, l.Antibiotic.Name }).ToListAsync();
            if (antibiotics.Count == 0) return findings;
            var ids = antibiotics.Select(a => a.AntibioticId).ToHashSet();
            var names = antibiotics.Select(a => a.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var since = DateTime.Today.AddDays(-Math.Clamp(await _store.IntSettingAsync(CultureDays, 30), 1, 365));
            var reports = await _db.CultureReleases.IgnoreQueryFilters().AsNoTracking()
                .Where(r => r.CultureReport.LabResult.PatientId == patientId && (labResultId == null ? (r.CultureReport.LabResult.CollectedAt ?? r.CultureReport.LabResult.OrderDate) >= since : r.CultureReport.LabResultId == labResultId))
                .Select(r => new { Release = r, Day = r.CultureReport.LabResult.CollectedAt ?? r.CultureReport.LabResult.OrderDate, r.CultureReport.LabResult.SampleType, r.CultureReport.LabResult.Status }).ToListAsync();
            foreach (var last in reports.GroupBy(r => r.Release.CultureReportId).Select(g => g.OrderByDescending(r => r.Release.Number).First()).Where(r => r.Status != "Cancelled").OrderByDescending(r => r.Day))
                foreach (var isolate in MicrobiologyService.Read(last.Release).Isolates.Where(i => i.Meaning != CultureIsolate.Contamination))
                    foreach (var line in isolate.Lines.Where(l => l.Result == CultureSensitivity.Resistant && (ids.Contains(l.AntibioticId) || names.Contains(l.Antibiotic))))
                        findings.Add(new("Resistance", "Critical", $"{isolate.Organism} is resistant to {line.Antibiotic} in the culture of {last.Day:dd-MMM-yyyy} ({last.SampleType}{(last.Release.Kind == CultureRelease.Preliminary ? ", preliminary" : "")})."));
            return findings;
        }
    }
}
