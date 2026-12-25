using System.Net;

namespace MedyxHMS.Extensions
{
    /// <summary>
    /// The last answer when even the error page cannot be shown, for example because the database is away: the error page needs
    /// it for the menu, the licence and the hospital. This page needs nothing. Details go to the log only.
    /// </summary>
    public class PlainErrorPage
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<PlainErrorPage> _logger;

        public PlainErrorPage(RequestDelegate next, ILogger<PlainErrorPage> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogError(ex, "The error page could not be shown for request {Request}", context.TraceIdentifier);
                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                context.Response.Headers.RetryAfter = "30";
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers.XContentTypeOptions = "nosniff";
                context.Response.Headers.XFrameOptions = "SAMEORIGIN";
                context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'self'";
                if (context.Request.Path.StartsWithSegments("/api") || !context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
                {
                    await context.Response.WriteAsJsonAsync(new { error = "unavailable", message = "The system cannot be reached at the moment. Please try again in a minute.", number = context.TraceIdentifier });
                    return;
                }
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.WriteAsync("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Not available at the moment</title></head><body><main><h1>The system is not available at the moment</h1>"
                    + "<p>Please try again in a minute. What you were entering may not have been saved: check it before you enter it again.</p>"
                    + "<p>If it lasts longer, follow the hospital's procedure for working without the system and tell your administrator the time and this number: "
                    + WebUtility.HtmlEncode(context.TraceIdentifier) + "</p></main></body></html>");
            }
        }
    }
}
