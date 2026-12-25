using System.ComponentModel.DataAnnotations;

// Purpose: Australian healthcare identifiers and background details, in tables of their own: nothing changes for a
// hospital that does not use them. Codes and rules: Services/Clinical/AustralianData.cs.
namespace MedyxHMS.Models
{
    public class PatientNationalDetail
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>Individual Healthcare Identifier, 16 digits. Checked for its form only: the program has no connection to the HI Service.</summary>
        [StringLength(16)]
        public string Ihi { get; set; } = string.Empty;
        /// <summary>10 digits of the card, with the number of the person on it 11.</summary>
        [StringLength(11)]
        public string MedicareNumber { get; set; } = string.Empty;
        /// <summary>First day of the month until which the card is valid.</summary>
        public DateTime? MedicareValidTo { get; set; }
        [StringLength(9)]
        public string DvaNumber { get; set; } = string.Empty;
        [StringLength(10)]
        public string DvaCard { get; set; } = string.Empty;
        // Empty means "not recorded", which is not the same as "asked, but not stated".
        [StringLength(1)]
        public string IndigenousStatus { get; set; } = string.Empty;
        [StringLength(20)]
        public string SexAtBirth { get; set; } = string.Empty;
        [StringLength(20)]
        public string GenderIdentity { get; set; } = string.Empty;
        [StringLength(100)]
        public string GenderIdentityText { get; set; } = string.Empty;
        [StringLength(20)]
        public string Pronouns { get; set; } = string.Empty;
        [StringLength(100)]
        public string PronounsText { get; set; } = string.Empty;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

    public class DoctorNationalNumber
    {
        public int Id { get; set; }
        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
        [StringLength(16)]
        public string HpiI { get; set; } = string.Empty;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

    public class HospitalNationalNumber
    {
        public int Id { get; set; }
        public int HospitalId { get; set; }
        public Hospital Hospital { get; set; } = null!;
        [StringLength(16)]
        public string HpiO { get; set; } = string.Empty;
        [StringLength(11)]
        public string Abn { get; set; } = string.Empty;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
