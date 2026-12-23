using MedyxHMS.Data;
using Microsoft.EntityFrameworkCore;

// Purpose: Indexes for the lists that are sorted by date. They were measured on 40,000 patients and 600,000 audit rows
// (docs/performance/PERFORMANCE_TEST_REPORT.md). Only missing ones are added; nothing else in the database is changed.
namespace MedyxHMS.Services.Implementations
{
    public static class ListIndexes
    {
        private static readonly (string Table, string Columns)[] Wanted =
        {
            ("Appointments", "CreatedDate"), ("Appointments", "AppointmentDate DESC,AppointmentTime"), ("AuditLogs", "EntityName"), ("AuditLogs", "UserId,Timestamp"), ("Bills", "CreatedDate"), ("LabResults", "CreatedDate"),
            ("RadiologyResults", "CreatedDate"), ("Prescriptions", "CreatedDate"), ("Patients", "CreatedDate")
        };

        public static async Task EnsureAsync(ApplicationDbContext db)
        {
            foreach (var (table, columns) in Wanted)
            {
                var name = $"IX_{table}_{columns.Replace(" DESC", string.Empty).Replace(',', '_')}";
                var usable = string.Join(" AND ", columns.Replace(" DESC", string.Empty).Split(',').Select(c => $"COL_LENGTH(N'dbo.{table}', N'{c}') > 0")); // -1 = nvarchar(max), which has no index
                var list = string.Join(", ", columns.Split(',').Select(c => c.EndsWith(" DESC") ? $"[{c[..^5]}] DESC" : $"[{c}]"));
                // Constants of this class only: no value of a user is part of the statement.
#pragma warning disable EF1002 // see the line above
                await db.Database.ExecuteSqlRawAsync($"IF {usable} AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{name}' AND object_id = OBJECT_ID(N'dbo.{table}')) CREATE INDEX [{name}] ON [dbo].[{table}] ({list});");
#pragma warning restore EF1002
            }
        }
    }
}
