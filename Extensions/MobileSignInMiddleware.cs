using MedyxHMS.Services.Mobile;

namespace MedyxHMS.Extensions
{
    /// <summary>
    /// Requests of the mobile app are signed in with their token only. The sign-in cookie of a browser does not count here, so another
    /// website cannot use it. Everything behind this point (hospital, two-step rule, licence, modules, roles) works as for a page.
    /// </summary>
    public class MobileSignInMiddleware
    {
        public const string Base = "/api/mobile";
        public const string SessionItem = "MobileSession";
        private readonly RequestDelegate _next;
        public MobileSignInMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, MobileAccess access)
        {
            if (!context.Request.Path.StartsWithSegments(Base)) { await _next(context); return; }
            context.Response.Headers.CacheControl = "no-store";
            if (!await access.IsEnabledAsync())
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsJsonAsync(new { error = "off", message = "The hospital has not switched on the mobile app." });
                return;
            }

            context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
            var header = context.Request.Headers.Authorization.ToString();
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) && await access.PersonOfAsync(header[7..].Trim()) is { } person)
            {
                context.User = person.Principal;
                context.Items[SessionItem] = person.Session;
            }
            // The website answers a missing right with another page. The app needs a status it can understand.
            context.Response.OnStarting(() =>
            {
                if (context.Response.StatusCode is < 300 or >= 400) return Task.CompletedTask;
                context.Response.Headers.Remove("Location");
                context.Response.StatusCode = context.User.Identity?.IsAuthenticated == true ? StatusCodes.Status403Forbidden : StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            });
            await _next(context);
        }
    }
}
