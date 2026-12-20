using System.ComponentModel.DataAnnotations;

// Purpose: The patient's own choices, requests about personal data and the register of data breaches.
namespace MedyxHMS.Models
{
    /// <summary>What a patient wants to be told about. Without a record everything is on except e-mail.</summary>
    public class PatientPreference
    {
        public int Id { get; set; }
        [Required, StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        [Display(Name = "Also tell me by e-mail that there is something new (without medical details)")]
        public bool EmailNotifications { get; set; }
        [Display(Name = "Remind me the day before an appointment")]
        public bool AppointmentReminders { get; set; } = true;
        [Display(Name = "Invoices and payments")]
        public bool BillNotifications { get; set; } = true;
        [Display(Name = "Test results, documents and notes")]
        public bool TestResultNotifications { get; set; } = true;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

    /// <summary>A patient asks to see or correct their data, or complains about how it was handled. Answered within 30 days.</summary>
    public class PrivacyRequest
    {
        public const int DaysToAnswer = 30;
        public static readonly string[] Kinds = { "See my information", "Correct my information", "Privacy complaint", "Other privacy question" };
        public static readonly string[] Statuses = { "New", "In progress", "Answered", "Refused with reasons" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(60)]
        public string Kind { get; set; } = Kinds[0];
        [Required, StringLength(3000)]
        public string Details { get; set; } = string.Empty;
        [Required, StringLength(30)]
        public string Status { get; set; } = "New";
        public DateTime ReceivedAt { get; set; } = DateTime.Now;
        public DateTime DueAt { get; set; } = DateTime.Today.AddDays(DaysToAnswer);
        [StringLength(3000)]
        public string Answer { get; set; } = string.Empty;
        [StringLength(150)]
        public string AnsweredBy { get; set; } = string.Empty;
        public DateTime? AnsweredAt { get; set; }
        public bool IsOpen => Status is "New" or "In progress";
    }

    /// <summary>
    /// One suspected or confirmed data breach. In Australia the assessment must be finished within 30 days and, when serious
    /// harm is likely, the regulator (OAIC) and the people concerned are told as soon as possible. People decide; this only records.
    /// </summary>
    public class DataBreach
    {
        public const int DaysToAssess = 30;
        public static readonly string[] HarmChoices = { "Not yet decided", "Serious harm likely", "Serious harm unlikely" };

        public int Id { get; set; }
        [Required, StringLength(200)]
        [Display(Name = "Short title")]
        public string Title { get; set; } = string.Empty;
        [Display(Name = "Found on")]
        public DateTime FoundAt { get; set; } = DateTime.Now;
        [Required, StringLength(4000)]
        [Display(Name = "What happened")]
        public string Description { get; set; } = string.Empty;
        [StringLength(1000)]
        [Display(Name = "Which information is concerned")]
        public string DataInvolved { get; set; } = string.Empty;
        [Range(0, 10_000_000)]
        [Display(Name = "Number of people concerned (0 = not known)")]
        public int PeopleConcerned { get; set; }
        [StringLength(4000)]
        [Display(Name = "What was done to stop it and to limit the harm")]
        public string Containment { get; set; } = string.Empty;
        [Required, StringLength(30)]
        [Display(Name = "Assessment")]
        public string Harm { get; set; } = HarmChoices[0];
        [StringLength(4000)]
        [Display(Name = "Reasons for the assessment")]
        public string Reasons { get; set; } = string.Empty;
        [Display(Name = "Regulator told on")]
        public DateTime? RegulatorToldAt { get; set; }
        [Display(Name = "People concerned told on")]
        public DateTime? PeopleToldAt { get; set; }
        [StringLength(4000)]
        [Display(Name = "What will prevent it from happening again")]
        public string Prevention { get; set; } = string.Empty;
        [StringLength(150)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime? ClosedAt { get; set; }

        public DateTime AssessBy => FoundAt.Date.AddDays(DaysToAssess);
        public bool MustTell => Harm == HarmChoices[1] && (RegulatorToldAt == null || PeopleToldAt == null);
    }
}
