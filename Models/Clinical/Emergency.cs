using System.ComponentModel.DataAnnotations;

// Purpose: Emergency department: configurable triage categories and emergency visits from arrival to disposition.
namespace MedyxHMS.Models
{
    /// <summary>
    /// Triage category of the hospital's own scale. The seeded five levels are neutral placeholders: names, colours and
    /// target times must be reviewed by the hospital's clinical lead before use.
    /// </summary>
    public class TriageCategory
    {
        public int Id { get; set; }
        [Range(1, 9)]
        public int Level { get; set; }
        [Required, StringLength(60)]
        public string Name { get; set; } = string.Empty;
        [Required, RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Enter a colour such as #d9534f."), StringLength(7)]
        public string Colour { get; set; } = "#6c757d";
        /// <summary>A clinician should see the patient within this many minutes of arrival; later is escalated.</summary>
        [Range(0, 1440)]
        [Display(Name = "Target time (minutes)")]
        public int TargetMinutes { get; set; }
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class EmergencyVisit : IHospitalScoped
    {
        public const string AwaitingTriage = "Awaiting triage";
        public const string Waiting = "Waiting";
        public const string InTreatment = "In treatment";
        public const string Observation = "Observation";
        public const string Admitted = "Admitted";
        public const string Discharged = "Discharged";
        public const string Transferred = "Transferred";
        public const string LeftBeforeTreatment = "Left before treatment";
        public static readonly string[] OpenStatuses = { AwaitingTriage, Waiting, InTreatment, Observation };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        [StringLength(30)]
        public string VisitNumber { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Display(Name = "Arrived at")]
        public DateTime ArrivedAt { get; set; } = DateTime.Now;
        /// <summary>Walk-in, Ambulance, Police, Referral, Transfer.</summary>
        [StringLength(30)]
        [Display(Name = "Arrived by")]
        public string ArrivalMode { get; set; } = "Walk-in";
        [Required, StringLength(500)]
        [Display(Name = "Presenting complaint")]
        public string PresentingComplaint { get; set; } = string.Empty;
        [StringLength(150)]
        [Display(Name = "Accompanied by")]
        public string AccompaniedBy { get; set; } = string.Empty;
        [StringLength(30)]
        public string Status { get; set; } = AwaitingTriage;

        public int? TriageCategoryId { get; set; }
        public TriageCategory? TriageCategory { get; set; }
        public DateTime? TriagedAt { get; set; }
        [StringLength(256)]
        public string TriagedBy { get; set; } = string.Empty;
        [StringLength(2000)]
        public string TriageNotes { get; set; } = string.Empty;

        public int? DoctorId { get; set; }
        public Doctor? Doctor { get; set; }
        public DateTime? SeenAt { get; set; }
        public int? BedId { get; set; }
        public Bed? Bed { get; set; }

        public DateTime? EscalatedAt { get; set; }
        public int EscalationLevel { get; set; }

        public DateTime? DispositionAt { get; set; }
        [StringLength(256)]
        public string DispositionBy { get; set; } = string.Empty;
        [StringLength(4000)]
        public string DispositionNotes { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Diagnosis { get; set; } = string.Empty;
        [StringLength(200)]
        public string TransferredTo { get; set; } = string.Empty;
        public int? IPDAdmissionId { get; set; }
        public int? BillId { get; set; }
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public bool IsOpen => OpenStatuses.Contains(Status);
        /// <summary>Time by which a clinician should have seen the patient (known after triage).</summary>
        public DateTime? SeenDueAt => TriageCategory == null ? null : ArrivedAt.AddMinutes(TriageCategory.TargetMinutes);
        public bool IsOverdue(DateTime now) => IsOpen && SeenAt == null && SeenDueAt.HasValue && now > SeenDueAt.Value;
    }
}
