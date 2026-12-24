using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

// Purpose: Sign-in with the account of the organisation (OpenID Connect: Microsoft Entra ID, AD FS, Keycloak, Okta and others).
// The provider only says who the person is. Which role, hospital and rights the person has is decided in MedyxHMS alone.
namespace MedyxHMS.Services.Security
{
    public sealed record SsoSettings(bool Enabled, string Name, string Authority, string ClientId, string ClientSecret, string GroupClaim, string RoleMap, bool AllowRequests)
    {
        public bool IsReady => Enabled && Authority.Length > 0 && ClientId.Length > 0;
        public string ButtonText => Name.Length > 0 ? Name : "your organisation";
    }

    /// <summary>What the provider said about the person, after its signature, issuer, audience, nonce and time were checked.</summary>
    public sealed record SsoPerson(string Key, string DisplayName, string FirstName, string LastName, string Email, IReadOnlyList<string> Groups);

    /// <summary>One connected account on the settings page.</summary>
    public sealed record SsoLink(string UserId, string UserName, string Provider, bool IsActive);

    public sealed class SsoService
    {
        public const string Scheme = "Sso";
        /// <summary>The name under which a link is kept in AspNetUserLogins.</summary>
        public const string LoginProvider = "Sso";
        public const string SessionMark = "SsoSession";

        /// <summary>Roles a group of the provider can propose. Administrators are made in MedyxHMS only.</summary>
        public static readonly string[] MappableRoles = { "Doctor", "Nurse", "Pharmacist", "Accountant", "Receptionist", "LabTechnician", "Radiologist", "Staff" };

        private readonly ApplicationDbContext _db;
        private readonly IOptionsMonitor<OpenIdConnectOptions> _options;
        private readonly ILogger<SsoService> _log;
        public SsoService(ApplicationDbContext db, IOptionsMonitor<OpenIdConnectOptions> options, ILogger<SsoService> log)
        {
            _db = db;
            _options = options;
            _log = log;
        }

        /// <summary>Can the addresses and keys of the provider be read? Asked for once and then remembered by the library.</summary>
        public async Task<bool> AnswersAsync(CancellationToken stop)
        {
            try
            {
                var found = await _options.Get(Scheme).ConfigurationManager!.GetConfigurationAsync(stop);
                return !string.IsNullOrEmpty(found.AuthorizationEndpoint) && found.SigningKeys.Count > 0;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or HttpRequestException or ArgumentException or TaskCanceledException)
            {
                _log.LogWarning("The identity provider does not answer: {Reason}", ex.Message);
                return false;
            }
        }

        public async Task<SsoSettings> SettingsAsync() => Read(await _db.Settings.AsNoTracking().Where(s => s.Category == "Sso").ToDictionaryAsync(s => s.Key, s => s.Value ?? ""));

        public static SsoSettings Read(IReadOnlyDictionary<string, string> v)
        {
            string Of(string key) => v.TryGetValue("Sso:" + key, out var x) ? x.Trim() : "";
            return new SsoSettings(Of("Enabled") == "true", Of("Name"), Of("Authority").TrimEnd('/'), Of("ClientId"), Of("ClientSecret"), Of("GroupClaim") is { Length: > 0 } g ? g : "groups", Of("RoleMap"), Of("AllowRequests") != "false");
        }

        /// <summary>The provider must be reached over https. Plain http is accepted on this computer only, for tests.</summary>
        public static bool IsSafeAuthority(string? address) => Uri.TryCreate(address, UriKind.Absolute, out var u) && u.UserInfo.Length == 0 && u.Query.Length == 0 && (u.Scheme == "https" || (u.Scheme == "http" && u.IsLoopback));

        /// <summary>The lines "group = role". A line with an unknown or an administrator role is refused.</summary>
        public static List<(string Group, string Role)> ParseRoleMap(string? text)
        {
            var result = new List<(string, string)>();
            foreach (var line in (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var at = line.LastIndexOf('=');
                var role = at < 1 ? null : MappableRoles.FirstOrDefault(r => r.Equals(line[(at + 1)..].Trim(), StringComparison.OrdinalIgnoreCase));
                if (role == null) throw new ClinicalException($"\"{line}\" is not a line like \"group = role\". Possible roles: {string.Join(", ", MappableRoles)}.");
                result.Add((line[..at].Trim(), role));
            }
            return result;
        }

        /// <summary>The role proposed to the administrator who approves the account. Never a decision by itself.</summary>
        public static string ProposedRole(SsoSettings settings, SsoPerson person) =>
            ParseRoleMap(settings.RoleMap).Where(m => person.Groups.Contains(m.Group, StringComparer.OrdinalIgnoreCase)).Select(m => m.Role).FirstOrDefault() ?? "Staff";

        /// <summary>
        /// The person of a checked token. Issuer and subject together name an account at the provider; e-mail and name can change
        /// or be chosen by the person, so they are shown but never used to find an account.
        /// </summary>
        public static SsoPerson? PersonOf(ClaimsPrincipal? principal, string groupClaim)
        {
            var subject = principal?.FindFirst("sub");
            var issuer = principal?.FindFirst("iss")?.Value ?? subject?.Issuer;
            if (subject == null || string.IsNullOrWhiteSpace(subject.Value) || string.IsNullOrWhiteSpace(issuer)) return null;
            string Of(string type, int length) => ClinicalStore.Cut(principal!.FindFirst(type)?.Value, length);
            var name = Of("name", 150);
            var parts = name.Split(' ', 2);
            var first = Of("given_name", 100) is { Length: > 0 } g ? g : parts[0];
            var last = Of("family_name", 100) is { Length: > 0 } f ? f : parts.Length > 1 ? parts[1] : "";
            return new SsoPerson(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(issuer + "|" + subject.Value))), name.Length > 0 ? name : Of("email", 150), first, last, Of("email", 200),
                principal!.FindAll(groupClaim).Select(c => c.Value).Take(200).ToList());
        }
    }

    /// <summary>The settings page is the only place for the settings: a change works for the next sign-in, without a restart.</summary>
    public sealed class SsoOptions : IConfigureNamedOptions<OpenIdConnectOptions>
    {
        private readonly IServiceScopeFactory _scopes;
        public SsoOptions(IServiceScopeFactory scopes) => _scopes = scopes;
        public void Configure(OpenIdConnectOptions options) { }

        public void Configure(string? name, OpenIdConnectOptions o)
        {
            if (name != SsoService.Scheme) return;
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var s = SsoService.Read(db.Settings.AsNoTracking().Where(x => x.Category == "Sso").ToDictionary(x => x.Key, x => x.Value ?? ""));
            // The handler refuses empty values already when the program starts; a switched-off sign-in is never called.
            o.Authority = s.Authority.Length > 0 ? s.Authority : "https://not-configured.invalid";
            o.ClientId = s.ClientId.Length > 0 ? s.ClientId : "not-configured";
            o.ClientSecret = s.ClientSecret.Length > 0 ? s.ClientSecret : null;
            o.RequireHttpsMetadata = !(Uri.TryCreate(o.Authority, UriKind.Absolute, out var u) && u.IsLoopback);
            o.SignInScheme = IdentityConstants.ExternalScheme;
            o.CallbackPath = "/signin-sso";
            o.SignedOutCallbackPath = "/signout-sso";
            o.RemoteSignOutPath = "/signout-remote-sso";
            // Code flow with PKCE. The code comes back in the address, so the cookies can stay SameSite=Lax.
            o.ResponseType = OpenIdConnectResponseType.Code;
            o.ResponseMode = OpenIdConnectResponseMode.Query;
            o.UsePkce = true;
            o.MapInboundClaims = false;
            o.GetClaimsFromUserInfoEndpoint = false;
            o.SaveTokens = false;
            o.Scope.Clear();
            foreach (var x in new[] { "openid", "profile", "email" }) o.Scope.Add(x);
            o.TokenValidationParameters.ClockSkew = TimeSpan.FromMinutes(2);
            o.TokenValidationParameters.RequireSignedTokens = true;
            o.BackchannelTimeout = TimeSpan.FromSeconds(15);
            o.CorrelationCookie.SameSite = o.NonceCookie.SameSite = SameSiteMode.Lax;
            o.CorrelationCookie.SecurePolicy = o.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            // In the code flow the library lets a token without any signature pass. Here every token must be signed.
            o.Events.OnTokenValidated = context =>
            {
                if (context.SecurityToken is not { RawSignature.Length: > 0 }) context.Fail("The token is not signed.");
                return Task.CompletedTask;
            };
            o.Events.OnRemoteFailure = context =>
            {
                context.HttpContext.RequestServices.GetRequiredService<ILogger<SsoService>>().LogWarning("Sign-in at the identity provider failed: {Reason}", context.Failure?.Message);
                context.Response.Redirect("/Account/SsoFailed");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        }
    }

    public static class SsoRegistration
    {
        public static IServiceCollection AddSso(this IServiceCollection services)
        {
            services.AddScoped<SsoService>();
            services.AddSingleton<IConfigureOptions<OpenIdConnectOptions>, SsoOptions>();
            services.AddAuthentication().AddOpenIdConnect(SsoService.Scheme, _ => { });
            // The answer of the provider waits here until the person is signed in or has connected an account.
            services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(IdentityConstants.ExternalScheme, o =>
            {
                o.ExpireTimeSpan = TimeSpan.FromMinutes(10);
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
            return services;
        }
    }
}
