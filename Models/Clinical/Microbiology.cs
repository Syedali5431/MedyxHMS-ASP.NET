using System.ComponentModel.DataAnnotations;

// Purpose: Microbiology: the culture of one laboratory sample, the organisms found in it, how they react to antibiotics, and the
// lists of the hospital behind it. The program ships no organisms, antibiotics or alert rules; the hospital enters its own.
namespace MedyxHMS.Models
{
    /// <summary>An organism the laboratory of this hospital reports.</summary>
    public class MicroOrganism : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
        [StringLength(100)] public string GroupName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    /// <summary>An antibiotic the laboratory tests. Its medicines are the ones of the pharmacy that hold it.</summary>
    public class Antibiotic : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
        [StringLength(100)] public string GroupName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public ICollection<AntibioticMedicine> Medicines { get; set; } = new List<AntibioticMedicine>();
    }

    public class AntibioticMedicine
    {
        public int Id { get; set; }
        public int AntibioticId { get; set; }
        public Antibiotic Antibiotic { get; set; } = null!;
        public int MedicineId { get; set; }
        public Medicine Medicine { get; set; } = null!;
        [StringLength(256)] public string LinkedBy { get; set; } = string.Empty;
        public DateTime LinkedAt { get; set; } = DateTime.Now;
    }

    /// <summary>What infection control wants to be told: an organism, or an organism that is resistant to one antibiotic.
    /// Written by one person and approved by another.</summary>
    public class CultureAlertRule : IHospitalScoped
    {
        public const string Waiting = "Awaiting approval", Active = "Active", Off = "Switched off";
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
        public int MicroOrganismId { get; set; }
        public MicroOrganism MicroOrganism { get; set; } = null!;
        /// <summary>Empty: the organism alone is enough.</summary>
        public int? AntibioticId { get; set; }
        public Antibiotic? Antibiotic { get; set; }
        public bool IsolationAdvised { get; set; }
        /// <summary>The doctor has to answer a critical alert.</summary>
        public bool IsUrgent { get; set; }
        [Required, StringLength(300)] public string SourceReference { get; set; } = string.Empty;
        [StringLength(20)] public string Status { get; set; } = Waiting;
        [StringLength(450)] public string WrittenById { get; set; } = string.Empty;
        [StringLength(256)] public string WrittenBy { get; set; } = string.Empty;
        public DateTime WrittenAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string ApprovedBy { get; set; } = string.Empty;
        public DateTime? ApprovedAt { get; set; }
        [StringLength(500)] public string OffReason { get; set; } = string.Empty;
    }

    /// <summary>The culture of one sample as the laboratory works on it. What others read is the last CultureRelease.</summary>
    public class CultureReport : IHospitalScoped
    {
        public const string InWork = "In work", Final = "Final";
        public const string NotRead = "", NoGrowth = "No growth", Growth = "Growth", Mixed = "Mixed growth";
        public static readonly string[] Growths = { NoGrowth, Growth, Mixed };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int LabResultId { get; set; }
        public LabResult LabResult { get; set; } = null!;
        /// <summary>Where on the body the sample was taken.</summary>
        [StringLength(200)] public string Site { get; set; } = string.Empty;
        [StringLength(2000)] public string Microscopy { get; set; } = string.Empty;
        [StringLength(20)] public string GrowthResult { get; set; } = NotRead;
        [StringLength(2000)] public string Comment { get; set; } = string.Empty;
        [StringLength(20)] public string Stage { get; set; } = InWork;
        public DateTime StartedAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string ChangedBy { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; } = DateTime.Now;
        public ICollection<CultureIsolate> Isolates { get; set; } = new List<CultureIsolate>();
        public ICollection<CultureRelease> Releases { get; set; } = new List<CultureRelease>();
    }

    public class CultureIsolate
    {
        public const string Significant = "Significant", Contamination = "Colonisation or contamination", NotDecided = "Not decided";
        public static readonly string[] Meanings = { NotDecided, Significant, Contamination };

        public int Id { get; set; }
        public int CultureReportId { get; set; }
        public CultureReport CultureReport { get; set; } = null!;
        public int Number { get; set; }
        public int MicroOrganismId { get; set; }
        public MicroOrganism MicroOrganism { get; set; } = null!;
        [StringLength(100)] public string Quantity { get; set; } = string.Empty;
        [StringLength(40)] public string Meaning { get; set; } = NotDecided;
        [StringLength(1000)] public string Comment { get; set; } = string.Empty;
        public ICollection<CultureSensitivity> Sensitivities { get; set; } = new List<CultureSensitivity>();

        // ── Infection control ──
        /// <summary>Names of the alert rules that apply to the reported result; empty when there are none.</summary>
        [StringLength(1000)] public string AlertText { get; set; } = string.Empty;
        public bool IsolationAdvised { get; set; }
        public DateTime? AlertedAt { get; set; }
        public int? InfectionCaseId { get; set; }
        public InfectionCase? InfectionCase { get; set; }
        [StringLength(500)] public string NoCaseReason { get; set; } = string.Empty;
        [StringLength(256)] public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
    }

    public class CultureSensitivity
    {
        public const string Sensitive = "S", Intermediate = "I", Resistant = "R";
        public int Id { get; set; }
        public int CultureIsolateId { get; set; }
        public CultureIsolate CultureIsolate { get; set; } = null!;
        public int AntibioticId { get; set; }
        public Antibiotic Antibiotic { get; set; } = null!;
        [StringLength(1)] public string Result { get; set; } = string.Empty;
        /// <summary>Lowest concentration that stops the growth, as the laboratory writes it, for example "&lt;=0.5".</summary>
        [StringLength(20)] public string Mic { get; set; } = string.Empty;
        /// <summary>Tested, but only the laboratory sees it. Never possible for "resistant".</summary>
        public bool IsWithheld { get; set; }
    }

    /// <summary>A report as it was given out. It is never changed; a correction is a new one.</summary>
    public class CultureRelease
    {
        public const string Preliminary = "Preliminary", Final = "Final";
        public int Id { get; set; }
        public int CultureReportId { get; set; }
        public CultureReport CultureReport { get; set; } = null!;
        public int Number { get; set; }
        [StringLength(20)] public string Kind { get; set; } = Preliminary;
        /// <summary>The whole report as JSON (ReleasedCulture).</summary>
        public string Content { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        [StringLength(256)] public string ReleasedBy { get; set; } = string.Empty;
        public DateTime ReleasedAt { get; set; } = DateTime.Now;
        /// <summary>Binds the table to the signature of the pathologist; empty until the result is signed.</summary>
        [StringLength(64)] public string SealHash { get; set; } = string.Empty;
    }
}
