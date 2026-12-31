using System.ComponentModel.DataAnnotations;

// Purpose: What is known about the beds of the coming days: expected discharges and planned admissions.
namespace MedyxHMS.Models
{
    /// <summary>The day a patient is expected to go home. A new estimate ends the one before; all are kept.</summary>
    public class DischargeEstimate
    {
        public int Id { get; set; }
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        public DateTime ExpectedOn { get; set; }
        [StringLength(300)] public string WaitsFor { get; set; } = string.Empty;
        public bool IsCurrent { get; set; } = true;
        [StringLength(256)] public string SetBy { get; set; } = string.Empty;
        public DateTime SetAt { get; set; } = DateTime.Now;
    }

    /// <summary>A patient who will come on a known day. No bed is kept: that is done with a reservation on the day.</summary>
    public class PlannedAdmission : IHospitalScoped
    {
        public const string Planned = "Planned", Arrived = "Arrived", Cancelled = "Cancelled";
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int WardId { get; set; }
        public Ward Ward { get; set; } = null!;
        public DateTime PlannedFor { get; set; }
        public int ExpectedNights { get; set; }
        [Required, StringLength(300)] public string Reason { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Status { get; set; } = Planned;
        [StringLength(256)] public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string ClosedBy { get; set; } = string.Empty;
        public DateTime? ClosedAt { get; set; }
        [StringLength(300)] public string CloseReason { get; set; } = string.Empty;
    }
}
