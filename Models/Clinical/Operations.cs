using System.ComponentModel.DataAnnotations;

// Purpose: Hospital operations: bed flow, theatre teams, laboratory quality control, imaging workflow, claim history,
// procurement, stock transfers, staff roster, infection surveillance and specialist programmes.
namespace MedyxHMS.Models
{
    // ── Beds ─────────────────────────────────────────────────────
    public class BedReservation
    {
        public int Id { get; set; }
        public int BedId { get; set; }
        public Bed Bed { get; set; } = null!;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Display(Name = "Keep until")]
        public DateTime ReservedUntil { get; set; } = DateTime.Now.AddHours(4);
        [Required, StringLength(300)]
        public string Reason { get; set; } = string.Empty;
        /// <summary>Active, Used, Cancelled, Expired.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Active";
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    /// <summary>History of a bed: assigned, transferred, released, cleaned, blocked, reserved.</summary>
    public class BedEvent
    {
        public int Id { get; set; }
        public int BedId { get; set; }
        public Bed Bed { get; set; } = null!;
        public int? PatientId { get; set; }
        [StringLength(30)]
        public string EventType { get; set; } = string.Empty;
        [StringLength(500)]
        public string Details { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; } = DateTime.Now;
    }

    // ── Operation theatre ────────────────────────────────────────
    public class SurgicalTeamMember
    {
        public static readonly string[] Roles = { "Assistant surgeon", "Anaesthetist", "Scrub nurse", "Circulating nurse", "Technician", "Other" };

        public int Id { get; set; }
        public int OTScheduleId { get; set; }
        public OTSchedule OTSchedule { get; set; } = null!;
        [Required, StringLength(40)]
        public string TeamRole { get; set; } = string.Empty;
        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;
    }

    // ── Laboratory ───────────────────────────────────────────────
    /// <summary>One quality-control run. The run is rejected when it is more than 3 SD from the target mean.</summary>
    public class LabQcRun : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [Display(Name = "Test")]
        public int LabTestId { get; set; }
        public LabTest LabTest { get; set; } = null!;
        [Required, StringLength(40)]
        [Display(Name = "Control level")]
        public string ControlLevel { get; set; } = "Normal";
        [Required, StringLength(60)]
        [Display(Name = "Lot number")]
        public string LotNumber { get; set; } = string.Empty;
        [Display(Name = "Target mean")]
        public decimal TargetMean { get; set; }
        [Display(Name = "Standard deviation")]
        public decimal StandardDeviation { get; set; }
        [Display(Name = "Measured value")]
        public decimal MeasuredValue { get; set; }
        public DateTime RunAt { get; set; } = DateTime.Now;
        [StringLength(100)]
        public string Analyser { get; set; } = string.Empty;
        /// <summary>In control, Warning (over 2 SD), Rejected (over 3 SD).</summary>
        [StringLength(20)]
        public string Outcome { get; set; } = string.Empty;
        [StringLength(1000)]
        [Display(Name = "Corrective action")]
        public string CorrectiveAction { get; set; } = string.Empty;
        [StringLength(256)]
        public string PerformedBy { get; set; } = string.Empty;
        public decimal ZScore => StandardDeviation == 0 ? 0 : Math.Round((MeasuredValue - TargetMean) / StandardDeviation, 2);
    }

    // ── Radiology ────────────────────────────────────────────────
    /// <summary>Scheduling, workflow, PACS link and report authorisation of one imaging order.</summary>
    public class ImagingStudy : IHospitalScoped
    {
        public static readonly string[] Steps = { "Requested", "Scheduled", "Arrived", "In progress", "Images acquired", "Reported", "Authorised" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int RadiologyResultId { get; set; }
        public RadiologyResult RadiologyResult { get; set; } = null!;
        [StringLength(30)]
        public string WorkflowStatus { get; set; } = "Requested";
        public DateTime? ScheduledAt { get; set; }
        [StringLength(60)]
        public string Room { get; set; } = string.Empty;
        /// <summary>DICOM study identifier, found in the PACS by accession (order) number or typed in.</summary>
        [StringLength(64)]
        [Display(Name = "Study Instance UID")]
        public string StudyInstanceUid { get; set; } = string.Empty;
        [StringLength(256)]
        public string AuthorisedBy { get; set; } = string.Empty;
        public DateTime? AuthorisedAt { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string UpdatedBy { get; set; } = string.Empty;
    }

    // ── Insurance claims ─────────────────────────────────────────
    public class TpaClaimEvent
    {
        public int Id { get; set; }
        public int TpaClaimId { get; set; }
        public TpaClaim TpaClaim { get; set; } = null!;
        [StringLength(30)]
        public string Status { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; } = DateTime.Now;
    }

    // ── Procurement ──────────────────────────────────────────────
    public class PurchaseRequest : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        [StringLength(30)]
        public string RequestNumber { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string Department { get; set; } = string.Empty;
        [Display(Name = "Needed by")]
        public DateTime NeededBy { get; set; } = DateTime.Today.AddDays(7);
        [Required, StringLength(1000)]
        public string Reason { get; set; } = string.Empty;
        /// <summary>Submitted, Approved, Rejected, Ordered, Cancelled.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Submitted";
        [StringLength(450)]
        public string RequestedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string RequestedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(500)]
        public string DecisionNote { get; set; } = string.Empty;
        public ICollection<PurchaseRequestItem> Items { get; set; } = new List<PurchaseRequestItem>();
    }

    public class PurchaseRequestItem
    {
        public int Id { get; set; }
        public int PurchaseRequestId { get; set; }
        public PurchaseRequest PurchaseRequest { get; set; } = null!;
        public int? InventoryItemId { get; set; }
        public InventoryItem? InventoryItem { get; set; }
        [Required, StringLength(200)]
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
    }

    /// <summary>
    /// An order sent to a vendor. When the goods arrive with their invoice a purchase bill is created from the order;
    /// the existing purchase-bill flow then receives the stock and pays the vendor, so stock is only counted once.
    /// </summary>
    public class PurchaseOrder : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        [StringLength(30)]
        public string OrderNumber { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public Vendor Vendor { get; set; } = null!;
        public int? PurchaseRequestId { get; set; }
        public PurchaseRequest? PurchaseRequest { get; set; }
        [Display(Name = "Expected delivery")]
        public DateTime ExpectedDate { get; set; } = DateTime.Today.AddDays(7);
        /// <summary>Open, Billed, Cancelled.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Open";
        public decimal TotalAmount { get; set; }
        [StringLength(1000)]
        public string Notes { get; set; } = string.Empty;
        public int? PurchaseBillId { get; set; }
        public PurchaseBill? PurchaseBill { get; set; }
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
    }

    public class PurchaseOrderItem
    {
        public int Id { get; set; }
        public int PurchaseOrderId { get; set; }
        public PurchaseOrder PurchaseOrder { get; set; } = null!;
        public int? InventoryItemId { get; set; }
        public InventoryItem? InventoryItem { get; set; }
        [Required, StringLength(200)]
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    /// <summary>Stock moved from one hospital's store to another's; writes an OUT and an IN inventory transaction.</summary>
    public class StockTransfer
    {
        public int Id { get; set; }
        [StringLength(30)]
        public string TransferNumber { get; set; } = string.Empty;
        public int FromHospitalId { get; set; }
        public int ToHospitalId { get; set; }
        public int FromItemId { get; set; }
        public int ToItemId { get; set; }
        [StringLength(200)]
        public string ItemName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // ── Staff roster ─────────────────────────────────────────────
    public class RosterShift
    {
        public int Id { get; set; }
        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;
        [Display(Name = "Starts")]
        public TimeSpan StartTime { get; set; }
        [Display(Name = "Ends")]
        public TimeSpan EndTime { get; set; }
        public bool IsActive { get; set; } = true;
        public bool CrossesMidnight => EndTime <= StartTime;
        public string Display => $"{Name} ({StartTime:hh\\:mm}–{EndTime:hh\\:mm})";
    }

    /// <summary>One person on one shift. StaffName is kept so old rosters stay readable after someone leaves.</summary>
    public class RosterEntry : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        // No foreign key: Staff ids differ in length between older and newer databases.
        [Required, StringLength(450)]
        [Display(Name = "Staff member")]
        public string StaffId { get; set; } = string.Empty;
        [StringLength(256)]
        public string StaffName { get; set; } = string.Empty;
        public DateTime ShiftDate { get; set; }
        public int RosterShiftId { get; set; }
        public RosterShift RosterShift { get; set; } = null!;
        [StringLength(100)]
        public string Department { get; set; } = string.Empty;
        [StringLength(300)]
        public string Notes { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // ── Clinical quality ─────────────────────────────────────────
    public class InfectionCase : IHospitalScoped
    {
        public static readonly string[] InfectionTypes =
            { "Surgical site", "Bloodstream", "Urinary tract", "Respiratory", "Gastrointestinal", "Skin / soft tissue", "Other" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(50)]
        [Display(Name = "Infection type")]
        public string InfectionType { get; set; } = string.Empty;
        [StringLength(200)]
        public string Organism { get; set; } = string.Empty;
        [Display(Name = "Detected on")]
        public DateTime DetectedOn { get; set; } = DateTime.Today;
        /// <summary>Hospital acquired, Present on arrival, Under investigation. Chosen by the infection-control team.</summary>
        [Required, StringLength(30)]
        public string Origin { get; set; } = "Under investigation";
        [Display(Name = "Isolation needed")]
        public bool IsolationRequired { get; set; }
        [StringLength(2000)]
        public string Notes { get; set; } = string.Empty;
        /// <summary>Open or Closed.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Open";
        public DateTime? ClosedOn { get; set; }
        [StringLength(256)]
        public string ReportedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }

    // ── Specialist programmes ────────────────────────────────────
    /// <summary>A patient's course of care in a specialist service; its forms, orders, notes and charges hang from it.</summary>
    public class SpecialtyCase : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [StringLength(30)]
        public string CaseNumber { get; set; } = string.Empty;
        /// <summary>Key from SpecialtyCatalog (oncology, maternity ...).</summary>
        [Required, StringLength(40)]
        public string Specialty { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(300)]
        [Display(Name = "Diagnosis / reason")]
        public string Reason { get; set; } = string.Empty;
        [Display(Name = "Lead clinician")]
        public int? DoctorId { get; set; }
        public Doctor? Doctor { get; set; }
        [Display(Name = "Opened on")]
        public DateTime OpenedOn { get; set; } = DateTime.Today;
        [Display(Name = "Next review")]
        public DateTime? NextReviewOn { get; set; }
        /// <summary>Active or Closed.</summary>
        [StringLength(20)]
        public string Status { get; set; } = "Active";
        public DateTime? ClosedOn { get; set; }
        [StringLength(1000)]
        public string CloseSummary { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
