using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: The second person signs on the same screen with their own user name and password. Nobody is signed in by this.
namespace MedyxHMS.Services.Clinical
{
    public class SecondPersonInput
    {
        public string? SecondUser { get; set; }
        public string? SecondPassword { get; set; }
    }

    public sealed record Signature(string UserId, string Name, bool IsPharmacist);

    public class SecondPersonCheck
    {
        public static readonly string[] Roles = { ClinicalRoles.Doctor, ClinicalRoles.Nurse, "Pharmacist" };
        private readonly ClinicalStore _store;
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly SignInGuard _guard;
        private readonly IHttpContextAccessor _http;

        public SecondPersonCheck(ClinicalStore store, SignInManager<ApplicationUser> signIn, SignInGuard guard, IHttpContextAccessor http)
        {
            _store = store;
            _signIn = signIn;
            _guard = guard;
            _http = http;
        }

        /// <summary>The person, or a refusal. Wrong passwords count towards the lock of the account, as at the sign-in page.</summary>
        public virtual async Task<Signature> VerifyAsync(SecondPersonInput input, int? hospitalId)
        {
            var name = input.SecondUser?.Trim() ?? "";
            if (name.Length == 0 || string.IsNullOrEmpty(input.SecondPassword)) throw new ClinicalException("A second person must sign with their own user name and password. Nothing was saved.");
            if (name.Length > 256 || input.SecondPassword.Length > 200) throw new ClinicalException(Wrong);
            var users = _signIn.UserManager;
            var user = await users.FindByEmailAsync(name) ?? await users.FindByNameAsync(name) ?? await users.Users.FirstOrDefaultAsync(u => u.EmployeeId == name);
            if (user == null) throw new ClinicalException(Wrong);
            if (user.Id == _store.User.Id) throw new ClinicalException("The second person must be somebody else. Nothing was saved.");
            var check = await _signIn.CheckPasswordSignInAsync(user, input.SecondPassword, lockoutOnFailure: true);
            if (!check.Succeeded)
            {
                await _store.AuditAsync("SECOND PERSON REFUSED", "User", user.Id, check.IsLockedOut ? "The account is locked." : "Wrong password.");
                throw new ClinicalException(check.IsLockedOut ? "The account of the second person is locked after too many wrong passwords. Nothing was saved." : Wrong);
            }
            if (!user.IsActive) throw new ClinicalException("The account of the second person is not active. Nothing was saved.");
            if (await _guard.CheckPasswordAsync(user, input.SecondPassword, _http.HttpContext?.Connection.RemoteIpAddress) != SignInGuard.PasswordStep.None)
                throw new ClinicalException("The second person must first sign in and choose a password of their own. Nothing was saved.");
            var roles = await users.GetRolesAsync(user);
            if (!roles.Any(r => Roles.Contains(r))) throw new ClinicalException("The second person must be a doctor, a nurse or a pharmacist. Nothing was saved.");
            var (hospitals, _) = await HospitalContextMiddleware.GetUserHospitalsAsync(_store.Db, user.Id, roles.Contains("SuperAdmin"));
            if (hospitalId != null && hospitals.All(h => h.Id != hospitalId)) throw new ClinicalException("The second person does not work in this hospital. Nothing was saved.");
            return new Signature(user.Id, user.UserName ?? user.Email ?? user.Id, roles.Contains("Pharmacist"));
        }

        private const string Wrong = "The user name or password of the second person is not right. Nothing was saved.";
    }
}
