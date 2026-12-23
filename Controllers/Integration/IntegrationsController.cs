using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Administration of the connections to other programs.
namespace MedyxHMS.Controllers.Integration
{
    [Authorize(Roles = "SuperAdmin,Admin")]
    public class IntegrationsController : ClinicalController
    {
        private readonly ClinicalStore _store;
        private readonly IHospitalContext _hospital;
        public IntegrationsController(ClinicalStore store, IHospitalContext hospital)
        {
            _store = store;
            _hospital = hospital;
        }

        [HttpGet]
        public IActionResult Index() => RedirectToAction(nameof(Fhir));

        /// <summary>An administrator sees and changes only the clients of the hospitals they work in.</summary>
        private IQueryable<FhirClient> Clients()
        {
            var mine = _hospital.AccessibleHospitals.Select(h => h.Id).ToList();
            return Db.FhirClients.Include(c => c.Hospital).Where(c => mine.Contains(c.HospitalId));
        }

        [HttpGet]
        public async Task<IActionResult> Fhir()
        {
            ViewBag.Hospitals = _hospital.AccessibleHospitals;
            return View(await Clients().AsNoTracking().OrderByDescending(c => c.IsActive).ThenBy(c => c.Name).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> AddFhirClient(string? name, string? purpose, int hospitalId, DateTime? expiresAt, string[]? resources)
        {
            if (_hospital.AccessibleHospitals.All(h => h.Id != hospitalId)) throw new ClinicalException("Choose a hospital you work in.");
            var allowed = FhirService.Supported.Keys.Where(k => resources?.Contains(k) == true).ToList();
            if (allowed.Count == 0) throw new ClinicalException("Choose at least one kind of data.");
            if (expiresAt == null || expiresAt <= DateTime.Today || expiresAt > DateTime.Today.AddYears(2)) throw new ClinicalException("Enter an end date within two years.");
            var (id, secret) = FhirAccess.NewCredentials();
            var client = new FhirClient
            {
                Name = ClinicalStore.Required(name, "Name", 150), Purpose = ClinicalStore.Required(purpose, "Purpose", 500), HospitalId = hospitalId, ExpiresAt = expiresAt.Value.Date,
                Resources = string.Join(' ', allowed), ClientId = id, SecretHash = FhirAccess.Hash(secret), CreatedBy = _store.User.Name
            };
            Db.FhirClients.Add(client);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "FhirClient", client.Id, $"{client.Name}, hospital {hospitalId}, {client.Resources}, until {client.ExpiresAt:yyyy-MM-dd}");
            // Shown on this answer only: not in a cookie, not in the database, not in the log.
            ViewBag.Secret = secret;
            return View("FhirSecret", client);
        }

        [HttpPost]
        public Task<IActionResult> DisableFhirClient(int id) => Do(async () =>
        {
            var client = await Clients().FirstOrDefaultAsync(c => c.Id == id) ?? throw new ClinicalException("The client was not found.");
            if (!client.IsActive) throw new ClinicalException("This client is already switched off.");
            client.IsActive = false;
            client.DisabledBy = _store.User.Name;
            client.DisabledAt = DateTime.Now;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("SWITCH_OFF", "FhirClient", id, client.Name);
        }, "The client was switched off. Its access tokens no longer work.");
    }
}
