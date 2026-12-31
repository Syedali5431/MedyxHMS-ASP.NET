using Microsoft.AspNetCore.Html;
using System.Net;

// Purpose: Small display helpers shared by the clinical pages.
namespace MedyxHMS.Extensions
{
    public static class ClinicalUi
    {
        /// <summary>A status badge. Colour is never the only signal: the text is always shown.</summary>
        public static IHtmlContent Badge(string? text)
        {
            var css = text switch
            {
                "Critical" or "Failed" or "Severe" or "Refuted" or "STAT" or "Overdue" or "Late" or "Rejected" or "Missed" or "Refused" or "Hospital acquired" => "bg-danger",
                "Warning" or "Unverified" or "Imported" or "Urgent" or "Moderate" or "Due" or "Awaiting authorisation" or "Awaiting approval" or "Awaiting review" or "Awaiting triage" or "Waiting" or "Withheld" or "Pending" or "Submitted" or "Under investigation" or "Under review" => "bg-warning text-dark",
                "Active" or "Processed" or "Verified" or "Completed" or "Given" or "Done" or "Authorised" or "Acknowledged" or "Approved" or "Settled" or "In control" or "Discharged" or "Goal met" or "Counted" or "Available" => "bg-success",
                "In progress" or "In Progress" or "In treatment" or "Observation" or "Admitted" or "Ordered" or "Open" or "Scheduled" or "Reserved" => "bg-primary",
                _ => "bg-secondary"
            };
            return new HtmlString($"<span class=\"badge {css}\">{WebUtility.HtmlEncode(text)}</span>");
        }

        /// <summary>The early warning score. With missing values the real score may be higher, so "at least" is written.</summary>
        public static IHtmlContent Score(Models.EarlyWarningScore s)
        {
            var css = s.Severity switch { "Critical" => "bg-danger", "Warning" => "bg-warning text-dark", _ => "bg-secondary" };
            return new HtmlString($"<span class=\"badge {css}\">Score {(s.IsComplete ? "" : "at least ")}{s.Total}</span>");
        }

        public static int Age(DateTime born) => Math.Max(0, DateTime.Today.Year - born.Year - (DateTime.Today.DayOfYear < born.DayOfYear ? 1 : 0));
        public static string When(DateTime? t) => t?.ToString("dd-MMM-yyyy HH:mm") ?? "–";
        public static string Day(DateTime? t) => t?.ToString("dd-MMM-yyyy") ?? "–";
        /// <summary>Value for a datetime-local input.</summary>
        public static string Input(DateTime t) => t.ToString("yyyy-MM-ddTHH:mm");
        public static string Waited(DateTime from)
        {
            var t = DateTime.Now - from;
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min" : $"{Math.Max(0, (int)t.TotalMinutes)} min";
        }

        public static string Vitals(Models.VitalSign v)
        {
            var parts = new List<string>();
            if (v.Temperature.HasValue) parts.Add($"Temp {v.Temperature:0.0} °C");
            if (v.Pulse.HasValue) parts.Add($"Pulse {v.Pulse}");
            if (v.SystolicBp.HasValue) parts.Add($"BP {v.SystolicBp}/{v.DiastolicBp}");
            if (v.RespiratoryRate.HasValue) parts.Add($"Resp {v.RespiratoryRate}");
            if (v.OxygenSaturation.HasValue) parts.Add($"SpO₂ {v.OxygenSaturation} %{(v.OnOxygen ? " on oxygen" : "")}");
            if (v.PainScore.HasValue) parts.Add($"Pain {v.PainScore}/10");
            if (v.BloodGlucose.HasValue) parts.Add($"Glucose {v.BloodGlucose:0.0}");
            if (!string.IsNullOrEmpty(v.Consciousness)) parts.Add(v.Consciousness);
            if (v.WeightKg.HasValue) parts.Add($"{v.WeightKg:0.#} kg");
            if (v.HeightCm.HasValue) parts.Add($"{v.HeightCm:0.#} cm");
            return string.Join(" · ", parts);
        }
    }
}
