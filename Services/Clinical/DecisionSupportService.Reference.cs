using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Compares a medicine with the reference data in use. When the reference cannot answer for a medicine, the
// prescriber is told so: silence must never look like "checked, no problem".
namespace MedyxHMS.Services.Clinical
{
    public partial class DecisionSupportService
    {
        public const string NotChecked = "Reference data missing";

        private async Task<List<CheckFinding>> ReferenceFindingsAsync(int patientId, int? medicineId, string medicine, IReadOnlyList<MedicationOrder> active, IReadOnlyList<(string Substance, string Detail)> allergies)
        {
            var findings = new List<CheckFinding>();
            var sets = await _db.MedicineReferenceSets.AsNoTracking().Where(s => s.Status == MedicineReferenceSet.Active).ToListAsync();
            if (sets.Count == 0) return findings;
            var setIds = sets.Select(s => s.Id).ToList();
            var medicineIds = active.Select(o => o.MedicineId).Append(medicineId).Where(id => id != null).Select(id => id!.Value).Distinct().ToList();
            // The patient may take a medicine that another hospital of the group has ordered: its link counts too.
            var links = await _db.MedicineLinks.IgnoreQueryFilters().AsNoTracking().Where(l => medicineIds.Contains(l.MedicineId)).ToListAsync();
            var codes = links.Select(l => l.Code).Distinct().ToList();
            var items = await _db.MedicineReferenceItems.AsNoTracking().Where(i => setIds.Contains(i.MedicineReferenceSetId) && codes.Contains(i.Code)).ToListAsync();
            List<MedicineReferenceItem> ItemsOf(int? id) => links.Where(l => l.MedicineId == id)
                .SelectMany(l => items.Where(i => i.Code == l.Code && i.CodeSystem.Equals(l.CodeSystem, StringComparison.OrdinalIgnoreCase))).ToList();

            var mine = ItemsOf(medicineId);
            if (mine.Count == 0)
            {
                findings.Add(new(NotChecked, "Information", $"{medicine} is not linked to the medicine reference in use. Interactions, contraindications and related allergies were not checked with it."));
                return findings;
            }
            var terms = mine.SelectMany(i => i.Terms).Distinct().ToList();
            var facts = await _db.MedicineReferenceFacts.AsNoTracking().Where(f => setIds.Contains(f.MedicineReferenceSetId) && (terms.Contains(f.SubjectA) || terms.Contains(f.SubjectB))).ToListAsync();
            string From(MedicineReferenceFact f) { var s = sets.First(x => x.Id == f.MedicineReferenceSetId); return $"Source: {f.Source} ({s.Name} {s.Version})"; }

            foreach (var (substance, detail) in allergies)
            {
                if (terms.Any(t => NamesMatch(t, substance)))
                    findings.Add(new("Allergy", "Critical", $"Recorded allergy to {substance} ({detail}). {medicine} contains or belongs to it according to the reference."));
                else foreach (var f in facts.Where(f => f.FactType == MedicineReferenceFact.CrossSensitivity && terms.Contains(f.SubjectA) && NamesMatch(f.SubjectB, substance)))
                    findings.Add(new("Allergy", "Critical", $"Recorded allergy to {substance} ({detail}). {f.Message} {From(f)}"));
            }

            foreach (var order in active)
            {
                var others = ItemsOf(order.MedicineId);
                if (others.Count == 0)
                {
                    findings.Add(new(NotChecked, "Information", $"The current medicine {order.MedicineName} is not linked to the medicine reference in use and was not compared."));
                    continue;
                }
                var otherTerms = others.SelectMany(i => i.Terms).ToHashSet();
                foreach (var f in facts.Where(f => f.FactType == MedicineReferenceFact.Interaction
                    && ((terms.Contains(f.SubjectA) && otherTerms.Contains(f.SubjectB)) || (terms.Contains(f.SubjectB) && otherTerms.Contains(f.SubjectA)))))
                    findings.Add(new("Interaction", f.Severity, $"{f.Message} Current medicine: {order.MedicineName}. {From(f)}"));
                var same = mine.SelectMany(i => MedicineReferenceItem.Split(i.Ingredients)).Intersect(others.SelectMany(i => MedicineReferenceItem.Split(i.Ingredients))).ToList();
                if (same.Count > 0)
                    findings.Add(new("Duplicate medicine", "Warning", $"{order.MedicineName} contains the same active ingredient: {string.Join(", ", same)}."));
                else if (mine.Select(i => i.DuplicateGroup).Where(g => g != "").Intersect(others.Select(i => i.DuplicateGroup)).FirstOrDefault() is { } group)
                    findings.Add(new("Duplicate therapy", "Warning", $"{order.MedicineName} belongs to the same group ({group}) according to the reference."));
            }

            var conditions = facts.Where(f => f.FactType == MedicineReferenceFact.Contraindication && terms.Contains(f.SubjectA)).ToList();
            if (conditions.Count > 0)
            {
                var problems = await _db.PatientProblems.AsNoTracking().Where(p => p.PatientId == patientId && p.Status == "Active").ToListAsync();
                foreach (var f in conditions)
                    if (problems.FirstOrDefault(p => $"{p.CodeSystem.Trim()}:{p.Code.Trim()}".Equals(f.SubjectB, StringComparison.OrdinalIgnoreCase)) is { } problem)
                        findings.Add(new("Contraindication", f.Severity, $"{f.Message} Recorded problem: {problem.Description}. {From(f)}"));
                if (problems.Count(p => p.Code.Trim() == "" || p.CodeSystem.Trim() == "") is > 0 and var uncoded)
                    findings.Add(new(NotChecked, "Information", $"{uncoded} active problem(s) of the patient have no code and were not compared with the contraindications."));
            }
            foreach (var f in facts.Where(f => f.FactType == MedicineReferenceFact.Warning && terms.Contains(f.SubjectA)))
                findings.Add(new("Medicine warning", f.Severity, $"{f.Message} {From(f)}"));
            return findings;
        }
    }
}
