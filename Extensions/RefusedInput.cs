using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;

namespace MedyxHMS.Extensions
{
    /// <summary>The database refused what somebody typed (too long, twice, out of range) and the page did not catch it itself:
    /// say so and lead back to the form, where the browser still has the entries. Real faults go on to the error page.</summary>
    public class RefusedInput : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (!HttpMethods.IsPost(context.HttpContext.Request.Method) || context.ExceptionHandled) return;
            var reason = Reason(context.Exception);
            if (reason == null) return;
            Serilog.Log.Warning("{Action} refused the input: {Reason}", context.ActionDescriptor.DisplayName, reason);
            context.Result = Answer(context, reason, StatusCodes.Status400BadRequest);
            context.ExceptionHandled = true;
        }

        /// <summary>A page with the reason and the way back, or a short answer for programs.</summary>
        public static IActionResult Answer(FilterContext context, string reason, int status)
        {
            var typed = context.HttpContext.Request.GetTypedHeaders().Accept;
            var page = typed == null || typed.Count == 0 || typed.Any(a => a.MediaType.Value is "text/html" or "*/*");
            return page && !context.HttpContext.Request.Path.StartsWithSegments("/api")
                ? new ViewResult
                {
                    ViewName = "~/Views/Shared/RefusedInput.cshtml",
                    StatusCode = status,
                    ViewData = new ViewDataDictionary<string>(context.HttpContext.RequestServices.GetRequiredService<IModelMetadataProvider>(), new ModelStateDictionary()) { Model = reason }
                }
                : new ObjectResult(new { error = reason, message = reason }) { StatusCode = status };
        }

        /// <summary>The reason in plain words, or null when the cause is not the input.</summary>
        public static string? Reason(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
            {
                if (ex is OverflowException) return "One of the numbers is too large.";
                if (ex is SqlException sql && Reason(sql.Number, sql.Message) is { } reason) return reason;
            }
            return null;
        }

        public static string? Reason(int number, string message) => number switch
        {
            2601 or 2627 => "There is already an entry with this number or name.",
            547 => message.Contains("DELETE") ? "This entry is used by other records, so it cannot be deleted. Make it inactive instead." : "Something this entry refers to does not exist. Choose the values from the lists.",
            2628 or 8152 => "One of the texts is too long.",
            8115 or 220 => "One of the numbers is too large.",
            544 => "A new entry gets its number from the program. Open the page again and repeat the entry.",
            241 or 242 => "One of the dates is not possible.",
            _ => null
        };
    }
}
