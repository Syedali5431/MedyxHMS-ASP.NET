using System.Net;
using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

// Purpose: Signed-in sessions end when the person signs out or the account is switched off, and wrong two-step codes are counted.
namespace MedyxHMS.Services.Security
{
    /// <summary>A switched-off account loses its running sessions at the next check (every minute).</summary>
    public sealed class MedyxSignInManager : SignInManager<ApplicationUser>
    {
        public MedyxSignInManager(UserManager<ApplicationUser> userManager, IHttpContextAccessor contextAccessor, IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
            IOptions<IdentityOptions> options, ILogger<SignInManager<ApplicationUser>> logger, IAuthenticationSchemeProvider schemes, IUserConfirmation<ApplicationUser> confirmation)
            : base(userManager, contextAccessor, claimsFactory, options, logger, schemes, confirmation) { }

        public override async Task<ApplicationUser?> ValidateSecurityStampAsync(ClaimsPrincipal? principal)
        {
            var user = await base.ValidateSecurityStampAsync(principal);
            return user is { IsActive: true } ? user : null;
        }
    }

    /// <summary>Remembers signed-out sessions, so a copied sign-in cookie is worthless after signing out.</summary>
    public static class SessionRevocation
    {
        private const string Id = "medyx.sid";

        /// <summary>
        /// An open page asks for new notices every minute. Such a question must not count as activity, or an unattended computer
        /// would never be signed out. The page adds the header when the person has typed, clicked or scrolled since the last question.
        /// </summary>
        public static bool IsAutomatic(HttpRequest request) =>
            request.Path.Equals("/Notifications/UnreadCount", StringComparison.OrdinalIgnoreCase) && request.Headers["X-User-Active"] != "1";

        public static void Configure(CookieAuthenticationOptions options)
        {
            options.Events.OnCheckSlidingExpiration = context =>
            {
                if (IsAutomatic(context.Request)) context.ShouldRenew = false;
                return Task.CompletedTask;
            };
            var validate = options.Events.OnValidatePrincipal;
            options.Events.OnSigningIn = context =>
            {
                context.Properties.Items[Id] = Guid.NewGuid().ToString("N");
                return Task.CompletedTask;
            };
            options.Events.OnSigningOut = async context =>
            {
                // While a cookie is being checked the sign-in cannot be asked for again: the request would wait for itself.
                if (context.HttpContext.Items.ContainsKey(Id)) return;
                var current = await context.HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
                if (current.Properties?.Items.TryGetValue(Id, out var sid) == true && sid != null)
                    Cache(context.HttpContext).Set(Id + sid, true, TimeSpan.FromDays(1));
            };
            options.Events.OnValidatePrincipal = async context =>
            {
                context.Properties.Items.TryGetValue(Id, out var sid);
                if (sid != null && Cache(context.HttpContext).TryGetValue(Id + sid, out _))
                {
                    context.RejectPrincipal();
                    return;
                }
                if (validate == null) return;
                context.HttpContext.Items[Id] = true;
                try { await validate(context); }
                finally { context.HttpContext.Items.Remove(Id); }
                if (IsAutomatic(context.Request)) context.ShouldRenew = false; // the check of the account each minute would renew it too
                if (context.Principal == null && sid != null) Cache(context.HttpContext).Set(Id + sid, true, TimeSpan.FromDays(1));
            };
        }

        private static IMemoryCache Cache(HttpContext context) => context.RequestServices.GetRequiredService<IMemoryCache>();
    }

    public sealed class SignInGuard
    {
        private const int MaxWrongCodes = 5;
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
        public const string MustChange = "MustChangePassword";

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly bool _publishedAllowed;

        public SignInGuard(ApplicationDbContext db, UserManager<ApplicationUser> users, IConfiguration configuration)
        {
            _db = db;
            _users = users;
            _publishedAllowed = configuration.GetValue<bool>("Security:AllowPublishedPasswords");
        }

        /// <summary>
        /// Wrong two-step codes are counted per account over 15 minutes. (The normal counter starts again with every correct
        /// password, so somebody who knows the password could go on guessing codes.) Returns true when the account is locked now.
        /// </summary>
        public async Task<bool> LockAfterWrongCodesAsync(ApplicationUser user)
        {
            var since = DateTime.Now - Window;
            var wrong = await _db.AuditLogs.AsNoTracking().CountAsync(a => a.UserId == user.Id && a.Action == "MFA_LOGIN_FAILED" && a.Timestamp > since
                && !_db.AuditLogs.Any(ok => ok.UserId == user.Id && ok.Action == "LOGIN_SUCCESS_MFA" && ok.Timestamp > a.Timestamp));
            if (wrong < MaxWrongCodes) return false;
            await _users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow + Window);
            return true;
        }

        public enum PasswordStep { None, Change, Refuse }

        /// <summary>
        /// A password that is printed in the public documents must be changed before the account can be used. Because everybody
        /// can look it up, this is only possible in the hospital (on the server or in the local network), not over the internet.
        /// </summary>
        public async Task<PasswordStep> CheckPasswordAsync(ApplicationUser user, string password, IPAddress? address)
        {
            // Initial password of new staff: changed at the first sign-in, as before.
            var initial = password == "Medyx147";
            var administrator = await _users.IsInRoleAsync(user, "Admin") || await _users.IsInRoleAsync(user, "SuperAdmin");
            if (PasswordRules.IsPublished(password) && !(initial && !administrator))
            {
                if (_publishedAllowed && !initial) return PasswordStep.None;
                return IsLocalNetwork(address) ? PasswordStep.Change : PasswordStep.Refuse;
            }
            return initial || await _users.GetAuthenticationTokenAsync(user, "Medyx", MustChange) != null ? PasswordStep.Change : PasswordStep.None;
        }

        public Task RequirePasswordChangeAsync(ApplicationUser user) => _users.SetAuthenticationTokenAsync(user, "Medyx", MustChange, "1");
        public Task PasswordChangedAsync(ApplicationUser user) => _users.RemoveAuthenticationTokenAsync(user, "Medyx", MustChange);

        public const string RefusedMessage =
            "This account still has the standard password from the installation documents. It cannot be used over the internet. Sign in once on the hospital's own network or on the server and set a new password.";

        public static bool IsLocalNetwork(IPAddress? address)
        {
            if (address == null) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (IPAddress.IsLoopback(address)) return true;
            var b = address.GetAddressBytes();
            return b.Length == 4
                ? b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168)
                : address.IsIPv6LinkLocal || (b[0] & 0xFE) == 0xFC;
        }
    }
}
