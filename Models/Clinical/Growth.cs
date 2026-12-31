using System.ComponentModel.DataAnnotations;

// Purpose: Growth of children: measurements, weeks at birth and the reference tables behind the percentile curves.
namespace MedyxHMS.Models
{
    /// <summary>One measurement of growth. A wrong one is struck out with a reason, never deleted.</summary>
    public class GrowthMeasurement
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public DateTime MeasuredOn { get; set; } = DateTime.Today;
        public decimal? WeightKg { get; set; }
        public decimal? LengthCm { get; set; }
        /// <summary>Measured lying down. The curves for lying and standing children are different.</summary>
        public bool Lying { get; set; }
        public decimal? HeadCm { get; set; }
        [StringLength(500)] public string Notes { get; set; } = string.Empty;
        [StringLength(256)] public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        public bool IsStruckOut { get; set; }
        [StringLength(300)] public string StrikeOutReason { get; set; } = string.Empty;
        [StringLength(256)] public string StruckOutBy { get; set; } = string.Empty;
    }

    /// <summary>Length of the pregnancy, for children born early. The newest entry counts.</summary>
    public class GestationRecord
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int Weeks { get; set; }
        public int Days { get; set; }
        [StringLength(256)] public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    /// <summary>A published growth reference. It draws curves only after a doctor of the hospital has approved it.</summary>
    public class GrowthReference
    {
        public const string Draft = "Draft", Approved = "Approved", Rejected = "Rejected", Ended = "Out of use";
        public int Id { get; set; }
        [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(500)] public string Source { get; set; } = string.Empty;
        [Required, StringLength(500)] public string RightToUse { get; set; } = string.Empty;
        public int FromMonths { get; set; }
        public int UntilMonths { get; set; }
        /// <summary>One line per value: measure;sex;age in months;L;M;S. Never changed.</summary>
        [Required] public string Data { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Status { get; set; } = Draft;
        [StringLength(450)] public string LoadedByUserId { get; set; } = string.Empty;
        [StringLength(256)] public string LoadedBy { get; set; } = string.Empty;
        public DateTime LoadedAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(500)] public string DecisionNote { get; set; } = string.Empty;
        [StringLength(256)] public string EndedBy { get; set; } = string.Empty;
        public DateTime? EndedAt { get; set; }
    }
}
