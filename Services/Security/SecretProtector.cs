using MedyxHMS.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

// Purpose: Encrypts the secrets the application stores in the database (two-step login keys, passwords and keys of the
// payment, SMS and e-mail providers), so a copy of the database or a backup does not give them away.
// The keys are files in App_Data/keys. Keep that folder with the backups: without it the secrets must be entered again.
namespace MedyxHMS.Services.Security
{
    public static class SecretProtector
    {
        private const string Mark = "enc:v1:";
        private static IDataProtector? _protector;

        private static readonly string[] SecretNames =
        {
            "Secret", "SecretKey", "ClientSecret", "ConsumerSecret", "KeySecret", "Password", "StorePassword", "ApiKey", "AuthToken",
            "Salt", "WorkingKey", "HashKey", "MerchantKey", "ServerKey", "IntegritySalt", "XSignatureKey", "WebhookSecret"
        };

        public static void Initialize(IDataProtectionProvider provider) => _protector = provider.CreateProtector("MedyxHMS.StoredSecrets");

        /// <summary>True for settings such as "Payment:Stripe:SecretKey"; their value is stored encrypted.</summary>
        public static bool IsSecretSetting(string? key) =>
            key != null && (key.StartsWith("Payment:") || key.StartsWith("Notification:") || key.StartsWith("Pacs:") || key.StartsWith("Telemedicine:") || key.StartsWith("Sso:"))
            && SecretNames.Contains(key[(key.LastIndexOf(':') + 1)..], StringComparer.OrdinalIgnoreCase);

        public static bool IsProtected(string? value) => value?.StartsWith(Mark, StringComparison.Ordinal) == true;

        public static string? Protect(string? value) =>
            string.IsNullOrEmpty(value) || _protector == null || IsProtected(value) ? value : Mark + _protector.Protect(value);

        /// <summary>Plain value. A value that was encrypted with keys that are gone reads as empty (not set).</summary>
        public static string? Unprotect(string? value)
        {
            if (!IsProtected(value)) return value;
            if (_protector == null) return string.Empty;
            try
            {
                return _protector.Unprotect(value![Mark.Length..]);
            }
            catch (System.Security.Cryptography.CryptographicException ex)
            {
                Serilog.Log.Error(ex, "A stored secret cannot be read: the key files in App_Data/keys are missing or belong to another installation");
                return string.Empty;
            }
        }

        private sealed record Stored(string Id, string Value);

        /// <summary>Encrypts what earlier versions stored as plain text. Finds nothing to do from the second start on.</summary>
        public static async Task<int> EncryptStoredAsync(ApplicationDbContext db)
        {
            var count = 0;
            foreach (var row in await db.Database.SqlQuery<Stored>($"SELECT [Key] AS Id, [Value] AS Value FROM Settings WHERE ([Key] LIKE 'Payment:%' OR [Key] LIKE 'Notification:%' OR [Key] LIKE 'Pacs:%' OR [Key] LIKE 'Telemedicine:%' OR [Key] LIKE 'Sso:%') AND [Value] <> '' AND [Value] NOT LIKE 'enc:v1:%'").ToListAsync())
            {
                if (!IsSecretSetting(row.Id)) continue;
                var value = Protect(row.Value);
                count += await db.Database.ExecuteSqlAsync($"UPDATE Settings SET [Value] = {value} WHERE [Key] = {row.Id} AND [Value] = {row.Value}");
            }
            foreach (var row in await db.Database.SqlQuery<Stored>($"SELECT Id, MFASecretKey AS Value FROM AspNetUsers WHERE MFASecretKey <> '' AND MFASecretKey NOT LIKE 'enc:v1:%'").ToListAsync())
            {
                var value = Protect(row.Value);
                count += await db.Database.ExecuteSqlAsync($"UPDATE AspNetUsers SET MFASecretKey = {value} WHERE Id = {row.Id}");
            }
            return count;
        }

        /// <summary>For columns that only ever hold a secret.</summary>
        public static readonly ValueConverter<string?, string?> Column = new(v => Protect(v), v => Unprotect(v));
        /// <summary>For the settings table: reading gives the plain value, writing leaves the value as it was given.</summary>
        public static readonly ValueConverter<string, string> SettingColumn = new(v => v, v => Unprotect(v)!);
    }
}
