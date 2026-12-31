using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Free beds of the coming days, counted from what the staff entered. Nothing is estimated from earlier patients.
namespace MedyxHMS.Services.Clinical
{
    public sealed class PlannedAdmissionInput
    {
        public int PatientId { get; set; }
        public int WardId { get; set; }
        public DateTime? PlannedFor { get; set; }
        public int ExpectedNights { get; set; } = 1;
        public string? Reason { get; set; }
    }

    /// <summary>One ward on one day: beds that can be used, patients in the evening and what changes on the day.</summary>
    public sealed record ForecastDay(DateTime Day, int Beds, int Leaving, int Arriving, int InBeds)
    {
        public int Free => Beds - InBeds;
    }

    public sealed record ForecastWard(int WardId, string Name, int OutOfUse, int Held, int WithoutDate, int Late, List<ForecastDay> Days);
    public sealed record ForecastStay(IPDAdmission Admission, DischargeEstimate? Estimate);

    public sealed class BedForecast
    {
        public List<ForecastWard> Wards { get; init; } = new();
        public List<ForecastStay> Stays { get; init; } = new();
        public List<PlannedAdmission> Planned { get; init; } = new();
        public int WithoutBed { get; init; }
    }

    public class BedForecastService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public BedForecastService(ClinicalStore store, ChartService chart)
        {
            _store = store;
            _chart = chart;
            _db = store.Db;
        }

        public async Task<BedForecast> ForecastAsync(int days)
        {
            days = Math.Clamp(days, 3, 28);
            var today = DateTime.Today;
            var wards = await _db.Wards.AsNoTracking().Include(w => w.Beds).Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            var stays = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward).Where(a => a.Status == "Admitted").ToListAsync();
            var estimates = (await _db.DischargeEstimates.AsNoTracking().Where(e => e.IsCurrent && e.IPDAdmission.Status == "Admitted").ToListAsync()).ToDictionary(e => e.IPDAdmissionId);
            var planned = await _db.PlannedAdmissions.AsNoTracking().Include(p => p.Patient).Include(p => p.Ward).Where(p => p.Status == PlannedAdmission.Planned).OrderBy(p => p.PlannedFor).ToListAsync();
            var reserved = await _db.BedReservations.AsNoTracking().Where(r => r.Status == "Active" && r.ReservedUntil > DateTime.Now).Select(r => new { r.BedId, r.PatientId }).ToListAsync();
            var inHospital = stays.Select(s => s.PatientId).ToHashSet();
            // Somebody who is already in a bed does not come a second time.
            var coming = planned.Where(p => !inHospital.Contains(p.PatientId)).ToList();

            var result = new List<ForecastWard>();
            foreach (var ward in wards)
            {
                var beds = ward.Beds.Where(b => b.IsActive).ToList();
                var outOfUse = beds.Count(b => b.Status is "Maintenance" or "Blocked");
                var here = stays.Where(s => s.Bed?.WardId == ward.Id).ToList();
                var bedsHere = here.Select(s => s.BedId).ToHashSet();
                // Beds in use for somebody without an admission, for example an emergency patient. Nobody knows when they end.
                var others = beds.Count(b => b.Status == "Occupied" && !bedsHere.Contains(b.Id));
                var held = reserved.Where(r => beds.Any(b => b.Id == r.BedId) && !coming.Any(c => c.PatientId == r.PatientId && c.PlannedFor.Date <= today)).Select(r => r.BedId).Distinct().Count();
                var arrivals = coming.Where(p => p.WardId == ward.Id).Select(p => (From: p.PlannedFor.Date < today ? today : p.PlannedFor.Date, p.ExpectedNights)).ToList();
                // A day that has passed says nothing about the next days: the patient still counts as staying.
                DateTime? Leaves(IPDAdmission a) => estimates.TryGetValue(a.Id, out var e) && e.ExpectedOn.Date >= today ? e.ExpectedOn.Date : null;

                var line = new List<ForecastDay>();
                for (var i = 0; i < days; i++)
                {
                    var day = today.AddDays(i);
                    var leaving = here.Count(a => Leaves(a) == day) + arrivals.Count(p => p.From.AddDays(p.ExpectedNights) == day);
                    var arriving = arrivals.Count(p => p.From == day);
                    var staying = here.Count(a => Leaves(a) is not { } d || d > day) + arrivals.Count(p => p.From <= day && p.From.AddDays(p.ExpectedNights) > day);
                    // A reservation lasts for hours. It counts today only.
                    line.Add(new ForecastDay(day, beds.Count - outOfUse, leaving, arriving, staying + others + (i == 0 ? held : 0)));
                }
                result.Add(new ForecastWard(ward.Id, ward.Name, outOfUse, held, here.Count(a => !estimates.ContainsKey(a.Id)), here.Count(a => estimates.TryGetValue(a.Id, out var e) && e.ExpectedOn.Date < today), line));
            }
            return new BedForecast
            {
                Wards = result, Planned = planned, WithoutBed = stays.Count(s => s.BedId == null),
                Stays = stays.Select(s => new ForecastStay(s, estimates.GetValueOrDefault(s.Id))).OrderBy(s => s.Estimate == null ? 1 : 0).ThenBy(s => s.Estimate?.ExpectedOn).ThenBy(s => s.Admission.Bed?.Ward?.Name).ThenBy(s => s.Admission.Bed?.BedNumber).ToList()
            };
        }

        public async Task SetExpectedAsync(int admissionId, DateTime? expectedOn, string? waitsFor)
        {
            User.RequireClinician();
            var admission = await _db.IPDAdmissions.AsNoTracking().FirstOrDefaultAsync(a => a.Id == admissionId) ?? throw new ClinicalException("The admission was not found.");
            if (admission.Status != "Admitted") throw new ClinicalException("This patient is no longer in the hospital.");
            await _chart.RequireAccessAsync(admission.PatientId);
            var on = expectedOn?.Date ?? throw new ClinicalException("Enter the day on which the patient is expected to go home.");
            if (on < DateTime.Today || on > DateTime.Today.AddYears(1)) throw new ClinicalException("The day must be from today to one year from now.");
            var text = ClinicalStore.Optional(waitsFor, "What the discharge waits for", 300);
            await _store.InTransactionAsync(async () =>
            {
                var before = await _db.DischargeEstimates.Where(e => e.IPDAdmissionId == admissionId && e.IsCurrent).ToListAsync();
                foreach (var e in before) e.IsCurrent = false;
                await _db.SaveChangesAsync();
                _db.DischargeEstimates.Add(new DischargeEstimate { IPDAdmissionId = admissionId, ExpectedOn = on, WaitsFor = text, SetBy = User.Name });
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException) { throw new ClinicalException("Somebody else entered a day at the same moment. Reload the page."); }
            });
            await _store.AuditAsync("UPDATE", "DischargeEstimate", admissionId, $"Expected on {on:yyyy-MM-dd}. {text}");
        }

        public async Task PlanAsync(PlannedAdmissionInput input)
        {
            User.RequireClinician();
            var patient = await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PatientId && p.IsActive) ?? throw new ClinicalException("Choose a patient.");
            if (!await _db.Wards.AnyAsync(w => w.Id == input.WardId && w.IsActive)) throw new ClinicalException("Choose a ward.");
            var on = input.PlannedFor?.Date ?? throw new ClinicalException("Enter the day of the admission.");
            if (on < DateTime.Today || on > DateTime.Today.AddYears(1)) throw new ClinicalException("The day must be from today to one year from now.");
            if (input.ExpectedNights is < 1 or > 365) throw new ClinicalException("Enter 1 to 365 nights.");
            await _chart.RequireAccessAsync(patient.Id);
            if (await _db.PlannedAdmissions.AnyAsync(p => p.PatientId == patient.Id && p.Status == PlannedAdmission.Planned)) throw new ClinicalException("An admission is already planned for this patient. Cancel it first.");
            var row = new PlannedAdmission { PatientId = patient.Id, WardId = input.WardId, PlannedFor = on, ExpectedNights = input.ExpectedNights, Reason = ClinicalStore.Required(input.Reason, "A reason", 300), CreatedBy = User.Name };
            _db.PlannedAdmissions.Add(row);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "PlannedAdmission", row.Id, $"Patient {patient.PatientId}, {on:yyyy-MM-dd}, {row.ExpectedNights} nights");
        }

        public async Task ClosePlanAsync(int id, bool arrived, string? reason)
        {
            User.RequireClinician();
            var row = await _db.PlannedAdmissions.FirstOrDefaultAsync(p => p.Id == id) ?? throw new ClinicalException("The planned admission was not found.");
            if (row.Status != PlannedAdmission.Planned) throw new ClinicalException("This planned admission is already finished.");
            if (arrived && !await _db.IPDAdmissions.AnyAsync(a => a.PatientId == row.PatientId && a.Status == "Admitted")) throw new ClinicalException("The patient has no open admission yet. Admit the patient first.");
            row.CloseReason = arrived ? "" : ClinicalStore.Required(reason, "A reason", 300);
            row.Status = arrived ? PlannedAdmission.Arrived : PlannedAdmission.Cancelled;
            row.ClosedBy = User.Name;
            row.ClosedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(arrived ? "COMPLETE" : "CANCEL", "PlannedAdmission", id, row.CloseReason);
        }
    }
}
