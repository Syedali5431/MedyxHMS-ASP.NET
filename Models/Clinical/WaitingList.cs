using System.ComponentModel.DataAnnotations;

// Purpose: The waiting list for appointments, the free times offered from it, the patient's choice about SMS and the SMS sent.
namespace MedyxHMS.Models
{
    /// <summary>A patient who waits for an appointment in a department, with one doctor or with any doctor of it.</summary>
    public class WaitingListEntry : IHospitalScoped
    {
        public const string Waiting = "Waiting", Offered = "Offered", Booked = "Booked", Removed = "Removed";
        /// <summary>From the most to the least urgent. These are words of the hospital, not an official classification.</summary>
        public static readonly string[] Urgencies = { "Urgent", "Soon", "Routine" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        public int? DoctorId { get; set; }
        public Doctor? Doctor { get; set; }
        [Required, StringLength(20)] public string Urgency { get; set; } = "Routine";
        /// <summary>The latest day the referring or treating doctor has named.</summary>
        public DateTime? SeeBy { get; set; }
        [Required, StringLength(500)] public string Reason { get; set; } = string.Empty;
        /// <summary>When the patient can come, for example "only in the morning".</summary>
        [StringLength(300)] public string Availability { get; set; } = string.Empty;
        public bool ShortNotice { get; set; }
        [Required, StringLength(20), ConcurrencyCheck] public string Status { get; set; } = Waiting;
        [StringLength(256)] public string AddedBy { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; } = DateTime.Now;
        public DateTime ChangedAt { get; set; } = DateTime.Now;
        public DateTime? ClosedAt { get; set; }
        [StringLength(500)] public string CloseReason { get; set; } = string.Empty;
        public int? AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }
        public ICollection<WaitingListOffer> Offers { get; set; } = new List<WaitingListOffer>();
        public ICollection<WaitingListEvent> Events { get; set; } = new List<WaitingListEvent>();

        public bool IsOpen => Status is Waiting or Offered;
        public bool IsLate => IsOpen && SeeBy < DateTime.Today;
        public int DaysWaited => Math.Max(0, ((ClosedAt ?? DateTime.Now).Date - AddedAt.Date).Days);
    }

    /// <summary>A free time offered to one patient. Until the answer is due nobody else can book it.</summary>
    public class WaitingListOffer
    {
        public const string Open = "Open", Accepted = "Accepted", Declined = "Declined", Expired = "Expired", Withdrawn = "Withdrawn";
        public int Id { get; set; }
        public int WaitingListEntryId { get; set; }
        public WaitingListEntry WaitingListEntry { get; set; } = null!;
        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
        public DateTime StartsAt { get; set; }
        public DateTime AnswerBy { get; set; }
        [Required, StringLength(20), ConcurrencyCheck] public string Status { get; set; } = Open;
        [StringLength(256)] public string OfferedBy { get; set; } = string.Empty;
        public DateTime OfferedAt { get; set; } = DateTime.Now;
        /// <summary>Why another patient was before this one and did not get the offer.</summary>
        [StringLength(500)] public string PassedOverReason { get; set; } = string.Empty;
        [StringLength(100)] public string ToldBy { get; set; } = string.Empty;
        public DateTime? AnsweredAt { get; set; }
        [StringLength(256)] public string AnsweredBy { get; set; } = string.Empty;
        [StringLength(500)] public string AnswerNote { get; set; } = string.Empty;
    }

    /// <summary>What happened to an entry, in words. Never changed.</summary>
    public class WaitingListEvent
    {
        public int Id { get; set; }
        public int WaitingListEntryId { get; set; }
        public WaitingListEntry WaitingListEntry { get; set; } = null!;
        public DateTime At { get; set; } = DateTime.Now;
        [StringLength(256)] public string By { get; set; } = string.Empty;
        [Required, StringLength(1000)] public string Text { get; set; } = string.Empty;
    }

    /// <summary>What the patient said about SMS. Every answer is a new row and the last one counts. Without an answer no SMS is sent.</summary>
    public class PatientSmsChoice
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public bool Allowed { get; set; }
        [Required, StringLength(100)] public string How { get; set; } = string.Empty;
        [StringLength(256)] public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
    }

    /// <summary>One SMS about an appointment or an offer. The key makes sure that it is sent once only.</summary>
    public class AppointmentSms : IHospitalScoped
    {
        public const string Sending = "Sending", Sent = "Sent", Failed = "Failed";
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(80)] public string MessageKey { get; set; } = string.Empty;
        [Required, StringLength(30)] public string Kind { get; set; } = string.Empty;
        public DateTime AppointmentAt { get; set; }
        [Required, StringLength(20)] public string Status { get; set; } = Sending;
        public int Attempts { get; set; }
        public DateTime LastTriedAt { get; set; } = DateTime.Now;
    }
}
