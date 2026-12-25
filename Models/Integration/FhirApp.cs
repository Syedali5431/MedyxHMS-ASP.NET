using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Models
{
    /// <summary>
    /// A FHIR client in which a doctor or nurse signs in (SMART App Launch). The table FhirClients keeps name, hospital, rights and end date.
    /// A client with a row here never gets a token without a person.
    /// </summary>
    public class FhirApp
    {
        public int Id { get; set; }
        public int FhirClientId { get; set; }
        public FhirClient FhirClient { get; set; } = null!;
        /// <summary>Runs in a browser or on a phone and cannot keep a secret.</summary>
        public bool IsPublic { get; set; }
        /// <summary>The only addresses a person is sent back to, one in each line. Compared letter by letter.</summary>
        [Required, StringLength(2000)]
        public string RedirectUris { get; set; } = string.Empty;
        /// <summary>The address that opens the app from the chart. Empty: the app is opened outside MedyxHMS only.</summary>
        [StringLength(500)]
        public string LaunchUrl { get; set; } = string.Empty;

        public bool ReturnsTo(string? address) => !string.IsNullOrEmpty(address) && RedirectUris.Split('\n').Contains(address, StringComparer.Ordinal);
    }

    /// <summary>What one person allowed one app: one patient, named kinds of data, a short time. Only fingerprints of the code are stored.</summary>
    public class FhirAppSession
    {
        public int Id { get; set; }
        public int FhirClientId { get; set; }
        public FhirClient FhirClient { get; set; } = null!;
        [Required, StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public int PatientId { get; set; }
        [Required, StringLength(2000)]
        public string Scopes { get; set; } = string.Empty;
        /// <summary>State of the account when access was given: a new password ends the access.</summary>
        [StringLength(100)]
        public string SecurityStamp { get; set; } = string.Empty;
        [Required, StringLength(64)]
        public string CodeHash { get; set; } = string.Empty;
        [Required, StringLength(64)]
        public string CodeChallenge { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string RedirectUri { get; set; } = string.Empty;
        public DateTime CodeExpiresAt { get; set; }
        /// <summary>A code works once. The check makes sure that only one of two simultaneous requests gets a token.</summary>
        [ConcurrencyCheck]
        public DateTime? CodeUsedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt { get; set; }
        public DateTime? EndedAt { get; set; }
        [StringLength(100)]
        public string EndReason { get; set; } = string.Empty;
    }
}
