using System.ComponentModel.DataAnnotations;

// Purpose: A draft of a text written by the language model on the hospital's own computer. It is never part of the record:
// a doctor takes over single lines, changes them and saves the text as a note or report of their own.
namespace MedyxHMS.Models
{
    public class NoteDraft : IHospitalScoped
    {
        public const string Discharge = "Discharge", Progress = "Progress";
        public const string Writing = "Writing", Ready = "Ready", Failed = "Failed";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string Kind { get; set; } = Progress;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Writing;
        [StringLength(300)]
        public string Problem { get; set; } = string.Empty;
        [StringLength(100)]
        public string ModelName { get; set; } = string.Empty;
        /// <summary>The numbered entries of the record the draft was made from. Emptied after some days.</summary>
        public string FactsJson { get; set; } = string.Empty;
        /// <summary>The lines with the result of the checks. Emptied after some days.</summary>
        public string LinesJson { get; set; } = string.Empty;
        public int LinesOffered { get; set; }
        public int LinesLeftOut { get; set; }
        public int LinesTaken { get; set; }
        [StringLength(450)]
        public string RequestedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string RequestedBy { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? FinishedAt { get; set; }
        public DateTime? TakenAt { get; set; }
        /// <summary>What the doctor saved with it: ClinicalNote or DischargeSummary.</summary>
        [StringLength(40)]
        public string SavedAs { get; set; } = string.Empty;
        public int? SavedId { get; set; }
        /// <summary>The doctor changed the lines before saving.</summary>
        public bool WasChanged { get; set; }
        public DateTime? ClearedAt { get; set; }
    }
}
