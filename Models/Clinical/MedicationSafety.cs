using System.ComponentModel.DataAnnotations;

// Purpose: Governance of medicine safety: versions, tests and history of the hospital's rules, imported reference data
// with its licence and approval, the link from the hospital's medicines to that data, and the verification of allergies.
// The application ships no medical content; everything here is entered or imported by the hospital and approved there.
namespace MedyxHMS.Models
{
    // ── Rules ────────────────────────────────────────────────────
    /// <summary>
    /// One wording of a rule. Versions are never changed after approval. In force is the newest approved version whose
    /// effective date has come, so an approved change can wait for its date while the old wording keeps working.
    /// </summary>
    public class ClinicalRuleVersion
    {
        public const string Draft = "Draft";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";

        public int Id { get; set; }
        public int ClinicalRuleId { get; set; }
        public ClinicalRule ClinicalRule { get; set; } = null!;
        public int VersionNumber { get; set; }
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;
        [StringLength(500)]
        public string TermA { get; set; } = string.Empty;
        [StringLength(200)]
        public string TermB { get; set; } = string.Empty;
        public int? LabTestId { get; set; }
        public decimal? LowLimit { get; set; }
        public decimal? HighLimit { get; set; }
        [StringLength(20)]
        public string Severity { get; set; } = "Warning";
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;
        /// <summary>The clinical source: guideline, formulary or policy with its edition.</summary>
        [StringLength(500)]
        public string SourceReference { get; set; } = string.Empty;
        [StringLength(20)]
        public string Status { get; set; } = Draft;
        [StringLength(500)]
        public string ChangeReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        /// <summary>Who decided for the hospital, for example "Medicines committee, minute 12/2026".</summary>
        [StringLength(300)]
        public string ApprovingAuthority { get; set; } = string.Empty;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(1000)]
        public string DecisionNote { get; set; } = string.Empty;
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? ReviewOn { get; set; }
        public ICollection<ClinicalRuleTest> Tests { get; set; } = new List<ClinicalRuleTest>();
    }

    /// <summary>A scenario with the answer the reviewer expects. It runs the same code as a real order.</summary>
    public class ClinicalRuleTest
    {
        public int Id { get; set; }
        public int ClinicalRuleVersionId { get; set; }
        public ClinicalRuleVersion ClinicalRuleVersion { get; set; } = null!;
        [StringLength(200)]
        public string Scenario { get; set; } = string.Empty;
        [StringLength(200)]
        public string OrderedMedicine { get; set; } = string.Empty;
        [StringLength(200)]
        public string CurrentMedicine { get; set; } = string.Empty;
        public decimal? MeasuredValue { get; set; }
        public bool ExpectAlert { get; set; }
        public bool Passed { get; set; }
        [StringLength(256)]
        public string RunBy { get; set; } = string.Empty;
        public DateTime RunAt { get; set; } = DateTime.Now;
    }

    public class ClinicalRuleEvent
    {
        public int Id { get; set; }
        public int ClinicalRuleId { get; set; }
        public ClinicalRule ClinicalRule { get; set; } = null!;
        public int VersionNumber { get; set; }
        [StringLength(30)]
        public string Action { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; } = DateTime.Now;
    }

    // ── Reference data ───────────────────────────────────────────
    /// <summary>One edition of a medicine reference bought or obtained by the hospital, exactly as it was imported.</summary>
    public class MedicineReferenceSet
    {
        public const string Imported = "Imported";
        public const string Approved = "Approved";
        public const string Active = "Active";
        public const string Retired = "Retired";

        public int Id { get; set; }
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;
        [StringLength(200)]
        public string Publisher { get; set; } = string.Empty;
        [StringLength(60)]
        public string Version { get; set; } = string.Empty;
        public DateTime? ReleasedOn { get; set; }
        /// <summary>Country or region the content was written for.</summary>
        [StringLength(100)]
        public string Region { get; set; } = string.Empty;
        [StringLength(500)]
        public string Licence { get; set; } = string.Empty;
        [StringLength(64)]
        public string FileHash { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public int FactCount { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Imported;
        [StringLength(256)]
        public string ImportedBy { get; set; } = string.Empty;
        public DateTime ImportedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string ApprovedBy { get; set; } = string.Empty;
        public DateTime? ApprovedAt { get; set; }
        [StringLength(300)]
        public string ApprovingAuthority { get; set; } = string.Empty;
        [StringLength(1000)]
        public string ApprovalNote { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
        [StringLength(256)]
        public string ActivatedBy { get; set; } = string.Empty;
        public DateTime? ActivatedAt { get; set; }
        [StringLength(256)]
        public string RetiredBy { get; set; } = string.Empty;
        public DateTime? RetiredAt { get; set; }
    }

    /// <summary>A medicine of the reference: code, ingredients and classes. Names are kept in lower case for comparison.</summary>
    public class MedicineReferenceItem
    {
        public int Id { get; set; }
        public int MedicineReferenceSetId { get; set; }
        public MedicineReferenceSet MedicineReferenceSet { get; set; } = null!;
        [StringLength(30)]
        public string CodeSystem { get; set; } = string.Empty;
        [StringLength(60)]
        public string Code { get; set; } = string.Empty;
        [StringLength(300)]
        public string Name { get; set; } = string.Empty;
        /// <summary>Active ingredients separated by "|".</summary>
        [StringLength(1000)]
        public string Ingredients { get; set; } = string.Empty;
        /// <summary>Classes separated by "|".</summary>
        [StringLength(1000)]
        public string Classes { get; set; } = string.Empty;
        /// <summary>Medicines of the same group should not be given together. Empty: no such group.</summary>
        [StringLength(200)]
        public string DuplicateGroup { get; set; } = string.Empty;

        public IEnumerable<string> Terms => Split(Ingredients).Concat(Split(Classes)).Append(Code.ToLowerInvariant()).Where(t => t.Length > 0).Distinct();
        public static string[] Split(string text) => text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>One statement of the reference about an ingredient, class or medicine code.</summary>
    public class MedicineReferenceFact
    {
        public const string Interaction = "Interaction";
        public const string Contraindication = "Contraindication";
        public const string CrossSensitivity = "Cross-sensitivity";
        public const string Warning = "Warning";
        public static readonly string[] Types = { Interaction, Contraindication, CrossSensitivity, Warning };

        public int Id { get; set; }
        public int MedicineReferenceSetId { get; set; }
        public MedicineReferenceSet MedicineReferenceSet { get; set; } = null!;
        [StringLength(30)]
        public string FactType { get; set; } = string.Empty;
        /// <summary>The medicine side. Cross-sensitivity: the medicine that must be avoided.</summary>
        [StringLength(200)]
        public string SubjectA { get; set; } = string.Empty;
        /// <summary>Interaction: the other medicine. Contraindication: "system:code" of the condition. Cross-sensitivity: the recorded allergy.</summary>
        [StringLength(200)]
        public string SubjectB { get; set; } = string.Empty;
        [StringLength(20)]
        public string Severity { get; set; } = "Warning";
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;
        [StringLength(500)]
        public string Source { get; set; } = string.Empty;
    }

    /// <summary>The hospital's medicine and its code in the reference, confirmed by a pharmacist.</summary>
    public class MedicineLink
    {
        public int Id { get; set; }
        public int MedicineId { get; set; }
        public Medicine Medicine { get; set; } = null!;
        [StringLength(30)]
        public string CodeSystem { get; set; } = string.Empty;
        [StringLength(60)]
        public string Code { get; set; } = string.Empty;
        [StringLength(256)]
        public string ConfirmedBy { get; set; } = string.Empty;
        public DateTime ConfirmedAt { get; set; } = DateTime.Now;
    }

    // ── Allergies ────────────────────────────────────────────────
    /// <summary>What is known about the reliability of a recorded allergy. An unverified allergy still raises every alert.</summary>
    public class PatientAllergyReview
    {
        public const string Unverified = "Unverified";
        public const string Verified = "Verified";
        public const string Refuted = "Refuted";

        public int Id { get; set; }
        public int PatientAllergyId { get; set; }
        public PatientAllergy PatientAllergy { get; set; } = null!;
        public int PatientId { get; set; }
        /// <summary>The substance in a common form. The database keeps one active entry per patient and substance.</summary>
        [StringLength(210)]
        public string SubstanceKey { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        [StringLength(20)]
        public string VerificationStatus { get; set; } = Unverified;
        [StringLength(500)]
        public string Basis { get; set; } = string.Empty;
        [StringLength(256)]
        [Display(Name = "Responsible clinician")]
        public string ResponsibleClinician { get; set; } = string.Empty;
        [StringLength(256)]
        public string VerifiedBy { get; set; } = string.Empty;
        public DateTime? VerifiedAt { get; set; }
    }

    public class PatientAllergyEvent
    {
        public int Id { get; set; }
        public int PatientAllergyId { get; set; }
        public PatientAllergy PatientAllergy { get; set; } = null!;
        [StringLength(30)]
        public string Action { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; } = DateTime.Now;
    }
}
