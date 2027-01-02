using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

// Purpose: Clinical orders, inpatient medication orders with their administration record (eMAR),
// decision-support rules, alerts and the review of results.
namespace MedyxHMS.Models
{
    /// <summary>One order for any service. Laboratory, imaging and medication orders create the matching record when authorised.</summary>
    public class ClinicalOrder : IHospitalScoped
    {
        public const string Laboratory = "Laboratory";
        public const string Imaging = "Imaging";
        public const string Medication = "Medication";
        public const string Procedure = "Procedure";
        public static readonly string[] Types = { Laboratory, Imaging, Medication, Procedure };

        public const string AwaitingAuthorisation = "Awaiting authorisation";
        public const string Authorised = "Authorised";
        public const string InProgress = "In progress";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public const string Rejected = "Rejected";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        [StringLength(30)]
        public string OrderNumber { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        [Required, StringLength(20)]
        public string OrderType { get; set; } = Laboratory;
        [Required, StringLength(300)]
        public string Description { get; set; } = string.Empty;
        /// <summary>Routine, Urgent, STAT.</summary>
        [StringLength(20)]
        public string Priority { get; set; } = "Routine";
        [StringLength(1000)]
        [Display(Name = "Clinical reason")]
        public string ClinicalReason { get; set; } = string.Empty;
        [StringLength(30)]
        public string Status { get; set; } = AwaitingAuthorisation;
        public int? LabTestId { get; set; }
        public LabTest? LabTest { get; set; }
        public int? RadiologyTestId { get; set; }
        public RadiologyTest? RadiologyTest { get; set; }
        public int? LabResultId { get; set; }
        public LabResult? LabResult { get; set; }
        public int? RadiologyResultId { get; set; }
        public RadiologyResult? RadiologyResult { get; set; }
        public int? MedicationOrderId { get; set; }
        public MedicationOrder? MedicationOrder { get; set; }
        [StringLength(450)]
        public string OrderedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string OrderedBy { get; set; } = string.Empty;
        public DateTime OrderedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string AuthorisedBy { get; set; } = string.Empty;
        public DateTime? AuthorisedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        [StringLength(500)]
        public string CancelReason { get; set; } = string.Empty;
        [StringLength(4000)]
        [Display(Name = "Outcome")]
        public string Outcome { get; set; } = string.Empty;
        public ICollection<ClinicalOrderEvent> Events { get; set; } = new List<ClinicalOrderEvent>();
        public bool IsOpen => Status is AwaitingAuthorisation or Authorised or InProgress;
    }

    public class ClinicalOrderEvent
    {
        public int Id { get; set; }
        public int ClinicalOrderId { get; set; }
        public ClinicalOrder ClinicalOrder { get; set; } = null!;
        [StringLength(30)]
        public string Status { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; } = DateTime.Now;
    }

    /// <summary>A medicine to be given by nursing staff. Doses are charted in MedicationAdministration.</summary>
    public class MedicationOrder : IHospitalScoped
    {
        public const string Pending = "Awaiting authorisation";
        public const string Active = "Active";
        public const string Stopped = "Stopped";
        public const string Finished = "Completed";
        public static readonly string[] Routes = { "Oral", "Intravenous", "Intramuscular", "Subcutaneous", "Inhaled", "Topical", "Rectal", "Sublingual", "Eye / ear drops", "Other" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Ipd;
        public int? EncounterId { get; set; }
        public int? MedicineId { get; set; }
        public Medicine? Medicine { get; set; }
        /// <summary>Copied from the medicine so the order still reads correctly if the stock item is renamed.</summary>
        [Required, StringLength(250)]
        public string MedicineName { get; set; } = string.Empty;
        [StringLength(250)]
        public string GenericName { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string Dose { get; set; } = string.Empty;
        [Required, StringLength(30)]
        public string Route { get; set; } = "Oral";
        [Required, StringLength(60)]
        public string Frequency { get; set; } = string.Empty;
        /// <summary>Clock times, e.g. "08:00,20:00". Empty for as-needed medicines.</summary>
        [StringLength(200)]
        [Display(Name = "Times")]
        public string ScheduleTimes { get; set; } = string.Empty;
        [Display(Name = "As needed (PRN)")]
        public bool IsPrn { get; set; }
        [Display(Name = "Start")]
        public DateTime StartAt { get; set; } = DateTime.Now;
        [Display(Name = "Stop after")]
        public DateTime? EndAt { get; set; }
        [StringLength(1000)]
        public string Instructions { get; set; } = string.Empty;
        [StringLength(30)]
        public string Status { get; set; } = Pending;
        [StringLength(450)]
        public string PrescriberUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string PrescriberName { get; set; } = string.Empty;
        public DateTime OrderedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string PharmacistName { get; set; } = string.Empty;
        public DateTime? PharmacistVerifiedAt { get; set; }
        [StringLength(256)]
        public string StoppedBy { get; set; } = string.Empty;
        public DateTime? StoppedAt { get; set; }
        [StringLength(500)]
        public string StopReason { get; set; } = string.Empty;
        public ICollection<MedicationAdministration> Administrations { get; set; } = new List<MedicationAdministration>();

        /// <summary>Where a medicine comes from that is compared like an order but is none, e.g. "prescription of 02-Jan-2027". Not saved.</summary>
        [NotMapped]
        public string Origin { get; set; } = string.Empty;

        /// <summary>Text printed as the barcode on the dose label; scanned at the bedside.</summary>
        public string Barcode => $"MO-{Id:D8}";
    }

    /// <summary>What happened to one dose. A scheduled dose can be charted once only (unique index on order + scheduled time).</summary>
    public class MedicationAdministration
    {
        public static readonly string[] Outcomes = { "Given", "Refused", "Missed", "Withheld" };

        public int Id { get; set; }
        public int MedicationOrderId { get; set; }
        public MedicationOrder MedicationOrder { get; set; } = null!;
        /// <summary>The due time; null for an as-needed dose.</summary>
        public DateTime? ScheduledAt { get; set; }
        [Required, StringLength(20)]
        public string Outcome { get; set; } = "Given";
        public DateTime AdministeredAt { get; set; } = DateTime.Now;
        [StringLength(100)]
        public string DoseGiven { get; set; } = string.Empty;
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        /// <summary>Barcode, or Manual when the nurse confirmed the identity checks by hand.</summary>
        [StringLength(20)]
        public string VerificationMethod { get; set; } = string.Empty;
        [StringLength(450)]
        public string NurseUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string NurseName { get; set; } = string.Empty;
        [StringLength(256)]
        [Display(Name = "Second checker")]
        public string WitnessName { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// A decision-support rule entered by the hospital. The application ships none: a rule only takes effect after a
    /// clinician has validated it and its source reference is recorded.
    /// </summary>
    public class ClinicalRule
    {
        public const string Interaction = "Medicine interaction";
        public const string DuplicateTherapy = "Duplicate therapy group";
        public const string CriticalResult = "Critical laboratory limit";
        public const string VitalLimit = "Vital sign limit";
        public static readonly string[] Types = { Interaction, DuplicateTherapy, CriticalResult, VitalLimit };
        public static readonly string[] VitalNames = { "Temperature", "Pulse", "RespiratoryRate", "SystolicBp", "DiastolicBp", "OxygenSaturation", "BloodGlucose", "PainScore" };

        public int Id { get; set; }
        [Required, StringLength(40)]
        [Display(Name = "Rule type")]
        public string RuleType { get; set; } = Interaction;
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;
        /// <summary>Interaction: first medicine. Duplicate therapy: comma-separated medicines. Vital limit: the vital sign.</summary>
        [StringLength(500)]
        [Display(Name = "Medicine A / group members / vital sign")]
        public string TermA { get; set; } = string.Empty;
        [StringLength(200)]
        [Display(Name = "Medicine B")]
        public string TermB { get; set; } = string.Empty;
        [Display(Name = "Laboratory test")]
        public int? LabTestId { get; set; }
        public LabTest? LabTest { get; set; }
        [Display(Name = "Alert when below")]
        public decimal? LowLimit { get; set; }
        [Display(Name = "Alert when above")]
        public decimal? HighLimit { get; set; }
        /// <summary>Information, Warning, Critical. Critical medicine alerts must be overridden with a reason.</summary>
        [Required, StringLength(20)]
        public string Severity { get; set; } = "Warning";
        [Required, StringLength(1000)]
        [Display(Name = "Message shown to the clinician")]
        public string Message { get; set; } = string.Empty;
        [Required, StringLength(500)]
        [Display(Name = "Source reference")]
        public string SourceReference { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        [StringLength(256)]
        public string ValidatedBy { get; set; } = string.Empty;
        public DateTime? ValidatedAt { get; set; }
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsInForce => IsActive && ValidatedAt.HasValue;
    }

    /// <summary>An alert raised for a patient, with who answered it and how.</summary>
    public class ClinicalAlert : IHospitalScoped
    {
        public const string Open = "Open";
        public const string Acknowledged = "Acknowledged";
        public const string Overridden = "Overridden";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>Allergy, Interaction, Duplicate medicine, Duplicate therapy, Critical result, Vital signs, Emergency wait.</summary>
        [StringLength(40)]
        public string AlertType { get; set; } = string.Empty;
        [StringLength(20)]
        public string Severity { get; set; } = "Warning";
        [StringLength(1500)]
        public string Message { get; set; } = string.Empty;
        public int? ClinicalRuleId { get; set; }
        /// <summary>MedicationOrder, Prescription, VitalSign, ResultReview or EmergencyVisit and its id.</summary>
        [StringLength(40)]
        public string SourceType { get; set; } = string.Empty;
        public int? SourceId { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Open;
        public DateTime RaisedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string AnsweredBy { get; set; } = string.Empty;
        public DateTime? AnsweredAt { get; set; }
        [StringLength(1000)]
        public string AnswerNote { get; set; } = string.Empty;
    }

    /// <summary>A completed laboratory or imaging result waiting for (or after) review by a clinician.</summary>
    public class ResultReview : IHospitalScoped
    {
        public const string AwaitingReview = "Awaiting review";
        public const string Acknowledged = "Acknowledged";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int? LabResultId { get; set; }
        public LabResult? LabResult { get; set; }
        public int? RadiologyResultId { get; set; }
        public RadiologyResult? RadiologyResult { get; set; }
        /// <summary>The value that was reviewed; a later change of the result opens the review again.</summary>
        [StringLength(64)]
        public string ContentHash { get; set; } = string.Empty;
        public bool IsCritical { get; set; }
        [StringLength(1000)]
        public string CriticalReason { get; set; } = string.Empty;
        [StringLength(30)]
        public string Status { get; set; } = AwaitingReview;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? NotifiedAt { get; set; }
        public DateTime? EscalatedAt { get; set; }
        public int EscalationLevel { get; set; }
        [StringLength(256)]
        public string AcknowledgedBy { get; set; } = string.Empty;
        public DateTime? AcknowledgedAt { get; set; }
        [StringLength(1000)]
        public string ActionTaken { get; set; } = string.Empty;
    }
}
