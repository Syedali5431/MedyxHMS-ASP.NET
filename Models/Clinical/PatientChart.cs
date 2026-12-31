using System.ComponentModel.DataAnnotations;

// Purpose: The longitudinal patient chart: allergies, problem list, history, immunisations, vital signs and versioned notes.
// Chart data belongs to the patient, not to one hospital, so every hospital of the group sees the same safety information.
namespace MedyxHMS.Models
{
    /// <summary>Where a clinical record was made. The id points to OPDVisits, IPDAdmissions, EmergencyVisits or SpecialtyCases.</summary>
    public static class EncounterTypes
    {
        public const string Opd = "OPD";
        public const string Ipd = "IPD";
        public const string Emergency = "ED";
        public const string Specialty = "Specialty";
        public const string Chart = "Chart"; // recorded directly on the chart, outside a visit
        public static readonly string[] All = { Opd, Ipd, Emergency, Specialty, Chart };
    }

    public class PatientAllergy
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(200)]
        public string Substance { get; set; } = string.Empty;
        /// <summary>Medication, Food, Environment, Other.</summary>
        [Required, StringLength(30)]
        [Display(Name = "Type")]
        public string AllergyType { get; set; } = "Medication";
        [StringLength(300)]
        public string Reaction { get; set; } = string.Empty;
        /// <summary>Mild, Moderate, Severe, Unknown.</summary>
        [Required, StringLength(20)]
        public string Severity { get; set; } = "Unknown";
        /// <summary>Active, Inactive, Entered in error. Records are never deleted.</summary>
        [StringLength(30)]
        public string Status { get; set; } = "Active";
        [StringLength(500)]
        public string StatusReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class PatientProblem
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(300)]
        public string Description { get; set; } = string.Empty;
        /// <summary>Optional code typed in by the clinician (the system ships no terminology data set).</summary>
        [StringLength(30)]
        public string Code { get; set; } = string.Empty;
        [StringLength(30)]
        [Display(Name = "Code system")]
        public string CodeSystem { get; set; } = string.Empty;
        /// <summary>Active, Resolved, Entered in error.</summary>
        [StringLength(30)]
        public string Status { get; set; } = "Active";
        [Display(Name = "Onset date")]
        public DateTime? OnsetDate { get; set; }
        public DateTime? ResolvedDate { get; set; }
        [StringLength(1000)]
        public string Notes { get; set; } = string.Empty;
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>Medical, surgical, family and social history lines.</summary>
    public class PatientHistoryEntry
    {
        public static readonly string[] Categories = { "Medical", "Surgical", "Family", "Social" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(20)]
        public string Category { get; set; } = "Medical";
        [Required, StringLength(1000)]
        public string Description { get; set; } = string.Empty;
        /// <summary>Free text because patients often only know "about 2015".</summary>
        [StringLength(60)]
        [Display(Name = "When")]
        public string WhenText { get; set; } = string.Empty;
        public bool IsEnteredInError { get; set; }
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    public class Immunization
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(150)]
        public string Vaccine { get; set; } = string.Empty;
        [StringLength(30)]
        [Display(Name = "Dose")]
        public string DoseNumber { get; set; } = string.Empty;
        [Display(Name = "Given on")]
        public DateTime GivenOn { get; set; } = DateTime.Today;
        [StringLength(60)]
        [Display(Name = "Batch / lot")]
        public string BatchNumber { get; set; } = string.Empty;
        [StringLength(60)]
        [Display(Name = "Site / route")]
        public string Site { get; set; } = string.Empty;
        [Display(Name = "Next dose due")]
        public DateTime? NextDueOn { get; set; }
        public bool IsEnteredInError { get; set; }
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    /// <summary>One set of observations. A wrong set is struck out with a reason, never deleted.</summary>
    public class VitalSign
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        [Display(Name = "Time taken")]
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        [Range(25.0, 45.0)]
        [Display(Name = "Temperature (°C)")]
        public decimal? Temperature { get; set; }
        [Range(0, 350)]
        [Display(Name = "Pulse (/min)")]
        public int? Pulse { get; set; }
        [Range(0, 100)]
        [Display(Name = "Respirations (/min)")]
        public int? RespiratoryRate { get; set; }
        [Range(0, 350)]
        [Display(Name = "Systolic BP (mmHg)")]
        public int? SystolicBp { get; set; }
        [Range(0, 250)]
        [Display(Name = "Diastolic BP (mmHg)")]
        public int? DiastolicBp { get; set; }
        [Range(0, 100)]
        [Display(Name = "Oxygen saturation (%)")]
        public int? OxygenSaturation { get; set; }
        [Display(Name = "On oxygen")]
        public bool OnOxygen { get; set; }
        /// <summary>Alert, Confused, Voice, Pain, Unresponsive (ACVPU).</summary>
        [StringLength(20)]
        [Display(Name = "Consciousness")]
        public string Consciousness { get; set; } = string.Empty;
        [Range(0, 10)]
        [Display(Name = "Pain (0-10)")]
        public int? PainScore { get; set; }
        [Range(0.0, 100.0)]
        [Display(Name = "Blood glucose (mmol/L)")]
        public decimal? BloodGlucose { get; set; }
        [Range(0.0, 600.0)]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }
        [Range(0.0, 280.0)]
        [Display(Name = "Height (cm)")]
        public decimal? HeightCm { get; set; }
        [StringLength(500)]
        public string Notes { get; set; } = string.Empty;
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public bool IsStruckOut { get; set; }
        [StringLength(300)]
        public string StrikeOutReason { get; set; } = string.Empty;

        public bool HasAnyValue => Temperature.HasValue || Pulse.HasValue || RespiratoryRate.HasValue || SystolicBp.HasValue
            || DiastolicBp.HasValue || OxygenSaturation.HasValue || PainScore.HasValue || BloodGlucose.HasValue
            || WeightKg.HasValue || HeightCm.HasValue || !string.IsNullOrEmpty(Consciousness);
    }

    /// <summary>A clinical note. Amending a note writes a new version and keeps every earlier one (RootNoteId groups them).</summary>
    public class ClinicalNote
    {
        public static readonly string[] NoteTypes =
            { "Consultation", "Progress note", "Emergency note", "Nursing progress note", "Procedure note", "Telephone advice", "Family discussion", "Other" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        [Required, StringLength(40)]
        [Display(Name = "Note type")]
        public string NoteType { get; set; } = "Progress note";
        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;
        [Required]
        [Display(Name = "Note")]
        public string Body { get; set; } = string.Empty;
        /// <summary>Id of the first version (null on the first version itself).</summary>
        public int? RootNoteId { get; set; }
        public int Version { get; set; } = 1;
        public bool IsCurrent { get; set; } = true;
        [StringLength(300)]
        public string AmendReason { get; set; } = string.Empty;
        [StringLength(450)]
        public string AuthorUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string AuthorName { get; set; } = string.Empty;
        [StringLength(60)]
        public string AuthorRole { get; set; } = string.Empty;
        public DateTime WrittenAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// A completed structured form (nursing assessment, surgical checklist, dialysis session ...). The fields come from
    /// ClinicalFormCatalog; the answers are stored as JSON and versioned in the same way as notes.
    /// </summary>
    public class ClinicalFormEntry
    {
        public int Id { get; set; }
        [Required, StringLength(60)]
        public string FormKey { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        /// <summary>The operation the form belongs to (theatre forms only).</summary>
        public int? OTScheduleId { get; set; }
        public string DataJson { get; set; } = "{}";
        public int? RootEntryId { get; set; }
        public int Version { get; set; } = 1;
        public bool IsCurrent { get; set; } = true;
        [StringLength(300)]
        public string AmendReason { get; set; } = string.Empty;
        [StringLength(450)]
        public string AuthorUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string AuthorName { get; set; } = string.Empty;
        public DateTime WrittenAt { get; set; } = DateTime.Now;
    }

    /// <summary>Consent or refusal recorded for a patient.</summary>
    public class PatientConsent
    {
        public static readonly string[] Types =
            { "Treatment", "Surgery / procedure", "Blood transfusion", "Sharing records with other providers", "Telemedicine", "Photography", "Research" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(60)]
        [Display(Name = "Consent for")]
        public string ConsentType { get; set; } = string.Empty;
        /// <summary>Given, Refused, Withdrawn.</summary>
        [Required, StringLength(20)]
        public string Decision { get; set; } = "Given";
        [StringLength(150)]
        [Display(Name = "Given by (if not the patient)")]
        public string GivenBy { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [Display(Name = "Valid until")]
        public DateTime? ValidUntil { get; set; }
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    /// <summary>A chart marked confidential. Opening it needs emergency ("break-glass") access with a reason.</summary>
    public class PatientRestriction
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        [StringLength(256)]
        public string SetBy { get; set; } = string.Empty;
        public DateTime SetAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string RemovedBy { get; set; } = string.Empty;
        public DateTime? RemovedAt { get; set; }
    }

    /// <summary>One use of emergency access to a confidential chart: who, why and until when.</summary>
    public class EmergencyAccessGrant
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        public DateTime GrantedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt { get; set; }
        [StringLength(256)]
        public string ReviewedBy { get; set; } = string.Empty;
        public DateTime? ReviewedAt { get; set; }
        [StringLength(500)]
        public string ReviewNotes { get; set; } = string.Empty;
    }
}
