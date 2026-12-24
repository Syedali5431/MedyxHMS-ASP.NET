using System.Net;
using System.Reflection;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Privacy;
using MedyxHMS.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Closed pages, passwords, stored secrets, test accounts over the internet, website text and notices.</summary>
public class SecurityRulesTests
{
    // Everything here is meant for visitors without an account. A new public page must be added on purpose.
    // FhirController has its own sign-in for programs (tests/browser/fhir.js checks that nothing opens without a token).
    private static readonly string[] PublicControllers = { "AppController", "HomeController", "SiteController", "FhirController" };
    private static readonly string[] PublicActions =
    {
        "AccountController.Login", "AccountController.ValidateCredentials", "AccountController.ConfirmEmail", "AccountController.CheckRoles", "AccountController.SelectRole", "AccountController.AccessDenied", "AccountController.ForgotPassword",
        "AccountController.ResetPassword", "AccountController.Register", "AccountController.VerifyMFA", "AccountController.ForceChangePassword", "AccountController.ForgotPasswordConfirmation",
        "BillingController.GatewayReturn", "BillingController.GatewayCallback", "ChatbotController.Index", "ChatbotController.Ask", "ChatbotController.AskJson", "ChatbotController.State",
        "AccountController.SsoStart", "AccountController.SsoDone", "AccountController.SsoFailed", "AccountController.SsoConnect", "AccountController.SsoConnectWithPassword", "AccountController.SsoRequest", "AccountController.SsoSignedOut", "AccountController.SsoSignOutThere",
        "MobileController.SignIn", "MobileController.Refresh",
        "LanguageController.Choose",
        "SystemManagementController.ThemeStylesheet"
    };

    [Fact]
    public void Every_page_needs_a_sign_in_unless_it_is_listed_as_public()
    {
        var open = new List<string>();
        foreach (var controller in typeof(MedyxHMS.Data.ApplicationDbContext).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract))
        {
            if (PublicControllers.Contains(controller.Name)) continue;
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() == null))
                if (action.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any() || controller.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any())
                    open.Add($"{controller.Name}.{action.Name}");
        }
        Assert.Empty(open.Distinct().Except(PublicActions));
    }

    [Theory]
    [InlineData("aaaaaaaaaaaaaa")]
    [InlineData("password12345")]
    public void Weak_passwords_are_refused(string password) => Assert.NotNull(PasswordRules.Weakness(password));

    [Fact]
    public void A_password_must_not_hold_the_own_name_and_a_long_one_is_fine()
    {
        Assert.NotNull(PasswordRules.Weakness("Ferguson-House-71", "ferguson"));
        Assert.Null(PasswordRules.Weakness("quiet-Harbour-91-kettle", "ferguson"));
        Assert.False(PasswordRules.IsPublished("quiet-Harbour-91-kettle"));
    }

    [Fact]
    public void Stored_secrets_are_encrypted_and_read_back()
    {
        SecretProtector.Initialize(new EphemeralDataProtectionProvider());
        var stored = SecretProtector.Protect("synthetic-secret")!;
        Assert.DoesNotContain("synthetic", stored);
        Assert.Equal("synthetic-secret", SecretProtector.Unprotect(stored));
        Assert.Equal(stored, SecretProtector.Protect(stored));
        Assert.Equal("plain from before", SecretProtector.Unprotect("plain from before"));
        Assert.True(SecretProtector.IsSecretSetting("Payment:Stripe:SecretKey"));
        Assert.False(SecretProtector.IsSecretSetting("Payment:Stripe:PublishableKey"));
        SecretProtector.Initialize(new EphemeralDataProtectionProvider());
        Assert.Equal("", SecretProtector.Unprotect(stored)); // keys lost: not set, no crash
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("192.168.4.20", true)]
    [InlineData("::ffff:10.1.2.3", true)]
    [InlineData("172.20.0.4", true)]
    [InlineData("172.40.0.4", false)]
    [InlineData("203.0.113.9", false)]
    [InlineData("2001:db8::1", false)]
    public void The_hospital_network_is_told_from_the_internet(string address, bool local) => Assert.Equal(local, SignInGuard.IsLocalNetwork(IPAddress.Parse(address)));

    [Fact]
    public void An_unknown_address_counts_as_internet() => Assert.False(SignInGuard.IsLocalNetwork(null));

    [Fact]
    public void Website_text_keeps_its_formatting_but_no_scripts()
    {
        var clean = SafeHtmlExtensions.Clean("<h2 class=\"x\">Hours</h2><script>bad()</script><img src=x onerror=bad()><a href=\"javascript:bad()\">a</a><a href=\"tel:+61\">b</a>");
        Assert.Contains("<h2 class=\"x\">Hours</h2>", clean);
        Assert.Contains("tel:+61", clean);
        Assert.DoesNotContain("bad()", clean);
    }

    [Fact]
    public void Patients_are_told_only_what_they_want_to_know()
    {
        Assert.True(PatientDataService.Wants(null, "AppointmentReminder"));
        var none = new PatientPreference { AppointmentReminders = false, TestResultNotifications = false, BillNotifications = false };
        Assert.False(PatientDataService.Wants(none, "AppointmentReminder"));
        Assert.True(PatientDataService.Wants(none, "Privacy"));
    }

    private sealed class TooLargeStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new Microsoft.AspNetCore.Http.BadHttpRequestException("Request body too large.", 413);
    }

    [Fact]
    public async Task ARequestThatIsTooLarge_IsRefused_WithoutAnError()
    {
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Request.ContentType = "application/json";
        context.Request.Body = new TooLargeStream();
        var reached = false;
        var check = new MedyxHMS.Extensions.InputValidationMiddleware(_ => { reached = true; return Task.CompletedTask; },
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MedyxHMS.Extensions.InputValidationMiddleware>.Instance);
        await check.InvokeAsync(context);
        Assert.Equal(413, context.Response.StatusCode);
        Assert.False(reached);
    }
}
