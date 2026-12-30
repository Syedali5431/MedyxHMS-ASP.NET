using System.ComponentModel.DataAnnotations;

// Purpose: Order sets: orders that belong together, written by one doctor and approved by another. The content of an
// approved version never changes; a change is a new version. Every placement keeps what was ordered and what was left out.
namespace MedyxHMS.Models
{
    /// <summary>A set as the hospital knows it. The hospital writes its own sets; the application ships none.</summary>
    public class OrderSet : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        /// <summary>Who switched the set off or on last, and why.</summary>
        [StringLength(256)]
        public string SwitchedBy { get; set; } = string.Empty;
        public DateTime? SwitchedAt { get; set; }
        [StringLength(500)]
        public string SwitchReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ICollection<OrderSetVersion> Versions { get; set; } = new List<OrderSetVersion>();
    }

    public class OrderSetVersion
    {
        public const string Draft = "Draft";
        public const string Waiting = "Awaiting approval";
        public const string Approved = "Approved";
        public const string Replaced = "Replaced";
        public const string Withdrawn = "Withdrawn";

        public int Id { get; set; }
        public int OrderSetId { get; set; }
        public OrderSet OrderSet { get; set; } = null!;
        public int VersionNumber { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Draft;
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;
        /// <summary>For which patients the set is meant, and for which not.</summary>
        [StringLength(1000)]
        public string Purpose { get; set; } = string.Empty;
        [StringLength(500)]
        public string SourceReference { get; set; } = string.Empty;
        [StringLength(500)]
        public string ChangeReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        /// <summary>User ids of everybody who wrote on this version, each between semicolons. None of them can approve it.</summary>
        [StringLength(4000)]
        public string WriterIds { get; set; } = ";";
        [StringLength(256)]
        public string SubmittedBy { get; set; } = string.Empty;
        public DateTime? SubmittedAt { get; set; }
        [StringLength(450)]
        public string DecidedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        /// <summary>What was checked at the approval, or why the version was sent back or withdrawn.</summary>
        [StringLength(1000)]
        public string DecisionNote { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
        public DateTime? ReviewNoticeAt { get; set; }
        public ICollection<OrderSetLine> Lines { get; set; } = new List<OrderSetLine>();
    }

    /// <summary>One order of the set. The types are those of ClinicalOrder.</summary>
    public class OrderSetLine
    {
        public int Id { get; set; }
        public int OrderSetVersionId { get; set; }
        public OrderSetVersion OrderSetVersion { get; set; } = null!;
        public int Position { get; set; }
        [StringLength(20)]
        public string OrderType { get; set; } = ClinicalOrder.Laboratory;
        [StringLength(20)]
        public string Priority { get; set; } = "Routine";
        /// <summary>Ticked when the set is opened. Otherwise the clinician has to choose the line.</summary>
        public bool IsPreselected { get; set; } = true;
        /// <summary>Advice of the authors for this line, for example when to leave it out.</summary>
        [StringLength(500)]
        public string Advice { get; set; } = string.Empty;
        public int? LabTestId { get; set; }
        public LabTest? LabTest { get; set; }
        public int? RadiologyTestId { get; set; }
        public RadiologyTest? RadiologyTest { get; set; }
        /// <summary>Procedure lines only.</summary>
        [StringLength(300)]
        public string Description { get; set; } = string.Empty;
        public int? MedicineId { get; set; }
        public Medicine? Medicine { get; set; }
        /// <summary>Empty: the dose has to be decided for each patient.</summary>
        [StringLength(100)]
        public string Dose { get; set; } = string.Empty;
        [StringLength(30)]
        public string Route { get; set; } = string.Empty;
        [StringLength(60)]
        public string Frequency { get; set; } = string.Empty;
        [StringLength(200)]
        public string ScheduleTimes { get; set; } = string.Empty;
        public bool IsPrn { get; set; }
        /// <summary>Days after the start at which the medicine ends; null: until it is stopped.</summary>
        public int? DurationDays { get; set; }
        [StringLength(500)]
        public string Instructions { get; set; } = string.Empty;
    }

    /// <summary>A set placed for one patient.</summary>
    public class OrderSetUse : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int OrderSetVersionId { get; set; }
        public OrderSetVersion OrderSetVersion { get; set; } = null!;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [StringLength(20)]
        public string EncounterType { get; set; } = EncounterTypes.Chart;
        public int? EncounterId { get; set; }
        [StringLength(1000)]
        public string ClinicalReason { get; set; } = string.Empty;
        [StringLength(450)]
        public string PlacedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string PlacedBy { get; set; } = string.Empty;
        public DateTime PlacedAt { get; set; } = DateTime.Now;
        /// <summary>Made when the page is opened: the same page can place its orders once only.</summary>
        public Guid FormKey { get; set; }
        public ICollection<OrderSetUseLine> Lines { get; set; } = new List<OrderSetUseLine>();
    }

    public class OrderSetUseLine
    {
        public int Id { get; set; }
        public int OrderSetUseId { get; set; }
        public OrderSetUse OrderSetUse { get; set; } = null!;
        public int OrderSetLineId { get; set; }
        public OrderSetLine OrderSetLine { get; set; } = null!;
        /// <summary>Null: the line was left out.</summary>
        public int? ClinicalOrderId { get; set; }
        public ClinicalOrder? ClinicalOrder { get; set; }
        /// <summary>What the clinician ordered differently from the set.</summary>
        [StringLength(1000)]
        public string Changes { get; set; } = string.Empty;
    }
}
