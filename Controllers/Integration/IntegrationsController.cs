using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Security;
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
            ViewBag.Apps = await Db.FhirApps.AsNoTracking().ToDictionaryAsync(a => a.FhirClientId);
            return View(await Clients().AsNoTracking().OrderByDescending(c => c.IsActive).ThenBy(c => c.Name).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> AddFhirClient(string? name, string? purpose, int hospitalId, DateTime? expiresAt, string[]? resources, string? kind, string? redirectUris, string? launchUrl)
        {
            var app = kind is "server" or "browser" ? SmartAccess.Register(kind == "browser", redirectUris, launchUrl) : null;
            if (app == null && !string.IsNullOrEmpty(kind) && kind != "program") throw new ClinicalException("Choose who signs in.");
            if (_hospital.AccessibleHospitals.All(h => h.Id != hospitalId)) throw new ClinicalException("Choose a hospital you work in.");
            var allowed = FhirService.Supported.Keys.Where(k => resources?.Contains(k) == true).ToList();
            if (allowed.Count == 0) throw new ClinicalException("Choose at least one kind of data.");
            if (resources!.Contains(FhirClient.National) && allowed.Any(FhirService.Shared.Contains)) allowed.Add(FhirClient.National);
            if (resources!.Contains(FhirClient.Snomed) && allowed.Contains("Observation")) allowed.Add(FhirClient.Snomed);
            if (expiresAt == null || expiresAt <= DateTime.Today || expiresAt > DateTime.Today.AddYears(2)) throw new ClinicalException("Enter an end date within two years.");
            var (id, secret) = FhirAccess.NewCredentials();
            var client = new FhirClient
            {
                Name = ClinicalStore.Required(name, "Name", 150), Purpose = ClinicalStore.Required(purpose, "Purpose", 500), HospitalId = hospitalId, ExpiresAt = expiresAt.Value.Date,
                Resources = string.Join(' ', allowed), ClientId = id, SecretHash = FhirAccess.Hash(secret), CreatedBy = _store.User.Name
            };
            Db.FhirClients.Add(client);
            if (app != null) { app.FhirClient = client; Db.FhirApps.Add(app); }
            await Db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "FhirClient", client.Id, $"{client.Name}, hospital {hospitalId}, {client.Resources}, until {client.ExpiresAt:yyyy-MM-dd}{(app == null ? "" : $", people sign in, returns to {app.RedirectUris.Replace("\n", " ")}")}");
            // Shown on this answer only: not in a cookie, not in the database, not in the log.
            ViewBag.Secret = app is { IsPublic: true } ? null : secret;
            ViewBag.App = app;
            return View("FhirSecret", client);
        }

        // ── Single sign-on ───────────────────────────────────────
        [HttpGet, Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> SignOn([FromServices] SsoService sso)
        {
            ViewBag.Accounts = await (from l in Db.UserLogins.AsNoTracking() where l.LoginProvider == SsoService.LoginProvider
                                      join u in Db.Users.AsNoTracking() on l.UserId equals u.Id orderby u.UserName
                                      select new SsoLink(u.Id, u.UserName ?? "", l.ProviderDisplayName ?? "", u.IsActive)).Take(1000).ToListAsync();
            // The page learns only whether a secret is saved.
            var s = await sso.SettingsAsync();
            return View(s with { ClientSecret = s.ClientSecret.Length > 0 ? "saved" : "" });
        }

        [HttpPost, Authorize(Roles = "SuperAdmin")]
        public Task<IActionResult> SaveSignOn(bool enabled, string? name, string? authority, string? clientId, string? clientSecret, string? groupClaim, string? roleMap, bool allowRequests,
            [FromServices] Microsoft.Extensions.Options.IOptionsMonitorCache<Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectOptions> cache) => Do(async () =>
        {
            authority = ClinicalStore.Cut(authority, 500).TrimEnd('/');
            clientId = ClinicalStore.Cut(clientId, 300);
            if (enabled && (authority.Length == 0 || clientId.Length == 0)) throw new ClinicalException("Enter the address of the identity provider and the client ID.");
            if (authority.Length > 0 && !SsoService.IsSafeAuthority(authority)) throw new ClinicalException("The address of the identity provider must begin with https:// and have no question mark.");
            if (roleMap?.Length > 4000) throw new ClinicalException("The list of groups is too long.");
            SsoService.ParseRoleMap(roleMap);
            var values = new Dictionary<string, string>
            {
                ["Sso:Enabled"] = enabled ? "true" : "false", ["Sso:Name"] = ClinicalStore.Cut(name, 60), ["Sso:Authority"] = authority, ["Sso:ClientId"] = clientId,
                ["Sso:GroupClaim"] = ClinicalStore.Cut(groupClaim, 200) is { Length: > 0 } g ? g : "groups", ["Sso:RoleMap"] = roleMap?.Replace("\r", "").Trim() ?? "", ["Sso:AllowRequests"] = allowRequests ? "true" : "false"
            };
            var rows = await Db.Settings.Where(s => s.Category == "Sso").ToListAsync();
            var before = rows.FirstOrDefault(s => s.Key == "Sso:Authority")?.Value ?? "";
            if (!string.IsNullOrWhiteSpace(clientSecret)) values["Sso:ClientSecret"] = SecretProtector.Protect(clientSecret.Trim()) ?? "";
            // A saved secret is never sent to a new address.
            else if (!string.Equals(before, authority, StringComparison.OrdinalIgnoreCase)) values["Sso:ClientSecret"] = "";
            foreach (var row in rows) if (values.TryGetValue(row.Key, out var value)) row.Value = value;
            await Db.SaveChangesAsync();
            cache.TryRemove(SsoService.Scheme);
            await _store.AuditAsync("UPDATE", "SingleSignOn", "settings", $"{(enabled ? "on" : "off")}, {before} -> {authority}, client {clientId}, requests {(allowRequests ? "allowed" : "not allowed")}");
        }, "The settings were saved. They apply from the next sign-in.");

        [HttpPost, Authorize(Roles = "SuperAdmin")]
        public Task<IActionResult> DisconnectSignOn(string? userId, [FromServices] Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> accounts) => Do(async () =>
        {
            var user = await accounts.FindByIdAsync(userId ?? "") ?? throw new ClinicalException("The account was not found.");
            foreach (var login in (await accounts.GetLoginsAsync(user)).Where(l => l.LoginProvider == SsoService.LoginProvider))
                await accounts.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey); // also ends the running sessions of this account
            await _store.AuditAsync("SSO_DISCONNECTED", "User", user.Id, "by an administrator");
        }, "The account is no longer connected.");

        [HttpPost, Authorize(Roles = "SuperAdmin")]
        public Task<IActionResult> TestSignOn([FromServices] SsoService sso) => Do(async () =>
        {
            if (!await sso.AnswersAsync(HttpContext.RequestAborted)) throw new ClinicalException("The identity provider did not answer as expected. Check the address, and that this server can reach it.");
        }, "The identity provider answered. Its addresses and keys were read.");

        // ── Mobile app ───────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Mobile([FromServices] MedyxHMS.Services.Mobile.MobileAccess access)
        {
            ViewBag.Enabled = await access.IsEnabledAsync();
            return View(await access.AllDevicesAsync());
        }

        [HttpPost]
        public Task<IActionResult> SaveMobile(bool enabled) => Do(async () =>
        {
            var row = await Db.Settings.FirstAsync(s => s.Key == MedyxHMS.Services.Mobile.MobileAccess.EnabledSetting);
            row.Value = enabled ? "true" : "false";
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "MobileApp", "settings", enabled ? "on" : "off");
        }, enabled ? "The mobile app can be used." : "The mobile app is switched off. Signed-in devices get no more data.");

        [HttpPost]
        public Task<IActionResult> EndDevice(int id, [FromServices] MedyxHMS.Services.Mobile.MobileAccess access) => Do(async () =>
        {
            if (!await access.SignOutDeviceAsync(id, null, Me.Id)) throw new ClinicalException("The device was not found.");
        }, "The device was signed out.");

        // ── Image archive ────────────────────────────────────────
        private static readonly string[] PacsKeys = { "Pacs:Enabled", "Pacs:DicomWebUrl", "Pacs:ViewerUrlTemplate", "Pacs:SignIn", "Pacs:Username", "Pacs:Password" };

        [HttpGet]
        public async Task<IActionResult> Pacs()
        {
            var values = await Db.Settings.AsNoTracking().Where(s => PacsKeys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, s => s.Value ?? "");
            // The page learns only whether a password is saved.
            values["Pacs:Password"] = string.IsNullOrEmpty(values.GetValueOrDefault("Pacs:Password")) ? "" : "saved";
            ViewBag.Values = values;
            return View();
        }

        [HttpPost]
        public Task<IActionResult> SavePacs(bool enabled, string? address, string? viewer, string? signIn, string? username, string? password) => Do(async () =>
        {
            static bool IsWeb(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "https" or "http" && u.UserInfo.Length == 0;
            var mode = ClinicalStore.OneOf(signIn, "Sign-in", PacsService.SignIns);
            if (enabled && !IsWeb(address)) throw new ClinicalException("Enter the DICOMweb address of the PACS.");
            if (!string.IsNullOrWhiteSpace(viewer) && (!viewer.Contains("{StudyUid}") || !IsWeb(viewer.Replace("{StudyUid}", "1")))) throw new ClinicalException("The viewer address must be a web address that contains {StudyUid}.");
            var values = new Dictionary<string, string> { ["Pacs:Enabled"] = enabled ? "true" : "false", ["Pacs:DicomWebUrl"] = ClinicalStore.Cut(address, 500), ["Pacs:ViewerUrlTemplate"] = ClinicalStore.Cut(viewer, 500), ["Pacs:SignIn"] = mode, ["Pacs:Username"] = ClinicalStore.Cut(username, 200) };
            var old = await _store.SettingAsync("Pacs:DicomWebUrl");
            if (!string.IsNullOrEmpty(password)) values["Pacs:Password"] = Services.Security.SecretProtector.Protect(password.Trim()) ?? "";
            // A saved password is never sent to a new address or kept without need.
            else if (mode == "None" || !string.Equals(old, values["Pacs:DicomWebUrl"], StringComparison.OrdinalIgnoreCase)) values["Pacs:Password"] = "";
            foreach (var row in await Db.Settings.Where(s => PacsKeys.Contains(s.Key)).ToListAsync())
                if (values.TryGetValue(row.Key, out var value)) row.Value = value;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Pacs", "settings", $"{(enabled ? "on" : "off")}, {values["Pacs:DicomWebUrl"]}, sign-in {mode}");
        }, "The settings were saved.");

        [HttpPost]
        public Task<IActionResult> TestPacs([FromServices] PacsService pacs) => Do(pacs.TestAsync, "The PACS answered.");

        // ── Video consultations ──────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Telemedicine()
        {
            var values = await Db.Settings.AsNoTracking().Where(s => s.Key.StartsWith("Telemedicine:")).ToDictionaryAsync(s => s.Key, s => s.Value ?? "");
            values["Telemedicine:Turn:Secret"] = string.IsNullOrEmpty(values.GetValueOrDefault("Telemedicine:Turn:Secret")) ? "" : "saved";
            ViewBag.Values = values;
            return View();
        }

        [HttpPost]
        public Task<IActionResult> SaveTelemedicine(string? stun, string? turn, string? secret, int before, int after) => Do(async () =>
        {
            static bool Fits(string? url, string kind) => string.IsNullOrWhiteSpace(url) || System.Text.RegularExpressions.Regex.IsMatch(url.Trim(), $"^{kind}s?:[A-Za-z0-9.\\-]+(:[0-9]{{1,5}})?(\\?transport=(udp|tcp))?$");
            if (!Fits(stun, "stun")) throw new ClinicalException("The STUN server must look like stun:turn.example:3478.");
            if (!Fits(turn, "turn")) throw new ClinicalException("The TURN server must look like turns:turn.example:5349.");
            if (before is < 0 or > 120 || after is < 0 or > 240) throw new ClinicalException("Check the minutes.");
            var values = new Dictionary<string, string> { ["Telemedicine:StunUrl"] = ClinicalStore.Cut(stun, 300), ["Telemedicine:TurnUrl"] = ClinicalStore.Cut(turn, 300), ["Telemedicine:OpenMinutesBefore"] = before.ToString(), ["Telemedicine:CloseMinutesAfter"] = after.ToString() };
            if (!string.IsNullOrWhiteSpace(secret)) values["Telemedicine:Turn:Secret"] = Services.Security.SecretProtector.Protect(secret.Trim()) ?? "";
            else if (values["Telemedicine:TurnUrl"] == "") values["Telemedicine:Turn:Secret"] = "";
            foreach (var row in await Db.Settings.Where(s => s.Key.StartsWith("Telemedicine:")).ToListAsync())
                if (values.TryGetValue(row.Key, out var value)) row.Value = value;
            await Db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Telemedicine", "settings", $"STUN {values["Telemedicine:StunUrl"]}, TURN {values["Telemedicine:TurnUrl"]}, {before}/{after} minutes");
        }, "The settings were saved.");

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
