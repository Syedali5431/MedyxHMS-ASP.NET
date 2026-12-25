namespace MedyxHMS.Models
{
    /// <summary>The states of a laboratory or imaging result. Lists, counters and reports know exactly these words.</summary>
    public static class ResultStates
    {
        public static readonly string[] All = { "Ordered", "In Progress", "Completed", "Cancelled" };

        /// <summary>The known state. Earlier edit pages saved "Pending" and "InProgress"; any other word is refused.</summary>
        public static string Known(string? status) => status?.Trim() switch
        {
            "Pending" => "Ordered",
            "InProgress" => "In Progress",
            { } s when All.Contains(s) => s,
            _ => throw new InvalidOperationException("Choose one of the states: " + string.Join(", ", All) + ".")
        };
    }
}
