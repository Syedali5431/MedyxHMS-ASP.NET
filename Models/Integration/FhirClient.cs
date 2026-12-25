using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Models
{
    /// <summary>A program that may read through the FHIR interface: for one hospital, for named resources, until a date.</summary>
    public class FhirClient
    {
        public int Id { get; set; }
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;
        [StringLength(40)]
        public string ClientId { get; set; } = string.Empty;
        /// <summary>SHA-256 of the 256-bit random secret. The secret itself is shown once and not stored.</summary>
        [StringLength(64)]
        public string SecretHash { get; set; } = string.Empty;
        public int HospitalId { get; set; }
        public Hospital Hospital { get; set; } = null!;
        /// <summary>Resource names separated by blanks, for example "Patient Observation".</summary>
        [StringLength(500)]
        public string Resources { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Purpose { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime ExpiresAt { get; set; }
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastUsedAt { get; set; }
        [StringLength(256)]
        public string DisabledBy { get; set; } = string.Empty;
        public DateTime? DisabledAt { get; set; }

        /// <summary>A right of its own beside the resource names: national numbers, Indigenous status, sex at birth, gender identity, pronouns.</summary>
        public const string National = "National";
        /// <summary>Vital signs also carry the SNOMED CT codes that AU Core demands. A right of its own, because SNOMED CT needs a licence.</summary>
        public const string Snomed = "Snomed";
        public bool Allows(string resource) => Resources.Split(' ').Contains(resource);
    }
}
