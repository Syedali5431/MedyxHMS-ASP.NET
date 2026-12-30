using System.ComponentModel.DataAnnotations;

// Purpose: Messages between patients and the hospital, and the access of parents and carers to the portal of a patient.
namespace MedyxHMS.Models
{
    /// <summary>One subject a patient, or a carer for the patient, talks about with the hospital.</summary>
    public class PatientConversation : IHospitalScoped
    {
        public const string Open = "Open", Answered = "Answered", Closed = "Closed";
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(50)] public string Topic { get; set; } = string.Empty;
        [Required, StringLength(200)] public string Subject { get; set; } = string.Empty;
        /// <summary>The account that writes with the hospital: the patient or a carer. Another carer does not see the conversation.</summary>
        [Required, StringLength(450)] public string WithUserId { get; set; } = string.Empty;
        [StringLength(256)] public string WithName { get; set; } = string.Empty;
        public bool WithCarer { get; set; }
        [Required, StringLength(20)] public string Status { get; set; } = Open;
        public DateTime StartedAt { get; set; } = DateTime.Now;
        public DateTime LastAt { get; set; } = DateTime.Now;
        /// <summary>Time of the oldest message without an answer.</summary>
        public DateTime? WaitingSince { get; set; }
        public DateTime? OverdueToldAt { get; set; }
        [StringLength(450)] public string TakenByUserId { get; set; } = string.Empty;
        [StringLength(256)] public string TakenBy { get; set; } = string.Empty;
        public ICollection<PatientMessage> Messages { get; set; } = new List<PatientMessage>();
    }

    /// <summary>One message. Never changed or deleted. A note is for the staff only.</summary>
    public class PatientMessage
    {
        public const string FromPatient = "Patient", FromStaff = "Staff", Note = "Note";
        public int Id { get; set; }
        public int PatientConversationId { get; set; }
        public PatientConversation PatientConversation { get; set; } = null!;
        /// <summary>Also here, so that the message moves and is handed out together with the record of the patient.</summary>
        public int PatientId { get; set; }
        [Required, StringLength(10)] public string Kind { get; set; } = FromPatient;
        [Required, StringLength(4000)] public string Body { get; set; } = string.Empty;
        [StringLength(450)] public string SenderUserId { get; set; } = string.Empty;
        [StringLength(256)] public string SenderName { get; set; } = string.Empty;
        public DateTime SentAt { get; set; } = DateTime.Now;
        /// <summary>First time the other side opened it.</summary>
        public DateTime? ReadAt { get; set; }
        [StringLength(256)] public string ReadBy { get; set; } = string.Empty;
    }

    /// <summary>The hospital lets a parent or carer open the portal of a patient, for some parts and until a day.</summary>
    public class PortalAccess
    {
        public const string Parent = "Parent of a child", ChildGuardian = "Guardian of a child", Agreement = "Agreement of the patient", Order = "Court or guardianship order";
        public static readonly string[] Bases = { Parent, ChildGuardian, Agreement, Order };
        public const string Appointments = "Appointments", Records = "Records", Bills = "Bills", Messages = "Messages";

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(450)] public string CarerUserId { get; set; } = string.Empty;
        [StringLength(256)] public string CarerName { get; set; } = string.Empty;
        [Required, StringLength(40)] public string Basis { get; set; } = string.Empty;
        /// <summary>Which documents were seen and who checked them.</summary>
        [Required, StringLength(500)] public string Evidence { get; set; } = string.Empty;
        public bool MayAppointments { get; set; }
        public bool MayRecords { get; set; }
        public bool MayBills { get; set; }
        public bool MayMessages { get; set; }
        [StringLength(256)] public string GrantedBy { get; set; } = string.Empty;
        public DateTime GrantedAt { get; set; } = DateTime.Now;
        public DateTime EndsAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        [StringLength(256)] public string EndedBy { get; set; } = string.Empty;
        [StringLength(500)] public string EndReason { get; set; } = string.Empty;

        public bool ForChild => Basis is Parent or ChildGuardian;
        public bool May(string part) => part switch { Appointments => MayAppointments, Records => MayRecords, Bills => MayBills, Messages => MayMessages, _ => false };
        public IEnumerable<string> Parts => new[] { Appointments, Records, Bills, Messages }.Where(May);
    }
}
