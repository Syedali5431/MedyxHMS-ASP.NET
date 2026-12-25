using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

// Purpose: The read-only FHIR R4 interface under /fhir. Programs sign in with client credentials; apps of a doctor or nurse
// exchange the code they got on the page ConnectedApps/Authorize (SMART App Launch). The sign-in of the website alone does not
// open it. Only the descriptions of the interface are public: they contain no patient data.
namespace MedyxHMS.Controllers.Integration
{
    [ApiExplorerSettings(IgnoreApi = true), AllowAnonymous, IgnoreAntiforgeryToken, Route("fhir")]
    public class FhirController : ControllerBase, IAsyncActionFilter
    {
        private const string Json = "application/fhir+json; charset=utf-8";
        private const int RequestsPerMinute = 300;
        private static readonly ConcurrentDictionary<(int Client, int Session), (long Minute, int Count)> Used = new();

        private readonly FhirService _fhir;
        private readonly FhirAccess _access;
        private readonly IAuditService _audit;
        private readonly ILicenseService _license;
        private readonly IHospitalContext _hospital;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FhirController> _logger;
        private readonly SmartAccess _smart;
        private FhirClient _client = null!;
        /// <summary>Set when a person allowed an app: the token opens one patient only.</summary>
        private FhirAppSession? _session;

        public FhirController(FhirService fhir, FhirAccess access, IAuditService audit, ILicenseService license, IHospitalContext hospital, IConfiguration configuration, ILogger<FhirController> logger, SmartAccess smart)
        {
            _smart = smart;
            _fhir = fhir; _access = access; _audit = audit; _license = license; _hospital = hospital; _configuration = configuration; _logger = logger;
        }

        /// <summary>Every request: https, licence, token, limit, rights. Every error leaves as an OperationOutcome.</summary>
        [NonAction]
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            Response.Headers["Cache-Control"] = "no-store";
            try
            {
                if (!_configuration.GetValue("Fhir:Enabled", true)) throw FhirException.NotFound();
                if (!Request.IsHttps && Request.Host.Host is not ("localhost" or "127.0.0.1")) throw new FhirException(403, "security", "HTTPS is needed.");
                if (!await _license.IsModuleLicensedForCurrentLicenseAsync("ClinicalChart") && !await _license.IsModuleLicensedForCurrentLicenseAsync("Patient"))
                    throw new FhirException(403, "suppressed", "The licence of this installation does not include this interface.");
                var action = context.ActionDescriptor.RouteValues["action"];
                await AllowOriginAsync(action);
                if (action is not (nameof(Metadata) or nameof(Token) or nameof(SmartConfiguration)))
                {
                    if (Request.Query["_format"].ToString() is { Length: > 0 } format && !format.Contains("json", StringComparison.OrdinalIgnoreCase)) throw new FhirException(406, "not-supported", "Only JSON is supported.");
                    var header = Request.Headers.Authorization.ToString();
                    var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;
                    var client = await _access.ClientOfAsync(token);
                    if (client == null) client = (_session = await _smart.SessionOfAsync(token))?.FhirClient;
                    _client = client ?? throw new FhirException(401, "login", "A valid access token is needed.");
                    var minute = Environment.TickCount64 / 60_000;
                    if (Used.AddOrUpdate((_client.Id, _session?.Id ?? 0), (minute, 1), (_, u) => u.Minute == minute ? (minute, u.Count + 1) : (minute, 1)).Count > RequestsPerMinute)
                    {
                        Response.Headers["Retry-After"] = "60";
                        throw new FhirException(429, "throttled", "Too many requests. Wait a minute.");
                    }
                    // From here on the database shows the records of this client's hospital only.
                    var scope = (HospitalContext)_hospital;
                    scope.FilterEnabled = true;
                    scope.ActiveHospitalId = _client.HospitalId;
                    _fhir.National = _client.Allows(FhirClient.National);
                    _fhir.Snomed = _client.Allows(FhirClient.Snomed);
                    _fhir.OnlyPatientId = _session?.PatientId;
                }
                var done = await next();
                if (done.Exception == null || done.ExceptionHandled) return;
                done.ExceptionHandled = true;
                done.Result = await FailureAsync(done.Exception);
            }
            catch (FhirException ex) { context.Result = await FailureAsync(ex); }
        }

        private async Task<IActionResult> FailureAsync(Exception problem)
        {
            if (problem is not FhirException known)
            {
                _logger.LogError(problem, "FHIR request failed");
                known = new FhirException(500, "exception", "The request could not be answered.");
            }
            if (known.Status == 401) Response.Headers["WWW-Authenticate"] = "Bearer realm=\"MedyxHMS FHIR\"";
            if (known.Status is 401 or 403) await _audit.LogActivityAsync(_session?.UserId, "FHIR_REFUSED", "Fhir", _client?.ClientId ?? "", null, $"{known.Status} {Request.Method} {Request.Path}");
            return Result(new JsonObject { ["resourceType"] = "OperationOutcome", ["issue"] = new JsonArray(new JsonObject { ["severity"] = "error", ["code"] = known.Code, ["diagnostics"] = known.Message }) }, known.Status);
        }

        private ContentResult Result(JsonNode body, int status = 200) => new() { Content = body.ToJsonString(), ContentType = Json, StatusCode = status };

        // ── Apps in a browser ────────────────────────────────────
        /// <summary>A script of another site may read answers only when the site is registered as an app (see also FhirPreflightMiddleware). The descriptions are open to all.</summary>
        private async Task AllowOriginAsync(string? action)
        {
            Response.Headers.Append("Vary", "Origin");
            var origin = Request.Headers.Origin.ToString();
            if (origin.Length == 0) return;
            if (action is nameof(Metadata) or nameof(SmartConfiguration)) { Response.Headers.AccessControlAllowOrigin = "*"; return; }
            if (!await _smart.IsOriginOfAppAsync(origin)) return;
            Response.Headers.AccessControlAllowOrigin = origin;
            Response.Headers.AccessControlExposeHeaders = "ETag, Retry-After";
        }

        // ── Sign-in ──────────────────────────────────────────────
        /// <summary>OAuth 2.0 client credentials. Client id and secret come in the Authorization header or in the form.</summary>
        [HttpPost("token")]
        public async Task<IActionResult> Token()
        {
            string? id = null, secret = null;
            var form = Request.HasFormContentType ? await Request.ReadFormAsync() : null;
            if (form == null || form["grant_type"].ToString() is not ("client_credentials" or "authorization_code")) return BadRequest(new { error = "unsupported_grant_type" });
            if (Request.Headers.Authorization.ToString() is { } basic && basic.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var pair = Encoding.UTF8.GetString(Convert.FromBase64String(basic[6..].Trim())).Split(':', 2);
                    if (pair.Length == 2) (id, secret) = (Uri.UnescapeDataString(pair[0]), Uri.UnescapeDataString(pair[1]));
                }
                catch (FormatException) { }
            }
            else (id, secret) = (form["client_id"], form["client_secret"]);
            if (form["grant_type"] == "authorization_code")
            {
                try
                {
                    var given = await _smart.ExchangeAsync(id ?? form["client_id"], secret, form["code"], form["redirect_uri"], form["code_verifier"]);
                    return Ok(new { access_token = given.Token, token_type = "Bearer", expires_in = Math.Max(1, (int)(given.Session.ExpiresAt - DateTime.Now).TotalSeconds), scope = given.Session.Scopes, patient = given.Session.PatientId.ToString(), need_patient_banner = true });
                }
                catch (SmartException ex)
                {
                    await _audit.LogActivityAsync(null, "FHIR_REFUSED", "Fhir", ClinicalStore.Cut(id, 40), null, "App: " + ex.Error);
                    return StatusCode(ex.Error == "invalid_client" ? 401 : 400, new { error = ex.Error, error_description = ex.Message });
                }
            }
            if (await _access.SignInAsync(id, secret) is not { } access)
            {
                await _audit.LogActivityAsync(null, "FHIR_REFUSED", "Fhir", ClinicalStore.Cut(id, 40), null, "Wrong or unusable client credentials");
                return StatusCode(401, new { error = "invalid_client" });
            }
            await _audit.LogActivityAsync(null, "FHIR_TOKEN", "FhirClient", access.Client.Id.ToString(), null, access.Client.Name);
            return Ok(new { access_token = access.Token, token_type = "Bearer", expires_in = (int)FhirAccess.TokenLife.TotalSeconds, scope = string.Join(' ', access.Client.Resources.Split(' ').Where(FhirService.Supported.ContainsKey).Select(r => $"system/{r}.read")) });
        }

        // ── Capabilities ─────────────────────────────────────────
        /// <summary>SMART App Launch: where and how apps sign in. Only what exists is named; there is no OpenID Connect and no refresh token.</summary>
        [HttpGet(".well-known/smart-configuration")]
        public IActionResult SmartConfiguration() => Ok(new
        {
            authorization_endpoint = Site() + "/ConnectedApps/Authorize", token_endpoint = Base() + "/token",
            grant_types_supported = new[] { "authorization_code", "client_credentials" }, response_types_supported = new[] { "code" }, code_challenge_methods_supported = new[] { "S256" },
            token_endpoint_auth_methods_supported = new[] { "client_secret_basic", "client_secret_post" },
            scopes_supported = new[] { "launch", "launch/patient" }.Concat(FhirService.Supported.Keys.Select(k => $"patient/{k}.rs")),
            capabilities = new[] { "launch-ehr", "launch-standalone", "client-public", "client-confidential-symmetric", "context-ehr-patient", "context-standalone-patient", "context-banner", "permission-patient", "permission-v1", "permission-v2" }
        });

        [HttpGet("metadata")]
        public IActionResult Metadata()
        {
            JsonObject Parameter(string name) => new() { ["name"] = name, ["type"] = name switch { "patient" => "reference", "date" or "birthdate" => "date", "name" or "family" or "given" => "string", _ => "token" } };
            var resources = FhirService.Supported.Select(r => (JsonNode)new JsonObject
            {
                ["type"] = r.Key, ["interaction"] = new JsonArray(new JsonObject { ["code"] = "read" }, new JsonObject { ["code"] = "search-type" }), ["versioning"] = "no-version",
                ["searchParam"] = new JsonArray(r.Value.Select(p => (JsonNode)Parameter(p)).ToArray())
            }).ToArray();
            return Result(new JsonObject
            {
                ["resourceType"] = "CapabilityStatement", ["status"] = "active", ["date"] = "2026-12-26", ["kind"] = "instance", ["fhirVersion"] = "4.0.1", ["format"] = new JsonArray("json"),
                ["software"] = new JsonObject { ["name"] = "MedyxHMS", ["version"] = "2.2" }, ["implementation"] = new JsonObject { ["description"] = "Read-only access to one hospital", ["url"] = Base() },
                ["rest"] = new JsonArray(new JsonObject
                {
                    ["mode"] = "server",
                    ["security"] = new JsonObject
                    {
                        ["service"] = new JsonArray(new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "http://terminology.hl7.org/CodeSystem/restful-security-service", ["code"] = "SMART-on-FHIR" }), ["text"] = "SMART App Launch for apps of doctors and nurses, OAuth2 client credentials for programs" }),
                        ["extension"] = new JsonArray(new JsonObject { ["url"] = "http://fhir-registry.smarthealthit.org/StructureDefinition/oauth-uris", ["extension"] = new JsonArray(new JsonObject { ["url"] = "token", ["valueUri"] = Base() + "/token" }, new JsonObject { ["url"] = "authorize", ["valueUri"] = Site() + "/ConnectedApps/Authorize" }) })
                    },
                    ["resource"] = new JsonArray(resources)
                })
            });
        }

        private string Site() => $"{Request.Scheme}://{Request.Host}";
        private string Base() => Site() + "/fhir";

        // ── Data ─────────────────────────────────────────────────
        private void Require(string type, char right)
        {
            if (!FhirService.Supported.ContainsKey(type)) throw new FhirException(404, "not-supported", "This resource type is not supported.");
            if (!_client.Allows(type) || _session != null && !SmartAccess.Allows(_session.Scopes, type, right)) throw new FhirException(403, "forbidden", $"This client may not read {type}.");
        }

        [HttpGet("{type}/{id}")]
        public async Task<IActionResult> Read(string type, string id)
        {
            Require(type, 'r');
            if (id.Length > 64 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.')) throw FhirException.NotFound();
            if (Request.Query.Keys.FirstOrDefault(k => k != "_format") != null) throw FhirException.Invalid("A read takes no parameters.");
            var (resource, patientId) = await _fhir.ReadAsync(type, id);
            await _audit.LogActivityAsync(_session?.UserId, "FHIR_READ", type, id, null, $"{_client.ClientId} ({_client.Name}){(patientId.HasValue ? ", patient " + patientId : "")}");
            // The fingerprint of the content lets a client ask cheaply whether something changed.
            var tag = $"W/\"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(resource.ToJsonString())))[..16].ToLowerInvariant()}\"";
            Response.Headers.ETag = tag;
            return Request.Headers.IfNoneMatch.ToString() == tag ? StatusCode(304) : Result(resource);
        }

        [HttpGet("{type}")]
        public async Task<IActionResult> Search(string type)
        {
            Require(type, 's');
            var query = Request.Query.ToDictionary(q => q.Key, q => string.Join(q.Key == "date" ? "&" : ",", q.Value.ToArray()));
            var (page, patientId) = await _fhir.SearchAsync(type, query);
            await _audit.LogActivityAsync(_session?.UserId, "FHIR_SEARCH", type, "", null, $"{_client.ClientId} ({_client.Name}), {page.Items.Count} of {page.Total}, parameters: {string.Join(",", query.Keys.Order())}{(patientId.HasValue ? ", patient " + patientId : "")}{(type == "Patient" ? ", patients " + string.Join(",", page.Items.Select(i => (string)i["id"]!)) : "")}");
            string Link(int offset)
            {
                var parts = Request.Query.Where(q => q.Key is not ("_offset" or "_count")).SelectMany(q => q.Value.Select(v => $"{Uri.EscapeDataString(q.Key)}={Uri.EscapeDataString(v ?? "")}")).Append($"_count={page.Count}").Append($"_offset={offset}");
                return $"{Base()}/{type}?{string.Join('&', parts)}";
            }
            var links = new JsonArray(new JsonObject { ["relation"] = "self", ["url"] = Link(page.Offset) });
            if (page.Count > 0 && page.Offset + page.Items.Count < page.Total && page.Items.Count > 0) links.Add(new JsonObject { ["relation"] = "next", ["url"] = Link(page.Offset + page.Count) });
            if (page.Offset > 0) links.Add(new JsonObject { ["relation"] = "previous", ["url"] = Link(Math.Max(0, page.Offset - page.Count)) });
            var bundle = new JsonObject { ["resourceType"] = "Bundle", ["type"] = "searchset", ["total"] = page.Total, ["link"] = links };
            if (page.Items.Count > 0) bundle["entry"] = new JsonArray(page.Items.Select(i => (JsonNode)new JsonObject { ["fullUrl"] = $"{Base()}/{type}/{(string)i["id"]!}", ["resource"] = i, ["search"] = new JsonObject { ["mode"] = "match" } }).ToArray());
            return Result(bundle);
        }

        /// <summary>Changes are not offered: clinical entries need a responsible person in the program.</summary>
        [AcceptVerbs("POST", "PUT", "PATCH", "DELETE"), Route("{type}"), Route("{type}/{id}")]
        public IActionResult Change(string type, string? id = null) => throw new FhirException(405, "not-supported", "This interface is read-only.");
    }
}
