using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Security.Claims;

namespace MedyxHMS.Extensions
{
    /// <summary>Writes an audit entry for every saving action that did not write one itself: who, which action and which records.
    /// Only the kind and number of the records are kept, never their content.</summary>
    public class SaveAudit : IAsyncActionFilter
    {
        // Records without meaning for an audit: they change by themselves or belong to the person alone.
        private static readonly HashSet<Type> Ignored = new() { typeof(AuditLog), typeof(SystemNotification), typeof(UserSession), typeof(ChatSession), typeof(ChatMessage), typeof(ChatbotEventLog), typeof(UserThemePreference) };

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            var person = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!HttpMethods.IsPost(http.Request.Method) || person == null) { await next(); return; }

            var db = http.RequestServices.GetRequiredService<ApplicationDbContext>();
            var changes = new Changes();
            db.SavingChanges += changes.Before;
            db.SavedChanges += changes.After;
            db.SaveChangesFailed += changes.Failed;
            try { await next(); }
            finally
            {
                db.SavingChanges -= changes.Before;
                db.SavedChanges -= changes.After;
                db.SaveChangesFailed -= changes.Failed;
            }
            if (changes.Audited || changes.Saved.Count == 0) return;

            var route = context.RouteData.Values;
            var action = $"{route["controller"]}/{route["action"]}";
            try
            {
                using var scope = http.RequestServices.CreateScope(); // what the action left unsaved must not be saved here
                var (kind, id, _) = changes.Saved[0];
                await scope.ServiceProvider.GetRequiredService<IAuditService>().LogActivityAsync(person, "SAVE", kind, id, null,
                    $"{action}: {string.Join(", ", changes.Saved.Distinct().Take(20).Select(s => $"{s.Kind} {s.Id} {s.State}"))}");
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Saving with {Action} could not be written to the audit log", action);
            }
        }

        private sealed class Changes
        {
            private List<(EntityEntry Entry, string State)> _pending = new();
            public List<(string Kind, string Id, string State)> Saved { get; } = new();
            public bool Audited { get; private set; }

            public void Before(object? sender, SavingChangesEventArgs e)
            {
                var entries = ((DbContext)sender!).ChangeTracker.Entries().Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
                Audited |= entries.Any(x => x.Entity is AuditLog);
                _pending = entries.Where(x => !Ignored.Contains(x.Metadata.ClrType)).Select(x => (x, x.State.ToString().ToLowerInvariant())).ToList();
            }

            // The number of a new record is known only after it was saved.
            public void After(object? sender, SavedChangesEventArgs e)
            {
                foreach (var (entry, state) in _pending)
                    Saved.Add((entry.Metadata.ClrType.Name, string.Join("/", entry.Metadata.FindPrimaryKey()?.Properties.Select(p => entry.Property(p.Name).CurrentValue) ?? Array.Empty<object?>()), state));
                _pending.Clear();
            }

            public void Failed(object? sender, SaveChangesFailedEventArgs e) => _pending.Clear();
        }
    }
}
