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
            if (RefusedInput.Reason(ex) is { } reason) return reason;
            Serilog.Log.Error(ex, "A request failed; the person was shown a general message");
            return Generic;
        }
    }
}
