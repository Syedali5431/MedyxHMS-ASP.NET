// Purpose: What a person sees when something fails. Messages written by this application ("Bed 12 is taken.") are shown;
// technical messages of the database or the framework go to the log only, because they describe the inside of the system.
namespace MedyxHMS.Extensions
{
    public static class ExceptionText
    {
        public const string Generic = "Something went wrong and nothing was saved. Please try again; if it happens again, tell your administrator the time.";

        public static string ForUser(this Exception ex)
        {
            var here = typeof(ExceptionText).Assembly;
            var own = ex.GetType().Assembly == here
                || (ex is InvalidOperationException or ArgumentException or KeyNotFoundException or UnauthorizedAccessException or InvalidDataException
                    && ex.InnerException == null && ex.TargetSite?.DeclaringType?.Assembly == here);
            if (own) return ex.Message;
            for (var inner = ex; inner != null; inner = inner.InnerException)
            {
                if (inner is not Microsoft.Data.SqlClient.SqlException sql) continue;
                if (sql.Number is 2601 or 2627) return "There is already an entry with this number or name.";
                if (sql.Number == 547) return sql.Message.Contains("DELETE") ? "This entry is used by other records, so it cannot be deleted. Make it inactive instead." : "Something this entry refers to does not exist. Choose the values from the lists.";
                if (sql.Number is 2628 or 8152) return "One of the texts is too long.";
            }
            Serilog.Log.Error(ex, "A request failed; the person was shown a general message");
            return Generic;
        }
    }
}
