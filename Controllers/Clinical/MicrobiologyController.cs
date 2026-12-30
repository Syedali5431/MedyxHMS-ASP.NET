using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of microbiology: work list, culture, report, resistance overview and the lists of the hospital. The rules live in MicrobiologyService.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = MicrobiologyService.Readers)]
    [OneAtATime(OneAtATimeAttribute.Microbiology)]
    public class MicrobiologyController : ClinicalController
    {
        private readonly MicrobiologyService _micro;
        public MicrobiologyController(MicrobiologyService micro) => _micro = micro;

        // ── Work list ──
        [HttpGet, Authorize(Roles = MicrobiologyService.Workers)]
        public async Task<IActionResult> Index(string? show)
        {
            show = show is "sign" or "done" ? show : "work";
            var samples = MicrobiologyService.Cultures(Db.LabResults.AsNoTracking().Include(r => r.Patient).Include(r => r.LabTest)).Where(r => r.Status != "Cancelled" && r.SampleStatus == "Received");
            samples = show switch
            {
                "sign" => samples.Where(r => r.SignedOffAt == null && Db.CultureReports.Any(c => c.LabResultId == r.Id && c.Stage == CultureReport.Final)).OrderBy(r => r.ResultDate),
                "done" => samples.Where(r => r.SignedOffAt != null && Db.CultureReports.Any(c => c.LabResultId == r.Id)).OrderByDescending(r => r.SignedOffAt),
                _ => samples.Where(r => r.SignedOffAt == null && (Db.CultureReports.Any(c => c.LabResultId == r.Id && c.Stage != CultureReport.Final) || (r.Status != "Completed" && !Db.CultureReports.Any(c => c.LabResultId == r.Id)))).OrderBy(r => r.ReceivedAt)
            };
            var rows = await samples.Take(200).ToListAsync();
            var ids = rows.Select(r => r.Id).ToList();
            ViewBag.Show = show;
            ViewBag.Cultures = await Db.CultureReports.AsNoTracking().Include(c => c.Releases).Include(c => c.Isolates).Where(c => ids.Contains(c.LabResultId)).ToDictionaryAsync(c => c.LabResultId);
            return View(rows);
        }

        // ── Culture ──
        private async Task<IActionResult> CultureViewAsync(int id, CultureReport? typed = null)
        {
            var (sample, culture) = await _micro.OpenAsync(id);
            if (!MicrobiologyService.IsCulture(sample.LabTest) && culture == null) throw new ClinicalException("This test is not a culture. Its category must be Microbiology.");
            ViewBag.Sample = sample;
            ViewBag.Locked = MicrobiologyService.Locked(sample, culture);
            ViewBag.Typed = typed;
            return View("Culture", culture ?? new CultureReport { LabResultId = id, ChangedAt = default });
        }

        [HttpGet, Authorize(Roles = MicrobiologyService.Laboratory)]
        public async Task<IActionResult> Culture(int id) => await Db.LabResults.AnyAsync(r => r.Id == id) ? await CultureViewAsync(id) : NotFound();

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public async Task<IActionResult> Culture(int id, long seen, string? growth, string? site, string? microscopy, string? comment)
        {
            try
            {
                await _micro.SaveAsync(id, seen, growth, site, microscopy, comment);
                TempData["SuccessMessage"] = "Saved. The ward does not see it before you give out a report.";
                return RedirectToAction(nameof(Culture), new { id });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await CultureViewAsync(id, new CultureReport { GrowthResult = growth ?? "", Site = site ?? "", Microscopy = microscopy ?? "", Comment = comment ?? "" });
            }
        }

        private async Task<IActionResult> IsolateViewAsync(int id, IsolateInput input, long? seen = null)
        {
            var (sample, culture) = await _micro.OpenAsync(id);
            if (MicrobiologyService.Locked(sample, culture) is { } why)
            {
                TempData["ErrorMessage"] = why;
                return RedirectToAction(nameof(Report), new { id });
            }
            var used = culture?.Isolates.FirstOrDefault(i => i.Id == input.Id);
            var usedDrugs = used?.Sensitivities.Select(s => s.AntibioticId).ToList() ?? new List<int>();
            ViewBag.Sample = sample;
            ViewBag.Seen = seen ?? culture?.ChangedAt.Ticks ?? 0;
            ViewBag.Organisms = await Db.MicroOrganisms.AsNoTracking().Where(o => o.IsActive || (used != null && o.Id == used.MicroOrganismId)).OrderBy(o => o.Name).ToListAsync();
            ViewBag.Antibiotics = await Db.Antibiotics.AsNoTracking().Where(a => a.IsActive || usedDrugs.Contains(a.Id)).OrderBy(a => a.GroupName).ThenBy(a => a.Name).ToListAsync();
            ViewBag.MeaningOfI = await Db.Settings.AsNoTracking().Where(s => s.Key == MicrobiologyService.MeaningKey).Select(s => s.Value).FirstOrDefaultAsync() ?? MicrobiologyService.MeaningsOfI[0];
            return View("Isolate", input);
        }

        /// <summary>One organism with its table of antibiotics.</summary>
        [HttpGet, Authorize(Roles = MicrobiologyService.Laboratory)]
        public async Task<IActionResult> Isolate(int id, int? isolateId)
        {
            if (!await Db.LabResults.AnyAsync(r => r.Id == id)) return NotFound();
            if (isolateId == null) return await IsolateViewAsync(id, new IsolateInput());
            var isolate = await Db.CultureIsolates.AsNoTracking().Include(i => i.Sensitivities).FirstOrDefaultAsync(i => i.Id == isolateId && i.CultureReport.LabResultId == id);
            if (isolate == null) return NotFound();
            return await IsolateViewAsync(id, new IsolateInput
            {
                Id = isolate.Id, MicroOrganismId = isolate.MicroOrganismId, Quantity = isolate.Quantity, Meaning = isolate.Meaning, Comment = isolate.Comment,
                Lines = isolate.Sensitivities.Select(s => new SensitivityInput { AntibioticId = s.AntibioticId, Result = s.Result, Mic = s.Mic, Withheld = s.IsWithheld }).ToList()
            });
        }

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public async Task<IActionResult> Isolate(int id, long seen, int isolateId, int microOrganismId, string? quantity, string? meaning, string? comment, List<SensitivityInput>? lines)
        {
            var input = new IsolateInput { Id = isolateId, MicroOrganismId = microOrganismId, Quantity = quantity, Meaning = meaning, Comment = comment, Lines = lines ?? new() };
            try
            {
                await _micro.SaveIsolateAsync(id, seen, input);
                TempData["SuccessMessage"] = "The organism was saved. The ward does not see it before you give out a report.";
                return RedirectToAction(nameof(Culture), new { id });
            }
            catch (ClinicalException ex)
            {
                Db.ChangeTracker.Clear();
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                return await IsolateViewAsync(id, input, seen);
            }
        }

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public Task<IActionResult> RemoveIsolate(int id, long seen, int isolateId) => Do(() => _micro.RemoveIsolateAsync(id, seen, isolateId), "The organism was removed.", $"/Microbiology/Culture/{id}");

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public Task<IActionResult> Release(int id, long seen, bool final) => Do(() => _micro.ReleaseAsync(id, seen, final), final ? "The final report was given out. A pathologist signs it on the page of the laboratory result." : "The preliminary report was given out.", $"/Microbiology/Report/{id}");

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public Task<IActionResult> Reopen(int id, string? reason) => Do(() => _micro.ReopenAsync(id, reason), "The culture is open for the correction.", $"/Microbiology/Culture/{id}");

        /// <summary>The report as it was given out, with all earlier ones.</summary>
        [HttpGet]
        public async Task<IActionResult> Report(int id, int? number)
        {
            if (!await Db.LabResults.AnyAsync(r => r.Id == id)) return NotFound();
            var (sample, releases, correcting) = await _micro.ReportAsync(id);
            var shown = number == null ? releases.FirstOrDefault() : releases.FirstOrDefault(r => r.Number == number);
            if (number != null && shown == null) return NotFound();
            ViewBag.Releases = releases;
            ViewBag.Shown = shown;
            ViewBag.Correcting = correcting;
            ViewBag.IsLab = User.IsInRole("LabTechnician") || User.IsInRole("Pathologist");
            return View(sample);
        }

        // ── Infection control ──
        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Decide(int id, string? choice, int? caseId, string? infectionType, string? origin, bool isolation, string? reason) =>
            Do(() => _micro.DecideAsync(id, choice, caseId, infectionType, origin, isolation, reason), choice == "none" ? "Noted. No case was opened." : "The culture is linked to the case.", "/InfectionControl");

        // ── Resistance ──
        [HttpGet, Authorize(Roles = MicrobiologyService.Overview)]
        public async Task<IActionResult> Resistance(DateTime? from, DateTime? to, string? material, bool all = false, string? format = null)
        {
            var end = (to ?? DateTime.Today).Date;
            var start = (from ?? end.AddYears(-1).AddDays(1)).Date;
            ResistanceOverview overview;
            try { overview = await _micro.OverviewAsync(start, end, material, !all); }
            catch (ClinicalException ex)
            {
                ModelState.Clear();
                ModelState.AddModelError("", ex.Message);
                end = DateTime.Today;
                start = end.AddYears(-1).AddDays(1);
                overview = await _micro.OverviewAsync(start, end, material, !all);
            }
            if (format == "csv" && ModelState.IsValid)
            {
                static string Safe(string text) => text.Length > 0 && "=+-@\t".Contains(text[0]) ? "'" + text : text;
                var rows = overview.Lines.Select(l => (IReadOnlyList<string>)new[] { Safe(l.Organism), l.Isolates.ToString(), Safe(l.Group), Safe(l.Antibiotic), l.Tested.ToString(), l.Sensitive.ToString(), l.Intermediate.ToString(), l.Resistant.ToString(), l.PercentSensitive.ToString() }).ToList();
                return File(new ExportService().BuildCsv($"Resistance {start:dd-MMM-yyyy} to {end:dd-MMM-yyyy}, {(string.IsNullOrEmpty(material) ? "all materials" : material)}, {(all ? "every organism" : "first organism of each patient")}", new[] { "Organism", "Organisms counted", "Group", "Antibiotic", "Tested", "S", "I", "R", "% S" }, rows), "text/csv", $"resistance_{start:yyyyMMdd}_{end:yyyyMMdd}.csv");
            }
            ViewBag.From = start;
            ViewBag.To = end;
            ViewBag.Material = material;
            ViewBag.All = all;
            ViewBag.Standard = await Db.Settings.AsNoTracking().Where(s => s.Key == MicrobiologyService.StandardKey).Select(s => s.Value).FirstOrDefaultAsync();
            return View(overview);
        }

        // ── Lists of the hospital ──
        [HttpGet, Authorize(Roles = MicrobiologyService.Overview)]
        public async Task<IActionResult> Lists()
        {
            ViewBag.Antibiotics = await Db.Antibiotics.AsNoTracking().Include(a => a.Medicines).ThenInclude(l => l.Medicine).OrderBy(a => a.GroupName).ThenBy(a => a.Name).ToListAsync();
            ViewBag.Rules = await Db.CultureAlertRules.AsNoTracking().Include(r => r.MicroOrganism).Include(r => r.Antibiotic).OrderBy(r => r.Status == CultureAlertRule.Off ? 1 : 0).ThenBy(r => r.Name).ToListAsync();
            ViewBag.Medicines = User.IsInRole("Pharmacist") || User.IsInRole("Pathologist") ? await Db.Medicines.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync() : new List<Medicine>();
            var settings = await Db.Settings.AsNoTracking().Where(s => s.Key == MicrobiologyService.StandardKey || s.Key == MicrobiologyService.MeaningKey).ToDictionaryAsync(s => s.Key, s => s.Value);
            ViewBag.Standard = settings.GetValueOrDefault(MicrobiologyService.StandardKey) ?? "";
            ViewBag.MeaningOfI = settings.GetValueOrDefault(MicrobiologyService.MeaningKey) ?? MicrobiologyService.MeaningsOfI[0];
            ViewBag.MyId = Me.Id;
            return View(await Db.MicroOrganisms.AsNoTracking().OrderBy(o => o.Name).ToListAsync());
        }

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public Task<IActionResult> SaveOrganism(int id, string? name, string? group, bool active) => Do(() => _micro.SaveOrganismAsync(id, name, group, active), "Saved.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = MicrobiologyService.Laboratory)]
        public Task<IActionResult> SaveAntibiotic(int id, string? name, string? group, bool active) => Do(() => _micro.SaveAntibioticAsync(id, name, group, active), "Saved.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = MicrobiologyService.Linkers)]
        public Task<IActionResult> Link(int id, int medicineId) => Do(() => _micro.LinkAsync(id, medicineId), "The medicine was linked.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = MicrobiologyService.Linkers)]
        public Task<IActionResult> Unlink(int id) => Do(() => _micro.UnlinkAsync(id), "The link was removed.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = "Doctor," + MicrobiologyService.Laboratory)]
        public Task<IActionResult> AddRule(string? name, int microOrganismId, int? antibioticId, bool isolation, bool urgent, string? source) => Do(() => _micro.AddRuleAsync(name, microOrganismId, antibioticId, isolation, urgent, source), "The rule was added. Another person must approve it.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = MicrobiologyService.Approvers)]
        public Task<IActionResult> ApproveRule(int id) => Do(() => _micro.ApproveRuleAsync(id), "The rule is in use.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = "Doctor," + MicrobiologyService.Laboratory)]
        public Task<IActionResult> EndRule(int id, string? reason) => Do(() => _micro.EndRuleAsync(id, reason), "The rule was switched off.", "/Microbiology/Lists");

        [HttpPost, Authorize(Roles = "Pathologist")]
        public Task<IActionResult> SaveStandard(string? standard, string? meaning) => Do(() => _micro.SaveStandardAsync(standard, meaning), "Saved. It is written on every new report.", "/Microbiology/Lists");
    }
}
