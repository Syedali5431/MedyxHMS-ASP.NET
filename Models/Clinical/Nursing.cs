using System.ComponentModel.DataAnnotations;

// Purpose: Nursing care of admitted patients: assignments, tasks, care plans, fluid balance and handovers.
// Nursing assessments and wound care are structured forms (ClinicalFormCatalog).
namespace MedyxHMS.Models
{
    /// <summary>The nurse responsible for an admitted patient during one shift.</summary>
    public class NurseAssignment
    {
        public int Id { get; set; }
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        [StringLength(450)]
        public string NurseUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string NurseName { get; set; } = string.Empty;
        public DateTime ShiftDate { get; set; } = DateTime.Today;
        /// <summary>Name of the roster shift (Morning, Evening, Night ...).</summary>
        [Required, StringLength(50)]
        public string ShiftName { get; set; } = string.Empty;
        [StringLength(256)]
        public string AssignedBy { get; set; } = string.Empty;
        public DateTime AssignedAt { get; set; } = DateTime.Now;
    }

    public class CareTask : IHospitalScoped
    {
        public const string Pending = "Pending";
        public const string Done = "Done";
        public const string Cancelled = "Cancelled";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Ipd;
        public int? EncounterId { get; set; }
        [Required, StringLength(300)]
        public string Title { get; set; } = string.Empty;
        [Display(Name = "Due at")]
        public DateTime DueAt { get; set; } = DateTime.Now.AddHours(1);
        /// <summary>Routine or Urgent.</summary>
        [StringLength(20)]
        public string Priority { get; set; } = "Routine";
        [StringLength(20)]
        public string Status { get; set; } = Pending;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string CompletedBy { get; set; } = string.Empty;
        public DateTime? CompletedAt { get; set; }
        [StringLength(1000)]
        public string Outcome { get; set; } = string.Empty;
        public bool IsOverdue(DateTime now) => Status == Pending && DueAt < now;
    }

    public class NursingCarePlan
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        [Required, StringLength(300)]
        public string Problem { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Goal { get; set; } = string.Empty;
        [Required, StringLength(2000)]
        public string Interventions { get; set; } = string.Empty;
        [Display(Name = "Review on")]
        public DateTime? ReviewDate { get; set; }
        /// <summary>Active, Goal met, Stopped.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Active";
        [StringLength(2000)]
        public string Evaluation { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class FluidRecord
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        /// <summary>Intake or Output.</summary>
        [Required, StringLength(10)]
        public string Direction { get; set; } = "Intake";
        [Required, StringLength(50)]
        [Display(Name = "Type")]
        public string FluidType { get; set; } = string.Empty;
        [Range(1, 10000)]
        [Display(Name = "Volume (ml)")]
        public int VolumeMl { get; set; }
        [StringLength(300)]
        public string Notes { get; set; } = string.Empty;
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public bool IsStruckOut { get; set; }
    }

    /// <summary>SBAR handover at the end of a shift or when the patient moves.</summary>
    public class ShiftHandover
    {
        public int Id { get; set; }
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>Shift or Transfer.</summary>
        [Required, StringLength(20)]
        [Display(Name = "Handover for")]
        public string HandoverType { get; set; } = "Shift";
        [Required, StringLength(2000)]
        public string Situation { get; set; } = string.Empty;
        [StringLength(2000)]
        public string Background { get; set; } = string.Empty;
        [StringLength(2000)]
        public string Assessment { get; set; } = string.Empty;
        [Required, StringLength(2000)]
        public string Recommendation { get; set; } = string.Empty;
        [StringLength(450)]
        public string FromUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string FromName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string AcceptedBy { get; set; } = string.Empty;
        public DateTime? AcceptedAt { get; set; }
    }
}
