using System.ComponentModel.DataAnnotations;

// Purpose: One person, one record. Which records were put together, by whom and why, and which similar records belong to
// different people. Rules: Services/Clinical/PatientIdentityService.cs.
namespace MedyxHMS.Models
{
    /// <summary>Two records of the same person put together. The old record stays in the database, closed, and points to the kept one.</summary>
    public class PatientMerge
    {
        public int Id { get; set; }
        /// <summary>The record that is used from now on. When that one is merged later, this points to the newest record.</summary>
        public int KeptPatientId { get; set; }
        public Patient KeptPatient { get; set; } = null!;
        public int RemovedPatientId { get; set; }
        public Patient RemovedPatient { get; set; } = null!;
        /// <summary>Patient number of the closed record: it is on old papers and wristbands.</summary>
        [Required, StringLength(100)]
        public string RemovedNumber { get; set; } = string.Empty;
        [Required, StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        /// <summary>Ids of the moved records per kind, so that a wrong merge can be taken back.</summary>
        public string MovedJson { get; set; } = "{}";
        /// <summary>Fields of the kept record that were changed, with the value before and after.</summary>
        public string ChangedJson { get; set; } = "[]";
        public int MovedCount { get; set; }
        /// <summary>Portal account of the closed record that was switched off, because the kept record has its own.</summary>
        [StringLength(450)]
        public string ClosedUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string MergedBy { get; set; } = string.Empty;
        public DateTime MergedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string UndoneBy { get; set; } = string.Empty;
        public DateTime? UndoneAt { get; set; }
        [StringLength(500)]
        public string UndoReason { get; set; } = string.Empty;
    }

    /// <summary>Two similar records that belong to different people, for example twins. The pair is not suggested again.</summary>
    public class NotSamePatient
    {
        public int Id { get; set; }
        /// <summary>The smaller id of the two.</summary>
        public int FirstPatientId { get; set; }
        public Patient FirstPatient { get; set; } = null!;
        public int SecondPatientId { get; set; }
        public Patient SecondPatient { get; set; } = null!;
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime DecidedAt { get; set; } = DateTime.Now;
    }
}
