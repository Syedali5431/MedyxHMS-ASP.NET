using System.Globalization;
using System.Text.Json;

namespace MedyxHMS.Mobile.Core;

/// <summary>One line of a list: what the screen shows for a record.</summary>
public sealed record Line(string Id, string Title, string Detail, string Badge, bool Warn = false, JsonElement Data = default);

public static class Lines
{
    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    private static string Rows(params string[] parts) => string.Join("\n", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    private static string Money(this JsonElement e, string name) => e.Number(name).ToString("N2", CultureInfo.InvariantCulture);

    public static Line Appointment(JsonElement e) => new(e.Text("id"), e.Date("when", "ddd d MMM yyyy, HH:mm"), Rows(Join(e.Text("doctor"), e.Text("specialty")), e.Text("hospital"), e.Text("reason")), e.Text("status"), Data: e);
    public static Line Record(JsonElement e) => new(e.Text("id"), Join(e.Date("date"), e.Text("kind")), Rows(e.Text("doctor"), e.Text("diagnosis"), e.Text("treatment"), e.Text("notes")), "");
    public static Line Prescription(JsonElement e) => new(e.Text("id"), e.Text("medicine"), Rows(Join(e.Text("dose"), e.Text("frequency"), e.Number("days") > 0 ? $"{e.Number("days")} days" : ""), e.Text("instructions"), e.Date("date")), "");
    public static Line Result(JsonElement e) => new(e.Text("id"), e.Text("test"), Rows(e.Text("value"), e.Text("range").Length > 0 ? "Normal range: " + e.Text("range") : "", e.Text("notes"), Join(e.Text("kind"), e.Date("date"))), e.Text("state"), e.Text("state") is "High" or "Low" or "Abnormal" or "Critical");
    public static Line Bill(JsonElement e) => new(e.Text("id"), e.Text("number"), Rows(Join(e.Date("date"), e.Text("kind")), $"Total {e.Money("total")}, paid {e.Money("paid")}", e.Number("open") > 0 ? $"Open {e.Money("open")}, due {e.Date("due")}" : ""), e.Text("status"), e.Number("open") > 0);
    public static Line Payment(JsonElement e) => new(e.Text("id"), e.Money("amount"), Rows(Join(e.Date("date"), e.Text("method")), "Bill " + e.Text("bill")), "");
    public static Line Notice(JsonElement e) => new(e.Text("id"), e.Text("title"), Rows(e.Text("text"), e.Date("at", "d MMM yyyy HH:mm")), e.Yes("isRead") ? "" : "New");
    public static Line Device(JsonElement e) => new(e.Text("id"), e.Text("name"), Rows(e.Text("platform"), "Last used " + e.Date("lastUsed", "d MMM yyyy HH:mm")), e.Yes("isThis") ? "This device" : "", Data: e);
    public static Line DayAppointment(JsonElement e) => new(e.Text("patientId"), Join(e.Text("time") is { Length: >= 5 } t ? t[..5] : "", e.Text("patient")), Rows(Join(e.Text("number"), e.Text("doctor")), e.Text("reason")), e.Text("status"));
    public static Line Patient(JsonElement e) => new(e.Text("id"), e.Text("name"), Join(e.Text("number"), e.Date("born"), e.Text("gender")), "");
    public static Line Stay(JsonElement e) => new(e.Text("patientId"), e.Text("patient"), Rows(Join(e.Text("ward"), "Bed " + e.Text("bed")), e.Text("doctor")), e.Number("tasks") > 0 ? $"{e.Number("tasks")} tasks" : "");
    public static Line Task(JsonElement e) => new(e.Text("id"), e.Text("title"), Rows(e.Text("patient"), "Due " + e.Date("due", "d MMM HH:mm")), e.Yes("isOverdue") ? "Overdue" : e.Text("priority"), e.Yes("isOverdue") || e.Text("priority") == "Urgent", e);
    public static Line Shift(JsonElement e) => new(e.Text("id"), Join(e.Date("date", "ddd d MMM"), e.Text("name")), Rows($"{Clock(e.Text("from"))} – {Clock(e.Text("to"))}", e.Text("department"), e.Text("notes")), "");
    public static Line Message(JsonElement e) => new(e.Text("id"), e.Text("subject"), Join(e.Text("from"), e.Date("at", "d MMM yyyy HH:mm")), e.Yes("isRead") ? "" : "New");
    private static string Clock(string t) => t.Length >= 5 ? t[..5] : t;

    /// <summary>The bedside summary as titled parts.</summary>
    public static List<(string Title, string Text)> Bedside(JsonElement e)
    {
        var parts = new List<(string, string)> { (e.Text("name"), Join(e.Text("number"), e.Date("born"), e.Text("gender"), e.Text("bloodGroup"))) };
        var allergies = e.List("allergies").Select(a => Join(a.Text("substance"), a.Text("reaction"), a.Text("severity"))).ToList();
        // "None recorded" is not "none": the nurse must know the difference.
        parts.Add(("Allergies", allergies.Count == 0 ? "None recorded. Ask the patient." : Rows(allergies.ToArray())));
        if (e.Child("stay") is { } stay) parts.Add(("In hospital", Rows(Join(stay.Text("ward"), "Bed " + stay.Text("bed")), stay.Text("doctor"), stay.Text("diagnosis"), "Since " + stay.Date("since"))));
        if (e.Child("vitals") is { } v)
            parts.Add(("Last vital signs, " + v.Date("at", "d MMM HH:mm"), Rows(One("Temperature", v, "temperature", "°C"), One("Pulse", v, "pulse", "/min"), v.Text("systolic").Length > 0 ? $"Blood pressure {v.Text("systolic")}/{v.Text("diastolic")} mmHg" : "", One("Respiration", v, "respiration", "/min"), One("Oxygen", v, "oxygen", "%"))));
        var medicines = e.List("medicines").Select(m => Join(m.Text("name"), m.Text("dose"), m.Text("frequency"))).ToArray();
        if (medicines.Length > 0) parts.Add(("Current medicines", Rows(medicines)));
        var problems = e.List("problems").Select(p => p.ToString()).ToArray();
        if (problems.Length > 0) parts.Add(("Problems", Rows(problems)));
        return parts;
    }

    private static string One(string label, JsonElement e, string name, string unit) => e.Text(name).Length == 0 ? "" : $"{label} {e.Text(name)} {unit}";
}
