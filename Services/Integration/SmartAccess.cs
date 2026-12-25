using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: Sign-in of people from other apps (SMART App Launch 2: authorization code with PKCE). A doctor or nurse allows
// one app to read the record of one patient for an hour. There are no refresh tokens, no writing and no confidential charts.
namespace MedyxHMS.Services.Integration
{
    /// <summary>The request of an app, with the names of OAuth 2.0.</summary>
    public sealed record SmartRequest(string? Response_type, string? Client_id, string? Redirect_uri, string? Scope, string? State, string? Aud, string? Launch, string? Code_challenge, string? Code_challenge_method);

    /// <summary>A refusal. <paramref name="Error"/> empty: the address of the app is not proven, so the person must not be sent there.</summary>
    public sealed class SmartException : Exception
    {
        public string Error { get; }
        public SmartException(string error, string message) : base(message) => Error = error;
    }

    public sealed record SmartOffer(FhirClient Client, FhirApp App, IReadOnlyList<string> Scopes, int? PatientId);
    public sealed record SmartToken(string Token, FhirAppSession Session);

    public sealed class SmartAccess
    {
        public static readonly TimeSpan SessionLife = TimeSpan.FromHours(1);
        public static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(1);
        public static readonly TimeSpan LaunchLife = TimeSpan.FromMinutes(5);
        public static readonly string[] Roles = { "Doctor", "Nurse" };

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IAuditService _audit;
        private readonly ITimeLimitedDataProtector _tokens, _launches;

        public SmartAccess(ApplicationDbContext db, UserManager<ApplicationUser> users, IAuditService audit, IDataProtectionProvider protection)
        {
            _db = db;
            _users = users;
            _audit = audit;
            _tokens = protection.CreateProtector("MedyxHMS.FhirAppToken").ToTimeLimitedDataProtector();
            _launches = protection.CreateProtector("MedyxHMS.FhirAppLaunch").ToTimeLimitedDataProtector();
        }

        // ── Registration ─────────────────────────────────────────
        /// <summary>https, or http on the person's own computer. No fragment and no sign-in data in the address.</summary>
        public static bool IsSafeAddress(string? text) =>
            text is { Length: > 0 and <= 500 } && !text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) && Uri.TryCreate(text, UriKind.Absolute, out var u)
            && (u.Scheme == Uri.UriSchemeHttps || (u.Scheme == Uri.UriSchemeHttp && (u.Host == "localhost" || u.Host == "127.0.0.1")))
            && u.UserInfo.Length == 0 && !text.Contains('#') && !text.Contains('*');

        public static FhirApp Register(bool isPublic, string? redirects, string? launchUrl)
        {
            var list = (redirects ?? "").Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
            if (list.Count is 0 or > 10 || !list.All(IsSafeAddress)) throw new ClinicalException("Enter one to ten return addresses of the app, one in each line. They must begin with https:// and have no # or *.");
            var joined = string.Join('\n', list);
            if (joined.Length > 2000) throw new ClinicalException("The return addresses are too long.");
            launchUrl = launchUrl?.Trim() ?? "";
            if (launchUrl.Length > 0 && !IsSafeAddress(launchUrl)) throw new ClinicalException("The start address of the app must begin with https:// and have no # or *.");
            return new FhirApp { IsPublic = isPublic, RedirectUris = joined, LaunchUrl = launchUrl };
        }

        // ── Scopes ───────────────────────────────────────────────
        private static readonly Regex PatientScope = new(@"^patient/(?<type>\*|[A-Za-z]{1,40})\.(?<right>read|write|\*|c?r?u?d?s?)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>What an app gets of what it asked for: never more than its own rights, never writing.</summary>
        public static List<string> Grant(string? asked, FhirClient client)
        {
            var given = new List<string>();
            foreach (var scope in (asked ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
            {
                if (scope is "launch" or "launch/patient") { given.Add(scope); continue; }
                if (PatientScope.Match(scope) is not { Success: true } m) continue; // others are not offered; the answer names what was given
                var right = m.Groups["right"].Value switch
                {
                    "read" or "*" => "read",
                    "write" or "" => "",
                    var letters => string.Concat(letters.Where(c => c is 'r' or 's'))
                };
                if (right.Length == 0) continue;
                var type = m.Groups["type"].Value;
                foreach (var one in FhirService.Supported.Keys.Where(k => (type == "*" || type == k) && client.Allows(k))) given.Add($"patient/{one}.{right}");
            }
            return given.Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>'r' reads one record, 's' searches.</summary>
        public static bool Allows(string scopes, string type, char right) => scopes.Split(' ').Any(s =>
            s.StartsWith($"patient/{type}.", StringComparison.Ordinal) && s[(s.LastIndexOf('.') + 1)..] is var r && (r == "read" || r.Contains(right)));

        // ── Start from the chart ─────────────────────────────────
        public string NewLaunch(int clientId, int patientId, string userId) => _launches.Protect($"{clientId}|{patientId}|{userId}", LaunchLife);

        private int? PatientOfLaunch(string launch, int clientId, string userId)
        {
            if (launch.Length > 2000 || Open(_launches, launch) is not { } text) return null;
            var parts = text.Split('|');
            return parts.Length == 3 && parts[0] == clientId.ToString() && parts[2] == userId && int.TryParse(parts[1], out var patient) ? patient : null;
        }

        private static string? Open(ITimeLimitedDataProtector protector, string text)
        {
            try { return protector.Unprotect(text); }
            catch (Exception ex) when (ex is CryptographicException or FormatException) { return null; }
        }

        // ── Permission ───────────────────────────────────────────
        private static bool IsUsable(FhirClient c) => c.IsActive && c.ExpiresAt > DateTime.Now && c.Hospital.IsActive;

        /// <summary>Checks the request of an app. The order matters: before client and return address are proven, nobody is sent anywhere.</summary>
        public async Task<SmartOffer> CheckAsync(SmartRequest q, string fhirAddress, string userId)
        {
            var app = q.Client_id is { Length: > 0 and <= 40 } id ? await _db.FhirApps.AsNoTracking().Include(a => a.FhirClient).ThenInclude(c => c.Hospital).FirstOrDefaultAsync(a => a.FhirClient.ClientId == id) : null;
            if (app == null || !IsUsable(app.FhirClient)) throw new SmartException("", "This app is not known here, or its access was switched off. Ask your administrator.");
            if (!app.ReturnsTo(q.Redirect_uri)) throw new SmartException("", "The app gave a return address that is not registered. For safety you are not sent there. Ask your administrator.");

            if (string.IsNullOrEmpty(q.State) || q.State.Length > 1000) throw new SmartException("invalid_request", "state is needed");
            if (q.Response_type != "code") throw new SmartException("unsupported_response_type", "Only response_type=code is supported");
            if (q.Code_challenge_method != "S256" || q.Code_challenge is not { Length: 43 } challenge || !challenge.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) throw new SmartException("invalid_request", "PKCE with code_challenge_method=S256 is needed");
            if (!string.Equals(q.Aud?.TrimEnd('/'), fhirAddress, StringComparison.OrdinalIgnoreCase)) throw new SmartException("invalid_request", "aud must be the FHIR address of this server");
            var scopes = Grant(q.Scope, app.FhirClient);
            if (!scopes.Any(s => s.StartsWith("patient/"))) throw new SmartException("invalid_scope", "None of the requested scopes can be given");
            if (string.Join(' ', scopes).Length > 2000) throw new SmartException("invalid_scope", "Too many scopes");
            int? patient = null;
            if (!string.IsNullOrEmpty(q.Launch))
                patient = PatientOfLaunch(q.Launch, app.FhirClientId, userId) ?? throw new SmartException("invalid_request", "The launch has expired or belongs to another person");
            return new SmartOffer(app.FhirClient, app, scopes, patient);
        }

        /// <summary>Notes the permission of the person and returns the code for the app. The caller has checked the patient.</summary>
        public async Task<string> AllowAsync(SmartOffer offer, SmartRequest q, int patientId, ApplicationUser user)
        {
            var code = Base64Url(RandomNumberGenerator.GetBytes(32));
            var now = DateTime.Now;
            var session = new FhirAppSession
            {
                FhirClientId = offer.Client.Id, UserId = user.Id, UserName = user.UserName ?? "", PatientId = patientId, Scopes = string.Join(' ', offer.Scopes), SecurityStamp = await _users.GetSecurityStampAsync(user),
                CodeHash = FhirAccess.Hash(code), CodeChallenge = q.Code_challenge!, RedirectUri = q.Redirect_uri!, CodeExpiresAt = now + CodeLife, CreatedAt = now, ExpiresAt = now + SessionLife
            };
            _db.FhirAppSessions.Add(session);
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(user.Id, "FHIR_APP_ALLOWED", "FhirAppSession", session.Id.ToString(), null, $"{offer.Client.Name}, patient {patientId}, {session.Scopes}");
            return code;
        }

        // ── Code for token ───────────────────────────────────────
        /// <summary>Exchanges the code for a token. Every mistake ends the permission, so a stolen code cannot be tried again.</summary>
        public async Task<SmartToken> ExchangeAsync(string? clientId, string? secret, string? code, string? redirectUri, string? verifier)
        {
            var app = clientId is { Length: > 0 and <= 40 } ? await _db.FhirApps.AsNoTracking().Include(a => a.FhirClient).ThenInclude(c => c.Hospital).FirstOrDefaultAsync(a => a.FhirClient.ClientId == clientId) : null;
            var secretRight = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(app?.FhirClient.SecretHash is { Length: 64 } h ? h : new string('0', 64)), Encoding.ASCII.GetBytes(FhirAccess.Hash(secret ?? "")));
            if (app == null || !IsUsable(app.FhirClient) || !app.IsPublic && !secretRight) throw new SmartException("invalid_client", "The app or its secret is wrong");

            SmartException No() => new("invalid_grant", "The code is not valid");
            if (code is not { Length: > 0 and <= 200 }) throw No();
            var hash = FhirAccess.Hash(code);
            var session = await _db.FhirAppSessions.FirstOrDefaultAsync(s => s.CodeHash == hash);
            if (session == null || session.FhirClientId != app.FhirClientId) throw No();
            if (session.CodeUsedAt != null)
            {
                // Somebody has a copy of the code: the token given for it ends too.
                await EndAsync(session, "The code was used twice");
                throw No();
            }
            var now = DateTime.Now;
            session.CodeUsedAt = now;
            var right = session.EndedAt == null && session.CodeExpiresAt > now && redirectUri == session.RedirectUri && Matches(verifier, session.CodeChallenge) && await PersonOfAsync(session, app.FhirClient.HospitalId) != null;
            if (!right) { session.EndedAt = now; session.EndReason = "Wrong or late exchange of the code"; }
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException)
            {
                // Another request with the same code was faster. That is a second use too: its token ends.
                _db.ChangeTracker.Clear();
                if (await _db.FhirAppSessions.FirstOrDefaultAsync(s => s.CodeHash == hash) is { } taken) await EndAsync(taken, "The code was used twice");
                throw No();
            }
            if (!right) throw No();
            await _db.FhirClients.Where(c => c.Id == app.FhirClientId).ForEachAsync(c => c.LastUsedAt = now);
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(session.UserId, "FHIR_APP_TOKEN", "FhirAppSession", session.Id.ToString(), null, $"{app.FhirClient.Name}, patient {session.PatientId}");
            return new SmartToken(_tokens.Protect(session.Id.ToString(), session.ExpiresAt - now), session);
        }

        /// <summary>RFC 7636: the challenge is the SHA-256 value of the secret word the app sends now.</summary>
        public static bool Matches(string? verifier, string challenge) =>
            verifier is { Length: >= 43 and <= 128 } && verifier.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '~')
            && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))), Encoding.ASCII.GetBytes(challenge));

        private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        // ── Every request ────────────────────────────────────────
        /// <summary>App, account, role and hospital are looked up every time, so every change works at once.</summary>
        public async Task<FhirAppSession?> SessionOfAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 2000 || !int.TryParse(Open(_tokens, token), out var id)) return null;
            var session = await _db.FhirAppSessions.AsNoTracking().Include(s => s.FhirClient).ThenInclude(c => c.Hospital).FirstOrDefaultAsync(s => s.Id == id);
            if (session is not { EndedAt: null, CodeUsedAt: not null } || session.ExpiresAt <= DateTime.Now || !IsUsable(session.FhirClient)) return null;
            return await PersonOfAsync(session, session.FhirClient.HospitalId) == null ? null : session;
        }

        private async Task<ApplicationUser?> PersonOfAsync(FhirAppSession session, int hospitalId)
        {
            var user = await _users.FindByIdAsync(session.UserId);
            if (user is not { IsActive: true } || await _users.GetSecurityStampAsync(user) != session.SecurityStamp) return null;
            if (!(await _users.GetRolesAsync(user)).Any(Roles.Contains)) return null;
            var (hospitals, _) = await HospitalContextMiddleware.GetUserHospitalsAsync(_db, user.Id, false);
            return hospitals.Any(h => h.Id == hospitalId) ? user : null;
        }

        // ── Overview and end ─────────────────────────────────────
        public Task<List<FhirAppSession>> OpenSessionsAsync(string userId)
        {
            var now = DateTime.Now;
            return _db.FhirAppSessions.AsNoTracking().Include(s => s.FhirClient).Where(s => s.UserId == userId && s.EndedAt == null && s.CodeUsedAt != null && s.ExpiresAt > now && s.FhirClient.IsActive).OrderByDescending(s => s.Id).ToListAsync();
        }

        public async Task<bool> EndOwnAsync(int id, string userId)
        {
            var session = await _db.FhirAppSessions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId && s.EndedAt == null);
            if (session == null) return false;
            await EndAsync(session, "Ended by the person");
            return true;
        }

        private async Task EndAsync(FhirAppSession session, string reason)
        {
            session.EndedAt ??= DateTime.Now;
            session.EndReason = reason;
            await _db.SaveChangesAsync();
            await _audit.LogActivityAsync(session.UserId, "FHIR_APP_ENDED", "FhirAppSession", session.Id.ToString(), null, reason);
        }

        /// <summary>Apps in a browser may only call from the places they are registered for.</summary>
        public async Task<bool> IsOriginOfAppAsync(string origin)
        {
            if (origin.Length > 300) return false;
            var now = DateTime.Now;
            var lists = await _db.FhirApps.AsNoTracking().Where(a => a.FhirClient.IsActive && a.FhirClient.ExpiresAt > now && a.RedirectUris.Contains(origin)).Select(a => a.RedirectUris).ToListAsync();
            return lists.SelectMany(l => l.Split('\n')).Any(a => Uri.TryCreate(a, UriKind.Absolute, out var u) && string.Equals(u.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase));
        }
    }
}
