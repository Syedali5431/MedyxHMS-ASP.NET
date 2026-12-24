using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: Sign-in of the mobile app. The same rules as on the website (password, lock-out, two-step code, approval, licence),
// but with short-lived access tokens and a list of devices that can be signed out one by one.
namespace MedyxHMS.Services.Mobile
{
    public sealed record MobileTokens(string AccessToken, int ExpiresInSeconds, string RefreshToken);
    /// <summary>Either tokens, or a code for the app and a text for the person.</summary>
    public sealed record MobileSignIn(MobileTokens? Tokens, string? Error = null, string? Message = null, ApplicationUser? User = null);

    public sealed record MobileDeviceLine(int Id, string UserName, string Device, string Platform, DateTime Since, DateTime LastUsed);

    public sealed class MobileAccess
    {
        public const string EnabledSetting = "Mobile:Enabled";
        public static readonly TimeSpan AccessLife = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan DeviceLife = TimeSpan.FromDays(30);
        private const int MaxDevices = 10;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly SignInGuard _guard;
        private readonly IMFAService _mfa;
        private readonly IConcurrentSessionService _licenceSeats;
        private readonly IAuditService _audit;
        private readonly ITimeLimitedDataProtector _tokens;

        public MobileAccess(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, SignInGuard guard, IMFAService mfa,
            IConcurrentSessionService licenceSeats, IAuditService audit, IDataProtectionProvider protection)
        {
            _db = db;
            _users = users;
            _signIn = signIn;
            _guard = guard;
            _mfa = mfa;
            _licenceSeats = licenceSeats;
            _audit = audit;
            _tokens = protection.CreateProtector("MedyxHMS.MobileAccessToken").ToTimeLimitedDataProtector();
        }

        public async Task<bool> IsEnabledAsync() => await _db.Settings.AsNoTracking().Where(s => s.Key == EnabledSetting).Select(s => s.Value).FirstOrDefaultAsync() == "true";

        public static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        private static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).Replace('+', '-').Replace('/', '_');
        private static string Seat(int sessionId) => "mobile:" + sessionId;
        private static bool IsAlive(MobileSession? s, DateTime now) => s is { EndedAt: null } && s.ExpiresAt > now;

        public async Task<MobileSignIn> SignInAsync(string? name, string? password, string? code, string? device, string? platform, HttpContext http)
        {
            static MobileSignIn No(string error, string message) => new(null, error, message);
            const string wrong = "The user name or the password is wrong.";
            name = name?.Trim() ?? "";
            if (name.Length is 0 or > 256 || string.IsNullOrEmpty(password) || password.Length > 256) return No("invalid", wrong);

            var user = await _users.FindByEmailAsync(name) ?? await _users.FindByNameAsync(name) ?? await _users.Users.FirstOrDefaultAsync(u => u.EmployeeId == name);
            if (user == null)
            {
                await _audit.LogActivityAsync(null, "LOGIN_FAILED", "User", null, null, "Mobile app");
                return No("invalid", wrong);
            }
            var check = await _signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (check.IsLockedOut) return No("locked", "This account is locked for some minutes after wrong attempts.");
            if (!check.Succeeded)
            {
                await _audit.LogActivityAsync(user.Id, "LOGIN_FAILED", "User", user.Id, null, "Mobile app");
                return No("invalid", wrong);
            }
            if (!user.IsActive) return No("inactive", "This account is not active or not approved yet.");
            switch (await _guard.CheckPasswordAsync(user, password, http.Connection.RemoteIpAddress))
            {
                case SignInGuard.PasswordStep.Refuse: return No("password", SignInGuard.RefusedMessage);
                case SignInGuard.PasswordStep.Change: return No("password", "Set a new password on the website first, then sign in here.");
            }
            if (user.MFAEnabled)
            {
                if (string.IsNullOrWhiteSpace(code)) return No("code_needed", "Enter the code from your authenticator app.");
                if (code.Length > 24 || !await _mfa.ValidateLoginMfaAsync(user.Id, code))
                {
                    await _guard.LockAfterWrongCodesAsync(user);
                    return No("code_wrong", "This code is not valid.");
                }
            }

            var now = DateTime.Now;
            var key = NewKey();
            var session = new MobileSession
            {
                UserId = user.Id, DeviceName = Clinical.ClinicalStore.Cut(device, 100) is { Length: > 0 } d ? d : "Unknown device", Platform = Clinical.ClinicalStore.Cut(platform, 20),
                RefreshHash = Hash(key), SecurityStamp = await _users.GetSecurityStampAsync(user), IpAddress = http.Connection.RemoteIpAddress?.ToString() ?? "", CreatedAt = now, LastUsedAt = now, ExpiresAt = now + DeviceLife
            };
            _db.MobileSessions.Add(session);
            await _db.SaveChangesAsync();

            if (await TakeSeatAsync(user, session, http) is { } denied)
            {
                await EndAsync(session, "No free licence");
                return No("licence", denied);
            }
            // The oldest device makes room, so a forgotten phone does not stay signed in behind many others.
            foreach (var old in await _db.MobileSessions.Where(s => s.UserId == user.Id && s.EndedAt == null).OrderByDescending(s => s.LastUsedAt).ThenByDescending(s => s.Id).Skip(MaxDevices).ToListAsync()) await EndAsync(old, "Too many devices");
            await _audit.LogActivityAsync(user.Id, user.MFAEnabled ? "LOGIN_SUCCESS_MFA" : "LOGIN_SUCCESS_MOBILE", "MobileSession", session.Id.ToString(), null, $"Mobile app: {session.DeviceName} ({session.Platform})");
            return new(new(Token(session), (int)AccessLife.TotalSeconds, key), User: user);
        }

        private async Task<string?> TakeSeatAsync(ApplicationUser user, MobileSession session, HttpContext http)
        {
            var roles = await _users.GetRolesAsync(user);
            var role = roles.FirstOrDefault(r => r is "SuperAdmin" or "Admin") ?? roles.FirstOrDefault(r => r != "Patient") ?? roles.FirstOrDefault() ?? "Unknown";
            var decision = await _licenceSeats.TryRegisterLoginAsync(user.Id, role, Seat(session.Id), session.IpAddress, "MedyxHMS app, " + session.Platform);
            return decision.IsAllowed ? null : decision.DenyReason ?? "Too many people are signed in at the moment.";
        }

        private string Token(MobileSession s) => _tokens.Protect($"{s.Id}|{s.UserId}", AccessLife);

        /// <summary>A new access token and a new refresh key. The old key is worthless afterwards.</summary>
        public async Task<MobileSignIn> RefreshAsync(string? key, HttpContext http)
        {
            var ended = new MobileSignIn(null, "ended", "Please sign in again.");
            if (string.IsNullOrEmpty(key) || key.Length > 200) return ended;
            var hash = Hash(key);
            var session = await _db.MobileSessions.FirstOrDefaultAsync(s => s.RefreshHash == hash || s.PreviousHash == hash);
            var now = DateTime.Now;
            if (!IsAlive(session, now)) return ended;
            if (session!.PreviousHash == hash)
            {
                await EndAsync(session, "An old key was used again");
                await _audit.LogActivityAsync(session.UserId, "MOBILE_KEY_REUSED", "MobileSession", session.Id.ToString(), null, session.DeviceName);
                return ended;
            }
            var user = await UserOfAsync(session);
            if (user == null) return ended;
            if (await TakeSeatAsync(user, session, http) is { } denied) return new(null, "licence", denied);

            // Only one of two simultaneous requests may get the new key.
            var next = NewKey();
            var nextHash = Hash(next);
            var changed = await _db.MobileSessions.Where(s => s.Id == session.Id && s.RefreshHash == hash && s.EndedAt == null)
                .ExecuteUpdateAsync(u => u.SetProperty(s => s.RefreshHash, nextHash).SetProperty(s => s.PreviousHash, hash).SetProperty(s => s.LastUsedAt, now).SetProperty(s => s.ExpiresAt, now + DeviceLife));
            return changed == 1 ? new(new(Token(session), (int)AccessLife.TotalSeconds, next), User: user) : ended;
        }

        private async Task<ApplicationUser?> UserOfAsync(MobileSession session)
        {
            var user = await _users.FindByIdAsync(session.UserId);
            if (user is not { IsActive: true }) return null;
            return await _users.GetSecurityStampAsync(user) == session.SecurityStamp ? user : null;
        }

        /// <summary>The person of an access token. Session and account are looked up every time, so signing out works at once.</summary>
        public async Task<(ClaimsPrincipal Principal, MobileSession Session)?> PersonOfAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 2000) return null;
            string[] parts;
            try { parts = _tokens.Unprotect(token).Split('|'); }
            catch (Exception ex) when (ex is CryptographicException or FormatException) { return null; }
            if (parts.Length != 2 || !int.TryParse(parts[0], out var id)) return null;
            var session = await _db.MobileSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (!IsAlive(session, DateTime.Now) || session!.UserId != parts[1] || await UserOfAsync(session) is not { } user) return null;
            await _licenceSeats.MarkActivityAsync(Seat(id));
            return (await _signIn.CreateUserPrincipalAsync(user), session);
        }

        public async Task EndAsync(MobileSession session, string reason)
        {
            session.EndedAt = DateTime.Now;
            session.EndReason = reason;
            await _db.SaveChangesAsync();
            await _licenceSeats.EndSessionAsync(Seat(session.Id));
        }

        public Task<List<MobileSession>> DevicesAsync(string userId)
        {
            var now = DateTime.Now;
            return _db.MobileSessions.AsNoTracking().Where(s => s.UserId == userId && s.EndedAt == null && s.ExpiresAt > now).OrderByDescending(s => s.LastUsedAt).ToListAsync();
        }

        public Task<List<MobileDeviceLine>> AllDevicesAsync()
        {
            var now = DateTime.Now;
            return (from s in _db.MobileSessions.AsNoTracking() where s.EndedAt == null && s.ExpiresAt > now join u in _db.Users on s.UserId equals u.Id orderby s.LastUsedAt descending
                    select new MobileDeviceLine(s.Id, u.UserName ?? "", s.DeviceName, s.Platform, s.CreatedAt, s.LastUsedAt)).Take(500).ToListAsync();
        }

        /// <summary>Signs out one device. With a user id only a device of this person is found.</summary>
        public async Task<bool> SignOutDeviceAsync(int id, string? ownerId, string? byUserId)
        {
            var session = await _db.MobileSessions.FirstOrDefaultAsync(s => s.Id == id && s.EndedAt == null && (ownerId == null || s.UserId == ownerId));
            if (session == null) return false;
            await EndAsync(session, ownerId == null ? "Signed out by an administrator" : "Signed out");
            await _audit.LogActivityAsync(byUserId, "LOGOUT_MOBILE", "MobileSession", id.ToString(), null, session.DeviceName);
            return true;
        }
    }
}
