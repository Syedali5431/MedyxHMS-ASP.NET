using MedyxHMS.Services.Integration;

namespace MedyxHMS.Extensions
{
    /// <summary>
    /// Before a script of another site may send a token, the browser asks whether it is allowed. ASP.NET answers such a question
    /// before any controller sees it, so it is answered here. Only the sites of registered apps get a yes.
    /// </summary>
    public sealed class FhirPreflightMiddleware
    {
        private readonly RequestDelegate _next;
        public FhirPreflightMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context)
        {
            var headers = context.Request.Headers;
            if (!HttpMethods.IsOptions(context.Request.Method) || !context.Request.Path.StartsWithSegments("/fhir") || headers.Origin.Count == 0 || headers.AccessControlRequestMethod.Count == 0) { await _next(context); return; }
            var answer = context.Response;
            answer.StatusCode = StatusCodes.Status204NoContent;
            answer.Headers.Append("Vary", "Origin");
            var origin = headers.Origin.ToString();
            if (!context.RequestServices.GetRequiredService<IConfiguration>().GetValue("Fhir:Enabled", true) || !await context.RequestServices.GetRequiredService<SmartAccess>().IsOriginOfAppAsync(origin)) return;
            answer.Headers.AccessControlAllowOrigin = origin;
            answer.Headers.AccessControlAllowMethods = "GET, POST";
            answer.Headers.AccessControlAllowHeaders = "Authorization, Content-Type, Accept, If-None-Match";
            answer.Headers.AccessControlMaxAge = "600";
        }
    }
}
