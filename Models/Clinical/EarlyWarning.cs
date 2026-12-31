using System.ComponentModel.DataAnnotations;

// Purpose: Early warning score: the scales of the hospital as approved versions, the score of each set of observations,
// and the scale a doctor chose for one stay. The application brings no scale of its own.
namespace MedyxHMS.Models
{
    public class EarlyWarningScale
    {
        public const string Draft = "Draft";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";

        public int Id { get; set; }
        /// <summary>Versions of one scale share the name.</summary>
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;
        public int VersionNumber { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Draft;
        /// <summary>For patients from this age to below the other one, in months. Empty means without an upper end.</summary>
        public int FromMonths { get; set; }
        public int? BelowMonths { get; set; }
        /// <summary>Never used by age alone; a doctor chooses it for a stay.</summary>
        public bool OnlyWhenChosen { get; set; }
        /// <summary>Points and steps as JSON, see <see cref="Services.Clinical.WarningDefinition"/>.</summary>
        public string Definition { get; set; } = "{}";
        [StringLength(500)]
        public string SourceReference { get; set; } = string.Empty;
        [StringLength(500)]
        public string ChangeReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(300)]
        public string ApprovingAuthority { get; set; } = string.Empty;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(1000)]
        public string DecisionNote { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
        /// <summary>Set when the scale was taken out of use. An older version does not come back by itself.</summary>
        public DateTime? EndedAt { get; set; }
        [StringLength(256)]
        public string EndedBy { get; set; } = string.Empty;
        [StringLength(500)]
        public string EndReason { get; set; } = string.Empty;
    }

    /// <summary>The score of one set of observations. It keeps what the scale said at that time.</summary>
    public class EarlyWarningScore : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int VitalSignId { get; set; }
        public VitalSign VitalSign { get; set; } = null!;
        public int EarlyWarningScaleId { get; set; }
        public EarlyWarningScale EarlyWarningScale { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Ipd;
        public int? EncounterId { get; set; }
        /// <summary>The time the observations were taken.</summary>
        public DateTime TakenAt { get; set; }
        /// <summary>The sum of what was measured. With missing values the real score may be higher.</summary>
        public int Total { get; set; }
        /// <summary>Measurements the scale needs and that were not entered.</summary>
        [StringLength(300)]
        public string Missing { get; set; } = string.Empty;
        /// <summary>The points of each measurement as JSON.</summary>
        [StringLength(2000)]
        public string Parts { get; set; } = "[]";
        /// <summary>Position of the step in the scale; a higher number is more urgent.</summary>
        public int StepLevel { get; set; }
        [StringLength(80)]
        public string StepName { get; set; } = string.Empty;
        [StringLength(20)]
        public string Severity { get; set; } = "Info";
        [StringLength(1000)]
        public string Instruction { get; set; } = string.Empty;
        public DateTime NextDueAt { get; set; }
        /// <summary>0 when nobody has to answer.</summary>
        public int AnswerMinutes { get; set; }
        public DateTime? AnswerBy { get; set; }
        public bool DoctorAnswers { get; set; }
        public int? ClinicalAlertId { get; set; }
        public ClinicalAlert? ClinicalAlert { get; set; }
        /// <summary>The newer score whose alert took over from this one.</summary>
        public int? ReplacedById { get; set; }
        public int? CareTaskId { get; set; }
        public CareTask? CareTask { get; set; }
        public int EscalationLevel { get; set; }
        public DateTime? EscalatedAt { get; set; }
        public DateTime? LateNoticeAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsComplete => Missing == "";
        public bool IsLate(DateTime now) => NextDueAt < now;
    }

    /// <summary>A doctor's decision for one stay: another scale, or no score at all.</summary>
    public class EarlyWarningChoice
    {
        public int Id { get; set; }
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>Name of the scale; empty means that this patient gets no score.</summary>
        [StringLength(100)]
        public string ScaleName { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        [StringLength(256)]
        public string SetBy { get; set; } = string.Empty;
        public DateTime SetAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string EndedBy { get; set; } = string.Empty;
        public DateTime? EndedAt { get; set; }
    }
}
