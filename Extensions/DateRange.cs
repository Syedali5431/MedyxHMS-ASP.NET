namespace MedyxHMS.Extensions
{
    /// <summary>Helpers for date-range filters.</summary>
    public static class DateRange
    {
        /// <summary>Limits for a period without a first or last day: wide enough for every record, and safe for SQL Server.</summary>
        public static readonly DateTime First = new(1900, 1, 1), Last = new(2999, 12, 31);

        /// <summary>
        /// An end date picked in a filter is midnight; a "to" date includes that whole day.
        /// A value with a time of day is kept as it is.
        /// </summary>
        public static DateTime EndOfDay(DateTime end) =>
            end.TimeOfDay == TimeSpan.Zero ? end.Date.AddDays(1).AddTicks(-1) : end;
    }
}
