using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Diets of the patients in the wards and the list for the kitchen. Food allergies are read from the chart each
// time, so an allergy recorded later is on the next list.
namespace MedyxHMS.Services.Clinical
{
    public sealed class DietInput
    {
        public int AdmissionId { get; set; }
        public string? Kind { get; set; }
        public string[]? Needs { get; set; }
        public string? Texture { get; set; }
        public string? DrinkThickness { get; set; }
        public int? FluidLimitMl { get; set; }
        public bool NeedsHelp { get; set; }
        public string? Notes { get; set; }
        public DateTime? StartAt { get; set; }
        /// <summary>The food allergies on the page were read.</summary>
        public bool AllergiesSeen { get; set; }
    }

    /// <summary>Food: sorted as food allergies. Unsorted: free text of the registration, which may be food.</summary>
    public sealed record FoodAllergies(List<PatientAllergy> Food, List<string> Unsorted)
    {
        public bool Any => Food.Count > 0 || Unsorted.Count > 0;
        public string Text => string.Join(", ", Food.Select(a => a.Substance).Concat(Unsorted.Select(u => u + " (not sorted, ask the ward)")));
    }

    public sealed record DietRow(IPDAdmission Stay, DietOrder? Now, List<DietOrder> Planned, FoodAllergies Allergies)
    {
        /// <summary>An allergy was recorded after the diet was ordered.</summary>
        public bool NewAllergy => Now != null && Allergies.Food.Any(a => a.RecordedAt > Now.OrderedAt);
    }

    public class DietService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly Data.ApplicationDbContext _db;

        public DietService(ClinicalStore store, ChartService chart)
        {
            (_store, _chart) = (store, chart);
            _db = store.Db;
        }

        /// <summary>The order that counts at a moment: the last one that has started.</summary>
        public static DietOrder? Current(IEnumerable<DietOrder> orders, DateTime at) => orders.Where(o => o.CancelledAt == null && o.StartAt <= at).OrderByDescending(o => o.StartAt).ThenByDescending(o => o.Id).FirstOrDefault();

        private async Task<Dictionary<int, FoodAllergies>> AllergiesAsync(IReadOnlyCollection<Patient> patients)
        {
            var ids = patients.Select(p => p.Id).ToList();
            var known = (await _db.PatientAllergies.AsNoTracking().Where(a => ids.Contains(a.PatientId)).ToListAsync()).ToLookup(a => a.PatientId);
            return patients.DistinctBy(p => p.Id).ToDictionary(p => p.Id, p => new FoodAllergies(known[p.Id].Where(a => a.Status == "Active" && a.AllergyType == "Food").OrderBy(a => a.Substance).ToList(),
                DecisionSupportService.LegacyAllergies(p.Allergies).Where(l => !known[p.Id].Any(a => ChartService.SubstanceKey(a.Substance) == ChartService.SubstanceKey(l))).ToList()));
        }

        public async Task<List<DietRow>> ListAsync(int? wardId = null, int? admissionId = null)
        {
            var stays = await _db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Bed).ThenInclude(b => b.Ward)
                .Where(a => admissionId != null ? a.Id == admissionId : a.Status == "Admitted" && (wardId == null || a.Bed.WardId == wardId)).ToListAsync();
            var ids = stays.Select(s => s.Id).ToList();
            var orders = (await _db.DietOrders.AsNoTracking().Where(o => ids.Contains(o.IPDAdmissionId)).ToListAsync()).ToLookup(o => o.IPDAdmissionId);
            var allergies = await AllergiesAsync(stays.Select(s => s.Patient).ToList());
            var now = DateTime.Now;
            return stays.OrderBy(s => s.Bed?.Ward?.Name).ThenBy(s => s.Bed?.BedNumber).Select(s => new DietRow(s, Current(orders[s.Id], now),
                orders[s.Id].Where(o => o.CancelledAt == null && o.StartAt > now).OrderBy(o => o.StartAt).ToList(), allergies[s.PatientId])).ToList();
        }

        public async Task<DietRow> StayAsync(int admissionId)
        {
            var row = (await ListAsync(admissionId: admissionId)).FirstOrDefault() ?? throw new ClinicalException("The hospital stay was not found.");
            await _chart.RequireAccessAsync(row.Stay.PatientId);
            return row;
        }

        public async Task OrderAsync(DietInput input)
        {
            _store.User.RequireClinician();
            var row = await StayAsync(input.AdmissionId);
            if (row.Stay.Status != "Admitted") throw new ClinicalException("The patient is not in the hospital any more.");
            var start = input.StartAt ?? DateTime.Now;
            if (start < DateTime.Now.AddHours(-12) || start > DateTime.Now.AddDays(7)) throw new ClinicalException("The start must be from now to seven days ahead.");
            var order = new DietOrder
            {
                HospitalId = row.Stay.HospitalId, PatientId = row.Stay.PatientId, IPDAdmissionId = row.Stay.Id, Kind = ClinicalStore.OneOf(input.Kind, "Diet", DietOrder.Kinds),
                SpecialNeeds = string.Join(", ", (input.Needs ?? Array.Empty<string>()).Select(n => ClinicalStore.OneOf(n, "Special diet", DietOrder.Needs)).Distinct()),
                Texture = ClinicalStore.OneOf(input.Texture ?? DietOrder.Textures[0], "Texture of the food", DietOrder.Textures), DrinkThickness = ClinicalStore.OneOf(input.DrinkThickness ?? DietOrder.Drinks[0], "Drinks", DietOrder.Drinks),
                FluidLimitMl = input.FluidLimitMl, NeedsHelp = input.NeedsHelp, Notes = ClinicalStore.Optional(input.Notes, "The note", 500), StartAt = start, OrderedBy = _store.User.Name
            };
            if (order.FluidLimitMl is < 100 or > 10000) throw new ClinicalException("The fluid limit must be between 100 and 10000 mL a day.");
            if (order.Kind == DietOrder.NilByMouth)
            {
                if (order.Notes == "") throw new ClinicalException("Write why the patient must not eat or drink, and until when.");
                (order.SpecialNeeds, order.Texture, order.DrinkThickness, order.FluidLimitMl, order.NeedsHelp) = ("", DietOrder.Textures[0], DietOrder.Drinks[0], null, false);
            }
            else if (row.Allergies.Any && !input.AllergiesSeen) throw new ClinicalException($"This patient has allergies that matter for the food: {row.Allergies.Text}. Tick that you have checked the diet against them.");
            _db.DietOrders.Add(order);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "DietOrder", order.Id, $"Patient {order.PatientId}: {order.Kind}{(order.SpecialNeeds == "" ? "" : ", " + order.SpecialNeeds)} from {order.StartAt:yyyy-MM-dd HH:mm}");
        }

        public async Task CancelAsync(int id, string? reason)
        {
            _store.User.RequireClinician();
            var order = await _db.DietOrders.FindAsync(id) ?? throw new ClinicalException("The diet was not found.");
            await _chart.RequireAccessAsync(order.PatientId);
            if (order.CancelledAt != null) throw new ClinicalException("This change was already taken back.");
            if (order.StartAt <= DateTime.Now) throw new ClinicalException("This diet has started. Order a new one instead.");
            (order.CancelReason, order.CancelledAt, order.CancelledBy) = (ClinicalStore.Required(reason, "A reason", 300), DateTime.Now, _store.User.Name);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CANCEL", "DietOrder", id, order.CancelReason);
        }
    }
}
