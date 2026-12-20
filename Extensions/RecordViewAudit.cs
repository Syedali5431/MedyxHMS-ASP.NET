using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

// Purpose: Notes in the audit log who opened which patient record, so the hospital can find out about curious looks
// and can tell after an incident whose information was seen.
namespace MedyxHMS.Extensions
{
    public class RecordViewAudit : IAsyncResultFilter
    {
        private static readonly HashSet<string> Pages = new(StringComparer.OrdinalIgnoreCase)
        {
            "Patient/Details", "OPD/Details", "IPD/Details", "Appointment/Details", "Prescription/Details", "Lab/ResultDetails", "Radiology/ResultDetails",
            "Billing/Details", "Emar/Chart", "Nursing/Patient", "Referral/Details"
        };

        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            await next();
            var route = context.RouteData.Values;
            var page = $"{route["controller"]}/{route["action"]}";
            if (context.Result is not ViewResult || !HttpMethods.IsGet(context.HttpContext.Request.Method) || route["area"] != null || !Pages.Contains(page) || route["id"] == null) return;
            try
            {
                await context.HttpContext.RequestServices.GetRequiredService<IAuditService>()
                    .LogActivityAsync(context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), "VIEW", page, route["id"]!.ToString());
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Opening {Page} could not be written to the audit log", page);
            }
        }
    }
}
