using System.ComponentModel.DataAnnotations;

// Purpose: Blood bank safety: single bags, the tested blood group of a patient, cross-matches, transfusions and reactions.
// BloodInventory stays the count per group; the bags say which units these are.
namespace MedyxHMS.Models
{
    /// <summary>One bag of blood or a blood component.</summary>
    public class BloodUnit : IHospitalScoped
    {
        public const string Available = "Available", Reserved = "Reserved", Issued = "Issued", Transfused = "Transfused", Discarded = "Discarded";
        public const string RedCells = "Red cells", WholeBlood = "Whole blood", Platelets = "Platelets", Plasma = "Plasma", Cryoprecipitate = "Cryoprecipitate";
        public static readonly string[] Components = { RedCells, WholeBlood, Platelets, Plasma, Cryoprecipitate };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        /// <summary>Number printed on the bag; unique within a hospital for each component.</summary>
        [Required, StringLength(50)]
        [Display(Name = "Bag number")]
        public string BagNumber { get; set; } = string.Empty;
        [Required, StringLength(5)]
        [Display(Name = "Blood group")]
        public string BloodGroup { get; set; } = string.Empty;
        [Required, StringLength(30)]
        public string Component { get; set; } = RedCells;
        [Display(Name = "Volume (ml)")]
        public int? VolumeMl { get; set; }
        /// <summary>Last day on which the bag may be used.</summary>
        [Display(Name = "Use by")]
        public DateTime ExpiresOn { get; set; }
        [StringLength(200)]
        public string Source { get; set; } = string.Empty;
        [Required, StringLength(20)]
        public string Status { get; set; } = Available;
        public int? ReservedForPatientId { get; set; }
        public Patient? ReservedForPatient { get; set; }
        public DateTime ReceivedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string ReceivedBy { get; set; } = string.Empty;
        [StringLength(500)]
        public string DiscardReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string DiscardedBy { get; set; } = string.Empty;
        public DateTime? DiscardedAt { get; set; }
    }

    /// <summary>The blood group of a patient, tested by the laboratory. It counts after a second person tested the same.</summary>
    public class BloodGroupTest
    {
        public const string Waiting = "Awaiting confirmation", Confirmed = "Confirmed", Different = "Results differ", Withdrawn = "Withdrawn";

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(50)]
        [Display(Name = "Sample number")]
        public string SampleNumber { get; set; } = string.Empty;
        [Required, StringLength(5)]
        [Display(Name = "Blood group")]
        public string BloodGroup { get; set; } = string.Empty;
        /// <summary>Negative, Positive or Not tested.</summary>
        [Required, StringLength(20)]
        [Display(Name = "Antibody screen")]
        public string AntibodyScreen { get; set; } = "Not tested";
        [Required, StringLength(30)]
        public string Status { get; set; } = Waiting;
        public DateTime TestedAt { get; set; } = DateTime.Now;
        [StringLength(450)]
        public string TestedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string TestedBy { get; set; } = string.Empty;
        [StringLength(5)]
        public string SecondBloodGroup { get; set; } = string.Empty;
        [StringLength(256)]
        public string ConfirmedBy { get; set; } = string.Empty;
        public DateTime? ConfirmedAt { get; set; }
        [StringLength(500)]
        public string WithdrawnReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string WithdrawnBy { get; set; } = string.Empty;
    }

    /// <summary>One bag tested against the blood of one patient.</summary>
    public class BloodCrossMatch : IHospitalScoped
    {
        public const string Compatible = "Compatible", Incompatible = "Incompatible";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int BloodUnitId { get; set; }
        public BloodUnit BloodUnit { get; set; } = null!;
        [Required, StringLength(50)]
        [Display(Name = "Sample number")]
        public string SampleNumber { get; set; } = string.Empty;
        [Display(Name = "Sample taken at")]
        public DateTime SampleTakenAt { get; set; }
        [Required, StringLength(20)]
        public string Result { get; set; } = string.Empty;
        public DateTime TestedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string TestedBy { get; set; } = string.Empty;
        public DateTime ValidUntil { get; set; }
        /// <summary>The bag was put back into the stock: this test no longer allows its issue.</summary>
        public DateTime? ReleasedAt { get; set; }
    }

    /// <summary>One bag given out for one patient, from the blood bank to the end of the transfusion.</summary>
    public class BloodTransfusion : IHospitalScoped
    {
        public const string Issued = "Issued", Running = "Running", Completed = "Completed", Stopped = "Stopped", Returned = "Returned";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int BloodUnitId { get; set; }
        public BloodUnit BloodUnit { get; set; } = null!;
        public int? BloodIssueId { get; set; }
        public BloodIssue? BloodIssue { get; set; }
        [Required, StringLength(20)]
        public string Status { get; set; } = Issued;
        public DateTime IssuedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string IssuedBy { get; set; } = string.Empty;
        /// <summary>Given out by a doctor without the usual tests, with this reason.</summary>
        public bool EmergencyRelease { get; set; }
        [StringLength(500)]
        public string EmergencyReason { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        [StringLength(256)]
        public string StartedBy { get; set; } = string.Empty;
        /// <summary>The second person of the bedside check.</summary>
        [StringLength(256)]
        public string CheckedBy { get; set; } = string.Empty;
        public DateTime? EndedAt { get; set; }
        [StringLength(256)]
        public string EndedBy { get; set; } = string.Empty;
        [Display(Name = "Volume given (ml)")]
        public int? VolumeGivenMl { get; set; }
        [StringLength(1000)]
        public string Notes { get; set; } = string.Empty;
    }

    /// <summary>A reaction of a patient to a transfusion and its investigation.</summary>
    public class TransfusionReaction : IHospitalScoped
    {
        public static readonly string[] Severities = { "Mild", "Moderate", "Severe", "Life-threatening" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int BloodTransfusionId { get; set; }
        public BloodTransfusion BloodTransfusion { get; set; } = null!;
        [Required, StringLength(20)]
        public string Severity { get; set; } = string.Empty;
        [Required, StringLength(1000)]
        public string Signs { get; set; } = string.Empty;
        [Required, StringLength(1000)]
        [Display(Name = "Action taken")]
        public string ActionTaken { get; set; } = string.Empty;
        [Display(Name = "Noticed at")]
        public DateTime NoticedAt { get; set; }
        [StringLength(256)]
        public string ReportedBy { get; set; } = string.Empty;
        public DateTime ReportedAt { get; set; } = DateTime.Now;
        /// <summary>Open or Closed.</summary>
        [Required, StringLength(20)]
        public string Status { get; set; } = "Open";
        [StringLength(2000)]
        public string Conclusion { get; set; } = string.Empty;
        [StringLength(256)]
        public string ClosedBy { get; set; } = string.Empty;
        public DateTime? ClosedAt { get; set; }
    }
}
