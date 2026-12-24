using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Models
{
    /// <summary>What a video consultation needs beside its appointment data: consent, presence, course and what the patient may read afterwards.</summary>
    public class VideoVisit
    {
        public int Id { get; set; }
        public int LiveConsultationSessionId { get; set; }
        public LiveConsultationSession Session { get; set; } = null!;
        public DateTime? ConsentAt { get; set; }
        [StringLength(2000)]
        public string ConsentText { get; set; } = string.Empty;
        public DateTime? PatientArrivedAt { get; set; }
        public DateTime? AdmittedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        [StringLength(256)]
        public string EndedBy { get; set; } = string.Empty;
        public int ConnectionProblems { get; set; }
        [StringLength(2000)]
        public string PatientSummary { get; set; } = string.Empty;
        public DateTime? SummaryReleasedAt { get; set; }
        [StringLength(256)]
        public string SummaryReleasedBy { get; set; } = string.Empty;
        public DateTime? FollowUpOn { get; set; }
        [StringLength(300)]
        public string StatusReason { get; set; } = string.Empty;
    }
}
