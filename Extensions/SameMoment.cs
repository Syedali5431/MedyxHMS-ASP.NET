using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

// Purpose: several people at the same moment. The pages look first ("is the bed free?") and save afterwards;
// without these three rules two people could both be told yes.
namespace MedyxHMS.Extensions
{
    /// <summary>Saving actions with the same name wait for each other, in the whole program and on every server that uses
    /// the database. Reading pages never wait.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class OneAtATimeAttribute : Attribute, IAsyncActionFilter
    {
        public const string Beds = "Beds", Ledger = "Ledger", Appointments = "Appointments", Stock = "Stock", Blood = "Blood", Ambulances = "Ambulances", Theatres = "Theatres", OrderSets = "OrderSets", Microbiology = "Microbiology";
        private const int WaitMilliseconds = 20000;
        private readonly string _name;
        public OneAtATimeAttribute(string name) => _name = name;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            if (!HttpMethods.IsPost(context.HttpContext.Request.Method) || !db.Database.IsSqlServer()) { await next(); return; }

            await using var connection = new SqlConnection(db.Database.GetConnectionString());
            await connection.OpenAsync();
            if (await LockAsync(connection, "sp_getapplock", ("@LockMode", "Exclusive"), ("@LockTimeout", WaitMilliseconds)) < 0)
            {
                context.Result = RefusedInput.Answer(context, "Many people are saving at this moment. Nothing was saved. Try again.", StatusCodes.Status503ServiceUnavailable);
                return;
            }
            try { await next(); }
            finally { await LockAsync(connection, "sp_releaseapplock"); }
        }

        private async Task<int> LockAsync(SqlConnection connection, string procedure, params (string Name, object Value)[] more)
        {
            await using var command = new SqlCommand(procedure, connection) { CommandType = CommandType.StoredProcedure, CommandTimeout = WaitMilliseconds / 1000 + 10 };
            command.Parameters.AddWithValue("@Resource", "MedyxHMS." + _name);
            command.Parameters.AddWithValue("@LockOwner", "Session");
            foreach (var (name, value) in more) command.Parameters.AddWithValue(name, value);
            var result = command.Parameters.Add("@result", SqlDbType.Int);
            result.Direction = ParameterDirection.ReturnValue;
            await command.ExecuteNonQueryAsync();
            return (int)result.Value;
        }
    }

    /// <summary>The very same form of the very same page arrives again (double click, slow network, browser asks to send again):
    /// it is not saved a second time, the person is led to the result of the first one. A form that was changed, or a page that
    /// was opened again, counts as new.</summary>
    public sealed class SendOnce : IAsyncActionFilter
    {
        private static readonly TimeSpan Remember = TimeSpan.FromSeconds(10);
        private static readonly ConcurrentDictionary<string, TaskCompletionSource<string?>> Sent = new();

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var key = await KeyAsync(context.HttpContext);
            if (key == null) { await next(); return; }

            var mine = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var first = Sent.GetOrAdd(key, mine);
            if (first != mine)
            {
                var answer = await first.Task;
                if (answer != null) { context.Result = new RedirectResult(answer); return; }
                await next(); // the first one was not saved
                return;
            }
            string? led = null;
            try
            {
                var done = await next();
                if (done.Exception == null || done.ExceptionHandled) led = Target(done);
            }
            finally
            {
                mine.SetResult(led);
                if (led == null) Sent.TryRemove(key, out _);
                else _ = Task.Delay(Remember).ContinueWith(_ => Sent.TryRemove(key, out TaskCompletionSource<string?>? _), TaskScheduler.Default);
            }
        }

        /// <summary>Who, where and what was sent. The token of the page is part of it. Null: not a form of a page.</summary>
        private static async Task<string?> KeyAsync(HttpContext http)
        {
            if (!HttpMethods.IsPost(http.Request.Method) || !http.Request.HasFormContentType) return null;
            var form = await http.Request.ReadFormAsync();
            if (!form.ContainsKey("__RequestVerificationToken")) return null;
            var text = new StringBuilder(http.User.Identity?.Name).Append('\n').Append(http.Request.Path).Append(http.Request.QueryString);
            foreach (var field in form) text.Append('\n').Append(field.Key).Append('=').Append(field.Value.Count).Append(':').Append(field.Value);
            foreach (var file in form.Files) text.Append('\n').Append(file.Name).Append(file.FileName).Append(file.Length);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
        }

        private static string? Target(ActionExecutedContext done)
        {
            var url = done.HttpContext.RequestServices.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(done);
            return done.Result switch
            {
                RedirectToActionResult r => url.Action(r.ActionName, r.ControllerName, r.RouteValues, null, null, r.Fragment),
                RedirectResult r => r.Url,
                LocalRedirectResult r => r.Url,
                _ => null
            };
        }
    }

    /// <summary>For the two actions of an edit page. The page carries a fingerprint of the record as it was opened. When the
    /// record is different on saving, somebody else changed it in the meantime, and nothing is overwritten.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class OpenedVersionAttribute : Attribute, IAsyncActionFilter
    {
        public const string Field = "__opened";
        private readonly Type _record;
        /// <summary>The form field with the number of the record, when it is not in the address.</summary>
        public string IdField { get; set; } = "Id";
        public OpenedVersionAttribute(Type record) => _record = record;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var request = context.HttpContext.Request;
            var saving = HttpMethods.IsPost(request.Method) && request.HasFormContentType;
            var id = context.RouteData.Values["id"]?.ToString() ?? (saving ? request.Form[IdField].ToString() : request.Query["id"].ToString());
            var now = await VersionAsync(context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>(), id);
            var opened = saving ? request.Form[Field].ToString() : now;
            if (saving && !string.IsNullOrEmpty(opened) && now != null && opened != now)
            {
                context.Result = RefusedInput.Answer(context, "Another person changed this record in the meantime. Nothing was saved, so their change is not lost. Open the record again and make your change once more.", StatusCodes.Status409Conflict);
                return;
            }
            // Shown again after a mistake in the form, the page keeps the version it was opened with.
            if (!string.IsNullOrEmpty(opened)) context.HttpContext.Items[Field] = opened;
            await next();
        }

        private async Task<string?> VersionAsync(ApplicationDbContext db, string? id)
        {
            var type = db.Model.FindEntityType(_record);
            if (string.IsNullOrEmpty(id) || type?.FindPrimaryKey()?.Properties is not [var keyProperty]) return null;
            object key;
            try { key = Convert.ChangeType(id, keyProperty.ClrType, CultureInfo.InvariantCulture); }
            catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException) { return null; }
            var record = await db.FindAsync(_record, key);
            if (record == null) return null;
            var entry = db.Entry(record);
            var text = string.Join('\n', type.GetProperties().Select(p => p.Name + "=" + Convert.ToString(entry.Property(p.Name).CurrentValue is DateTime d ? d.Ticks : entry.Property(p.Name).CurrentValue, CultureInfo.InvariantCulture)));
            // The page reads the record itself; a tracked copy would be in its way.
            entry.State = EntityState.Detached;
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 16);
        }
    }

    /// <summary>Puts the version of the record into the form that saves it.</summary>
    [HtmlTargetElement("form")]
    public class OpenedVersionFormTagHelper : TagHelper
    {
        [ViewContext, HtmlAttributeNotBound] public ViewContext ViewContext { get; set; } = null!;
        public override int Order => 1000;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (ViewContext.HttpContext.Items[OpenedVersionAttribute.Field] is not string version) return;
            if (!string.Equals(output.Attributes["method"]?.Value?.ToString(), "post", StringComparison.OrdinalIgnoreCase)) return;
            var target = output.Attributes["action"]?.Value?.ToString()?.Split('?')[0];
            var page = "/" + ViewContext.RouteData.Values["controller"] + "/" + ViewContext.RouteData.Values["action"];
            if (!string.IsNullOrEmpty(target) && !target.StartsWith(page, StringComparison.OrdinalIgnoreCase)) return;
            output.PostContent.AppendHtml($"<input type=\"hidden\" name=\"{OpenedVersionAttribute.Field}\" value=\"{version}\" />");
        }
    }
}
