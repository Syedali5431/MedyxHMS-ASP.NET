using MedyxHMS.Models;
using MedyxHMS.Services.Security;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Sign-in with the account of the organisation. An account is connected only by somebody who has just proved to own
// both sides, or by an administrator who approves a request. A matching e-mail address alone never connects anything.
namespace MedyxHMS.Controllers
{
    public partial class AccountController
    {
        private SsoService Sso => HttpContext.RequestServices.GetRequiredService<SsoService>();

        /// <summary>The checked answer of the provider, while it is waiting in its short-lived cookie.</summary>
        private async Task<(SsoSettings Settings, SsoPerson? Person)> SsoAnswerAsync()
        {
            var settings = await Sso.SettingsAsync();
            if (!settings.IsReady) return (settings, null);
            var answer = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
            return (settings, answer.Succeeded ? SsoService.PersonOf(answer.Principal, settings.GroupClaim) : null);
        }

        private IActionResult SsoStopped(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Login));
        }

        /// <summary>Hands over to the identity provider.</summary>
        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoStart(string? returnUrl = null)
        {
            if (!(await Sso.SettingsAsync()).IsReady) return NotFound();
            if (!await Sso.AnswersAsync(HttpContext.RequestAborted)) return SsoStopped("Your organisation's sign-in cannot be reached at the moment. Sign in with your MedyxHMS password.");
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            var next = Url.Action(nameof(SsoDone), new { returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
            return Challenge(new AuthenticationProperties { RedirectUri = next }, SsoService.Scheme);
        }

        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoFailed()
        {
            await _auditService.LogActivityAsync(null, "LOGIN_FAILED_SSO", "User", null, null, "The identity provider refused or its answer was not valid");
            return SsoStopped("The sign-in at your organisation did not work. Try again, or sign in with your MedyxHMS password.");
        }

        /// <summary>Back from the provider: sign in, or offer to connect an account.</summary>
        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoDone(string? returnUrl = null)
        {
            var (settings, person) = await SsoAnswerAsync();
            if (!settings.IsReady) return NotFound();
            if (person == null) return SsoStopped("The sign-in at your organisation has expired. Please try again.");

            // Signed in already: the person came from My Profile to connect the account. The page asks before anything is connected.
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(SsoConnect));

            var user = await _userManager.FindByLoginAsync(SsoService.LoginProvider, person.Key);
            if (user == null) return RedirectToAction(nameof(SsoConnect));

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            if (await _userManager.IsLockedOutAsync(user)) return SsoStopped("This account is locked for some minutes. Please try again later.");
            if (!user.IsActive)
            {
                await _auditService.LogActivityAsync(user.Id, "LOGIN_REFUSED_INACTIVE", "User", user.Id, null, "Single sign-on");
                return SsoStopped(await InactiveMessageAsync(user.Id));
            }

            var session = HttpContext.Session;
            session.SetString("MFA_RememberMe", "False");
            session.SetString("MFA_ReturnUrl", returnUrl ?? "");
            session.SetString("MFA_Role", "");
            session.SetString("MFA_Hospital", "");
            session.Remove("ForcePwd_UserId");
            session.SetString(SsoService.SessionMark, "1");
            // Two-step sign-in of MedyxHMS stays in force: the provider cannot switch it off.
            if (user.MFAEnabled)
            {
                session.SetInt32("MFA_Attempts", 0);
                session.SetString("MFA_UserId", user.Id);
                return RedirectToAction(nameof(VerifyMFA));
            }
            return await CompleteSignInAsync(user, false, null, null, returnUrl, "LOGIN_SUCCESS_SSO", () => View(nameof(Login), new LoginViewModel()));
        }

        /// <summary>The account of the organisation is known, but not yet connected with an account of MedyxHMS.</summary>
        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoConnect()
        {
            var (settings, person) = await SsoAnswerAsync();
            if (!settings.IsReady) return NotFound();
            if (person == null) return SsoStopped("The sign-in at your organisation has expired. Please try again.");
            return View(new SsoConnectViewModel { Person = person, Settings = settings, SignedInAs = User.Identity?.IsAuthenticated == true ? User.Identity.Name : null, ProposedRole = SsoService.ProposedRole(settings, person) });
        }

        /// <summary>Null when the accounts are connected, otherwise the page that says why not.</summary>
        private async Task<IActionResult?> ConnectAsync(ApplicationUser user, SsoPerson person, SsoSettings settings)
        {
            if (await _userManager.FindByLoginAsync(SsoService.LoginProvider, person.Key) is { } owner && owner.Id != user.Id)
                return SsoStopped("This account of your organisation is connected with another MedyxHMS account. An administrator can disconnect it.");
            // One person, one account at the provider: a new connection replaces the old one.
            foreach (var old in (await _userManager.GetLoginsAsync(user)).Where(l => l.LoginProvider == SsoService.LoginProvider))
                await _userManager.RemoveLoginAsync(user, old.LoginProvider, old.ProviderKey);
            var result = await _userManager.AddLoginAsync(user, new UserLoginInfo(SsoService.LoginProvider, person.Key, $"{settings.ButtonText}: {(person.Email.Length > 0 ? person.Email : person.DisplayName)}"));
            if (!result.Succeeded) return SsoStopped("The accounts could not be connected. Please try again.");
            await _auditService.LogActivityAsync(user.Id, "SSO_CONNECTED", "User", user.Id, null, settings.Authority);
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            TempData["SuccessMessage"] = $"Your account is connected with {settings.ButtonText}.";
            return null;
        }

        /// <summary>Connects the account the person is signed in with.</summary>
        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> SsoConnectMine()
        {
            var (settings, person) = await SsoAnswerAsync();
            var user = await _userManager.GetUserAsync(User);
            if (person == null || user == null) return SsoStopped("The sign-in at your organisation has expired. Please try again.");
            if (await ConnectAsync(user, person, settings) is { } stopped) return stopped;
            await _signInManager.RefreshSignInAsync(user); // replacing an older connection ends sessions; this one goes on
            return RedirectToAction(nameof(Profile));
        }

        /// <summary>Connects an account after its password was entered, then goes on like every sign-in, with the two-step code.</summary>
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> SsoConnectWithPassword(string? email, string? password)
        {
            var (settings, person) = await SsoAnswerAsync();
            if (person == null) return SsoStopped("The sign-in at your organisation has expired. Please try again.");
            IActionResult Again(string message) { TempData["ErrorMessage"] = message; return RedirectToAction(nameof(SsoConnect)); }
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return Again("Enter your user name and password.");

            var user = await _userManager.FindByEmailAsync(email) ?? await _userManager.FindByNameAsync(email) ?? await _userManager.Users.FirstOrDefaultAsync(u => u.EmployeeId == email);
            var check = user == null ? null : await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (check?.Succeeded != true)
            {
                await _auditService.LogActivityAsync(user?.Id, "LOGIN_FAILED", "User", user?.Id, null, "Connecting single sign-on");
                return Again(check?.IsLockedOut == true ? "Account locked out due to multiple failed login attempts." : "Invalid login attempt.");
            }
            if (!user!.IsActive) return SsoStopped(await InactiveMessageAsync(user.Id));

            var step = await NextStepAsync(this, user, new LoginViewModel { Email = email, Password = password }, null, Guard);
            if (step.Error != null) return SsoStopped(step.Error);
            if (step.Action != null)
            {
                // A new password or the code comes first. The person connects the account afterwards in My Profile.
                HttpContext.Session.SetString("MFA_ReturnUrl", Url.Action(nameof(SsoConnect))!);
                return RedirectToAction(step.Action);
            }
            if (await ConnectAsync(user, person, settings) is { } stopped) return stopped;
            return await CompleteSignInAsync(user, false, null, null, null, "LOGIN_SUCCESS", () => View(nameof(Login), new LoginViewModel()));
        }

        /// <summary>Asks for a new account. It stays closed until an administrator has approved it.</summary>
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> SsoRequest(string? employeeId, string? requestedRole)
        {
            var (settings, person) = await SsoAnswerAsync();
            if (person == null) return SsoStopped("The sign-in at your organisation has expired. Please try again.");
            if (!settings.AllowRequests) return NotFound();
            IActionResult Again(string message) { TempData["ErrorMessage"] = message; return RedirectToAction(nameof(SsoConnect)); }
            employeeId = (employeeId ?? "").Trim();
            if (employeeId.Length is < 1 or > 50) return Again("Enter your employee ID.");
            if (!SsoService.MappableRoles.Contains(requestedRole)) return Again("Choose a role from the list.");
            if (person.Email.Length == 0 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(person.Email)) return Again("Your organisation did not send an e-mail address. Please use the sign-up page instead.");
            if (await _userManager.FindByLoginAsync(SsoService.LoginProvider, person.Key) != null) return SsoStopped("There is a request or an account for you already.");
            if (await _userManager.FindByEmailAsync(person.Email) != null || await _userManager.FindByNameAsync(person.Email) != null)
                return Again("There is already an account with your e-mail address. Connect it with its password.");
            if (await _userManager.Users.AnyAsync(u => u.EmployeeId == employeeId)) return Again("This employee ID is already in use.");

            var user = new ApplicationUser
            {
                Id = await GetNextNumericUserIdAsync(), UserName = person.Email, Email = person.Email, EmployeeId = employeeId,
                FirstName = person.FirstName.Length > 0 ? person.FirstName : person.Email, LastName = person.LastName, IsActive = false, CreatedDate = DateTime.Now
            };
            var created = await _userManager.CreateAsync(user);
            if (!created.Succeeded) return Again(string.Join(" ", created.Errors.Select(e => e.Description)));
            if (!await _roleManager.RoleExistsAsync(requestedRole!)) await _roleManager.CreateAsync(new IdentityRole(requestedRole!));
            await _userManager.AddToRoleAsync(user, requestedRole!);
            await _userManager.AddLoginAsync(user, new UserLoginInfo(SsoService.LoginProvider, person.Key, $"{settings.ButtonText}: {person.Email}"));
            _context.AccountApprovalRequests.Add(new AccountApprovalRequest
            {
                RequestedUserId = user.Id, RequestedRole = requestedRole!, Status = "Pending", RequestedAtUtc = DateTime.UtcNow,
                Notes = $"Signed in with {settings.ButtonText}. Role proposed by its groups: {SsoService.ProposedRole(settings, person)}."
            });
            await _context.SaveChangesAsync();
            await _auditService.LogActivityAsync(user.Id, "SIGNUP_REQUEST_CREATED", "AccountApprovalRequest", user.Id, null, $"{requestedRole}, single sign-on");
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            TempData["SuccessMessage"] = "Your request was sent. You can sign in after an administrator has approved it.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> SsoDisconnect()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));
            if (!await _userManager.HasPasswordAsync(user))
            {
                TempData["ErrorMessage"] = "Your account has no password of its own, so you could not sign in any more. Ask an administrator to set one first.";
                return RedirectToAction(nameof(Profile));
            }
            foreach (var login in (await _userManager.GetLoginsAsync(user)).Where(l => l.LoginProvider == SsoService.LoginProvider))
                await _userManager.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
            await _auditService.LogActivityAsync(user.Id, "SSO_DISCONNECTED", "User", user.Id);
            await _signInManager.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "Your account is no longer connected with your organisation.";
            return RedirectToAction(nameof(Profile));
        }

        /// <summary>Shown after signing out of a session that began at the provider: its own session may still be open.</summary>
        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoSignedOut()
        {
            var settings = await Sso.SettingsAsync();
            return settings.IsReady ? View(settings) : RedirectToAction(nameof(Login));
        }

        /// <summary>Ends the session at the provider too. A link of the page above, because a form may not lead to another site.</summary>
        [HttpGet, AllowAnonymous]
        public async Task<IActionResult> SsoSignOutThere()
        {
            if (User.Identity?.IsAuthenticated == true || !(await Sso.SettingsAsync()).IsReady || !await Sso.AnswersAsync(HttpContext.RequestAborted)) return RedirectToAction(nameof(Login));
            return SignOut(new AuthenticationProperties { RedirectUri = Url.Action(nameof(Login)) }, SsoService.Scheme);
        }
    }

    public class SsoConnectViewModel
    {
        public SsoPerson Person { get; init; } = null!;
        public SsoSettings Settings { get; init; } = null!;
        public string? SignedInAs { get; init; }
        public string ProposedRole { get; init; } = "Staff";
    }
}
