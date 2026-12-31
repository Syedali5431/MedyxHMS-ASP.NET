using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>The real list of pages and actions, read from the program. MEDYX_INVENTORY=file writes it for the page and role tests.</summary>
public class PageInventoryTests
{
    public sealed record Entry(string Area, string Controller, string Action, string Route, string Method, bool Anonymous, bool SignedIn, string[][] Roles, string[] Parameters, string[] Fields);

    // The fields a form can send for the parameters, "name:kind", for the test with odd values (tests/browser/odd-values.js).
    private static IEnumerable<string> FieldsOf(Type type, string prefix, int depth)
    {
        var plain = Nullable.GetUnderlyingType(type) ?? type;
        if (plain == typeof(string)) yield return prefix + ":text";
        else if (plain == typeof(bool)) yield return prefix + ":bool";
        else if (plain == typeof(DateTime) || plain == typeof(DateOnly)) yield return prefix + ":date";
        else if (plain == typeof(TimeSpan) || plain == typeof(TimeOnly)) yield return prefix + ":time";
        else if (plain.IsEnum || plain == typeof(int) || plain == typeof(long)) yield return prefix + ":whole";
        else if (plain == typeof(decimal) || plain == typeof(double)) yield return prefix + ":number";
        else if (typeof(Microsoft.AspNetCore.Http.IFormFile).IsAssignableFrom(plain)) yield return prefix + ":file";
        else if (plain.IsGenericType && plain != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(plain))
        {
            if (plain.GetGenericArguments().Length == 1)
                foreach (var f in FieldsOf(plain.GetGenericArguments()[0], prefix + "[0]", depth + 1)) yield return f;
        }
        else if (depth < 3 && plain.IsClass && plain.Assembly == typeof(MedyxHMS.Data.ApplicationDbContext).Assembly)
            foreach (var p in plain.GetProperties().Where(p => p.CanWrite))
                foreach (var f in FieldsOf(p.PropertyType, prefix == "" ? p.Name : prefix + "." + p.Name, depth + 1)) yield return f;
    }

    public static List<Entry> Read()
    {
        var list = new List<Entry>();
        foreach (var type in typeof(MedyxHMS.Data.ApplicationDbContext).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t.IsPublic && t.GetCustomAttribute<NonControllerAttribute>() == null))
        {
            var area = type.GetCustomAttribute<AreaAttribute>()?.RouteValue ?? "";
            var name = type.Name[..^"Controller".Length];
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() == null && m.DeclaringType != typeof(object) && typeof(ControllerBase).IsAssignableFrom(m.DeclaringType) && m.DeclaringType!.Assembly == type.Assembly && m.GetBaseDefinition().DeclaringType!.Assembly == type.Assembly))
            {
                var verbs = m.GetCustomAttributes<HttpMethodAttribute>(true).SelectMany(a => a.HttpMethods).Distinct().ToList();
                if (verbs.Count == 0) verbs.Add("GET");
                var action = m.GetCustomAttribute<ActionNameAttribute>()?.Name ?? m.Name;
                var template = m.GetCustomAttributes(true).OfType<IRouteTemplateProvider>().Select(r => r.Template).FirstOrDefault(t => t != null);
                var prefix = type.GetCustomAttributes(true).OfType<IRouteTemplateProvider>().Select(r => r.Template).FirstOrDefault(t => t != null);
                var route = template != null && template.StartsWith('/') ? template : template != null || prefix != null ? "/" + string.Join('/', new[] { prefix, template }.Where(x => !string.IsNullOrEmpty(x))) : (area == "" ? "" : "/" + area) + "/" + name + "/" + action;
                route = route.Replace("[controller]", name).Replace("[action]", action).Replace("[area]", area).Replace("~/", "/");
                var auth = type.GetCustomAttributes<AuthorizeAttribute>(true).Concat(m.GetCustomAttributes<AuthorizeAttribute>(true)).ToList();
                var anonymous = m.GetCustomAttribute<AllowAnonymousAttribute>(true) != null || type.GetCustomAttribute<AllowAnonymousAttribute>(true) != null;
                var parameters = m.GetParameters().Where(p => p.GetCustomAttribute<FromServicesAttribute>() == null && p.ParameterType != typeof(CancellationToken)).Select(p => p.Name + (p.HasDefaultValue || Nullable.GetUnderlyingType(p.ParameterType) != null || !p.ParameterType.IsValueType ? "?" : "")).ToArray();
                var fields = m.GetParameters().Where(p => p.GetCustomAttribute<FromServicesAttribute>() == null && p.ParameterType != typeof(CancellationToken))
                    .SelectMany(p => FieldsOf(p.ParameterType, p.ParameterType.Assembly == type.Assembly && p.ParameterType.IsClass ? "" : p.Name!, 0)).Distinct().ToArray();
                foreach (var verb in verbs)
                    list.Add(new Entry(area, name, m.Name, route, verb, anonymous, auth.Count > 0, auth.Where(a => !string.IsNullOrEmpty(a.Roles)).Select(a => a.Roles!.Split(',', StringSplitOptions.TrimEntries)).ToArray(), parameters!, fields));
            }
        }
        return list.OrderBy(e => e.Area).ThenBy(e => e.Controller).ThenBy(e => e.Action).ThenBy(e => e.Method).ToList();
    }

    // Open on purpose: each of these protects itself (website, sign-in, confirmations of providers, programs with their own key).
    [Fact]
    public void EveryPageAsksForASignInUnlessItIsMeantToBeOpen()
    {
        var open = Read().Where(e => e.Anonymous || !e.SignedIn).Select(e => (e.Area == "" ? "" : e.Area + "/") + e.Controller + "." + e.Action).Distinct().OrderBy(x => x).ToList();
        if (Environment.GetEnvironmentVariable("MEDYX_INVENTORY") is { Length: > 0 } file) File.WriteAllText(file, JsonSerializer.Serialize(Read(), new JsonSerializerOptions { WriteIndented = true }));
        Assert.True(open.All(Expected.Contains), "Open without a sign-in: " + string.Join(", ", open.Except(Expected)));
    }

    private static readonly string[] Expected =
    {
        "Account.AccessDenied", "Account.ForceChangePassword", "Account.Login", "Account.Logout", "Account.Register", "Account.ValidateCredentials",
        "Account.SsoConnect", "Account.SsoConnectWithPassword", "Account.SsoDone", "Account.SsoFailed", "Account.SsoRequest", "Account.SsoSignedOut",
        "Account.SsoSignOutThere", "Account.SsoStart", "Language.Choose", "Mobile.Refresh", "Mobile.SignIn", "Account.VerifyMFA", "App.Config", "App.Index", "Billing.GatewayCallback", "Billing.GatewayReturn", "Chatbot.AskJson", "Chatbot.Index",
        "Chatbot.State", "Fhir.Change", "Fhir.Metadata", "Fhir.Read", "Fhir.Search", "Fhir.SmartConfiguration", "Fhir.Token", "Home.Error", "Home.HttpStatus",
        "Home.Index", "Home.Privacy", "Home.Terms", "PatientPortal/Account.AccessDenied", "PatientPortal/Account.ConfirmEmail", "PatientPortal/Account.ForgotPassword",
        "PatientPortal/Account.Login", "PatientPortal/Account.Register", "PatientPortal/Account.ResetPassword", "Site.BookAppointment",
        "Site.BookingConfirmation", "Site.Careers", "Site.ContactUs", "Site.Doctors", "Site.GetAvailableSlots", "Site.Index", "Site.Location",
        "Site.NoticeDetail", "Site.Notices", "Site.Page", "SystemManagement.ThemeStylesheet"
    };
}
