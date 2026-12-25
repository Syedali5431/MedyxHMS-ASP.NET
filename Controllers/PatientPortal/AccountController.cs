using MedyxHMS.Data;
using MedyxHMS.DTOs;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Purpose: Contains application code for AccountController and its related runtime behavior.
namespace MedyxHMS.Controllers.PatientPortal
{
    [Area("PatientPortal")]
    [Route("PatientPortal/[controller]/[action]")]
    public class AccountController : Controller
    {
        private readonly IPatientPortalService _patientPortalService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IEmailNotificationProvider _emailProvider;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            IPatientPortalService patientPortalService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            IEmailNotificationProvider emailProvider,
            ILogger<AccountController> logger)
        {
            _patientPortalService = patientPortalService;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _emailProvider = emailProvider;
            _logger = logger;
        }

        // GET: /PatientPortal/Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl ?? Url.Content("~/PatientPortal/Dashboard");
            return View("~/Views/Account/Login.cshtml", new LoginViewModel());
        }

        // POST: /PatientPortal/Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel viewModel, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl ?? Url.Content("~/PatientPortal/Dashboard");

            if (ModelState.IsValid)
            {
                // Same lookup order as the staff login page, which this view shares
                // ("Email, Username, or Employee ID").
                var user = await _userManager.FindByEmailAsync(viewModel.Email)
                    ?? await _userManager.FindByNameAsync(viewModel.Email)
                    ?? await _userManager.Users.FirstOrDefaultAsync(u => u.EmployeeId == viewModel.Email);

                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "Invalid email or password");
                    return View("~/Views/Account/Login.cshtml", viewModel);
                }

                // Checks the password and the lock-out without signing in.
                var result = await _signInManager.CheckPasswordSignInAsync(user, viewModel.Password, lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    if (!user.IsActive)
                    {
                        ModelState.AddModelError(string.Empty, "Your account is inactive. Please contact Admin or SuperAdmin.");
                        return View("~/Views/Account/Login.cshtml", viewModel);
                    }

                    var roles = await _userManager.GetRolesAsync(user);
                    bool isPatient = roles.Contains("Patient", StringComparer.OrdinalIgnoreCase);

                    if (!isPatient)
                    {
                        // Non-patient users must not be sent to the PatientPortal.
                        // Route them to their appropriate staff dashboard via the main account controller.
                        ModelState.AddModelError(string.Empty, "This portal is for patients only. Please use the main login page.");
                        return View("~/Views/Account/Login.cshtml", viewModel);
                    }

                    // The same steps as on the staff page: new password, two-step code, session register.
                    viewModel.SelectedRole = "Patient";
                    var guard = HttpContext.RequestServices.GetRequiredService<MedyxHMS.Services.Security.SignInGuard>();
                    var step = await MedyxHMS.Controllers.AccountController.NextStepAsync(this, user, viewModel, returnUrl, guard);
                    if (step.Error != null)
                    {
                        ModelState.AddModelError(string.Empty, step.Error);
                        return View("~/Views/Account/Login.cshtml", viewModel);
                    }
                    if (step.Action != null) return LocalRedirect("/Account/" + step.Action);

                    var register = HttpContext.RequestServices.GetRequiredService<IConcurrentSessionService>();
                    await register.TryRegisterLoginAsync(user.Id, "Patient", HttpContext.Session.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
                    HttpContext.Session.SetString("ActiveRole", "Patient");
                    await _signInManager.SignInAsync(user, viewModel.RememberMe);
                    await _context.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastLoginDate, DateTime.Now));
                    await HttpContext.RequestServices.GetRequiredService<IAuditService>().LogActivityAsync(user.Id, "LOGIN_SUCCESS", "User", user.Id);

                    // Patient portal should only redirect to patient-portal-local paths.
                    if (!string.IsNullOrWhiteSpace(returnUrl)
                        && Url.IsLocalUrl(returnUrl)
                        && returnUrl.StartsWith("/PatientPortal", StringComparison.OrdinalIgnoreCase))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    return LocalRedirect(Url.Content("~/PatientPortal/Dashboard"));
                }

                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Your account is locked. Please try again later.");
                    return View("~/Views/Account/Login.cshtml", viewModel);
                }

                ModelState.AddModelError(string.Empty, "Invalid email or password");
            }

            return View("~/Views/Account/Login.cshtml", viewModel);
        }

        // GET: /PatientPortal/Account/Register
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View("~/Areas/PatientPortal/Views/Account/Register.cshtml", new PatientPortalRegisterViewModel());
        }

        // POST: /PatientPortal/Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(PatientPortalRegisterViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var normalizedUserName = _userManager.NormalizeName(viewModel.Register.UserName);
                if (!string.IsNullOrWhiteSpace(normalizedUserName) &&
                    await _userManager.Users.AnyAsync(u => u.NormalizedUserName == normalizedUserName))
                {
                    ModelState.AddModelError("Register.UserName", "User name is already in use");
                    return View("~/Areas/PatientPortal/Views/Account/Register.cshtml", viewModel);
                }

                try
                {
                    // Generate Patient ID
                    var patientIdPrefix = "PAT";
                    var timestamp = DateTime.Now.Ticks.ToString().Substring(DateTime.Now.Ticks.ToString().Length - 6);
                    var patientId = patientIdPrefix + timestamp;

                    // Create patient object
                    var patient = new Patient
                    {
                        PatientId = patientId,
                        FirstName = viewModel.Register.FirstName,
                        LastName = viewModel.Register.LastName,
                        Email = viewModel.Register.Email,
                        Phone = viewModel.Register.Phone,
                        DateOfBirth = viewModel.Register.DateOfBirth,
                        Gender = viewModel.Register.Gender,
                        User = new ApplicationUser
                        {
                            UserName = viewModel.Register.UserName,
                            Email = viewModel.Register.Email,
                            PhoneNumber = viewModel.Register.Phone
                        }
                    };

                    // Register patient
                    var registeredPatient = await _patientPortalService.RegisterPatientAsync(
                        patient,
                        viewModel.Register.Password);

                    if (registeredPatient != null)
                    {
                        // Create approval request instead of signing in immediately
                        var existingRequest = await _context.AccountApprovalRequests
                            .AnyAsync(r => r.RequestedUserId == registeredPatient.UserId);

                        if (!existingRequest && registeredPatient.UserId != null)
                        {
                            // Ensure account is inactive until approved
                            var appUser = await _userManager.FindByIdAsync(registeredPatient.UserId);
                            if (appUser != null)
                            {
                                appUser.IsActive = false;
                                await _userManager.UpdateAsync(appUser);
                            }

                            _context.AccountApprovalRequests.Add(new MedyxHMS.Models.AccountApprovalRequest
                            {
                                RequestedUserId = registeredPatient.UserId,
                                RequestedRole = "Patient",
                                Status = "Pending",
                                RequestedAtUtc = DateTime.UtcNow,
                                Notes = "Patient self-registration awaiting Admin/SuperAdmin approval."
                            });
                            await _context.SaveChangesAsync();
                        }

                        TempData["SuccessMessage"] = "Registration submitted successfully. Your account will be activated after Admin or SuperAdmin approval. You will receive a notification once approved.";
                        return RedirectToAction("Login");
                    }

                    ModelState.AddModelError(string.Empty, "Patient registration failed");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Registration error: " + ex.ForUser());
                }
            }

            return View("~/Areas/PatientPortal/Views/Account/Register.cshtml", viewModel);
        }

        // POST: /PatientPortal/Account/Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.RequestServices.GetRequiredService<IConcurrentSessionService>().EndSessionAsync(HttpContext.Session.Id);
            await _signInManager.SignOutAsync();
            TempData["SuccessMessage"] = "You have been logged out successfully";
            return RedirectToAction("Login");
        }

        // GET: /PatientPortal/Account/ForgotPassword
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View(new PatientPortalForgotPasswordViewModel());
        }

        // POST: /PatientPortal/Account/ForgotPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(PatientPortalForgotPasswordViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(viewModel.Email);
                if (user != null && user.IsActive)
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var resetUrl = Url.Action("ResetPassword", "Account",
                        new { area = "PatientPortal", token, email = user.Email },
                        protocol: Request.Scheme);

                    try
                    {
                        await _emailProvider.SendAsync(
                            user.Email!,
                            "Reset your Medyx Patient Portal password",
                            $"Hello {user.FirstName},\n\nUse the link below to reset your patient portal password:\n{resetUrl}\n\n" +
                            "If you did not request this, you can ignore this e-mail.");
                    }
                    catch (Exception ex)
                    {
                        // Do not reveal delivery problems (or whether the account exists) to the visitor.
                        _logger.LogError(ex, "Failed to send patient portal password reset e-mail");
                    }
                }

                // Same message whether or not the account exists, for security.
                TempData["SuccessMessage"] = "If an account exists with this email, a password reset link has been sent.";

                return RedirectToAction("Login");
            }

            return View(viewModel);
        }

        // GET: /PatientPortal/Account/ResetPassword
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? token = null, string? email = null)
        {
            if (token == null || email == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid password reset request");
            }

            var viewModel = new PatientPortalResetPasswordViewModel
            {
                Token = token,
                Email = email
            };

            return View(viewModel);
        }

        // POST: /PatientPortal/Account/ResetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(PatientPortalResetPasswordViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(viewModel);
            }

            var user = await _userManager.FindByEmailAsync(viewModel.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, WrongLink);
                return View(viewModel);
            }

            var result = await _userManager.ResetPasswordAsync(user, viewModel.Token, viewModel.NewPassword);
            if (result.Succeeded)
            {
                await HttpContext.RequestServices.GetRequiredService<IAuditService>().LogActivityAsync(user.Id, "PASSWORD_RESET", "User", user.Id, null, "By link from e-mail");
                TempData["SuccessMessage"] = "Your password has been reset successfully. Please log in.";
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
            {
                // The same words as for an address without an account: nobody learns here who is a patient.
                ModelState.AddModelError(string.Empty, error.Code == nameof(IdentityErrorDescriber.InvalidToken) ? WrongLink : error.Description);
            }

            return View(viewModel);
        }

        private const string WrongLink = "This link is not valid or has expired. Ask for a new one.";

        // GET: /PatientPortal/Account/ConfirmEmail
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (userId == null || token == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "User not found");
                return View();
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);
            var viewModel = new PatientPortalEmailConfirmationViewModel
            {
                Email = user.Email ?? string.Empty,
                IsConfirmed = result.Succeeded,
                Message = result.Succeeded ? "Email confirmed successfully" : "Email confirmation failed"
            };

            return View(viewModel);
        }

        // GET: /PatientPortal/Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
