using System.ComponentModel.DataAnnotations;

// Purpose: Laboratory analysers: which are connected, how their codes map to our tests, and every message they sent.
namespace MedyxHMS.Models
{
    public class LabDevice : IHospitalScoped
    {
        public const string Upload = "Upload", Folder = "Folder", Network = "Network";
        public static readonly string[] Connections = { Upload, Folder, Network };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;
        [StringLength(100)]
        public string Manufacturer { get; set; } = string.Empty;
        [StringLength(100)]
        public string SerialNumber { get; set; } = string.Empty;
        /// <summary>Name of the message format, see AnalyserFormats.</summary>
        [StringLength(20)]
        public string Format { get; set; } = "HL7";
        [StringLength(20)]
        public string Connection { get; set; } = Upload;
        /// <summary>HL7 only: the field with the barcode of the sample. It depends on how the analyser is set up.</summary>
        [StringLength(10)]
        public string SampleField { get; set; } = "OBR-3";
        /// <summary>Network only: the one address this device may connect from, and our port for it.</summary>
        [StringLength(45)]
        public string Address { get; set; } = string.Empty;
        public int? Port { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastMessageAt { get; set; }
        public DateTime? LastProblemAt { get; set; }
        [StringLength(300)]
        public string LastProblem { get; set; } = string.Empty;
        public ICollection<LabDeviceTest> Tests { get; set; } = new List<LabDeviceTest>();
    }

    /// <summary>"GLU" of this analyser is our test "Glucose", reported in mmol/L. Units are compared, never converted.</summary>
    public class LabDeviceTest
    {
        public int Id { get; set; }
        public int LabDeviceId { get; set; }
        public LabDevice LabDevice { get; set; } = null!;
        [Required, StringLength(60)]
        public string DeviceCode { get; set; } = string.Empty;
        public int LabTestId { get; set; }
        public LabTest LabTest { get; set; } = null!;
        [StringLength(40)]
        public string Unit { get; set; } = string.Empty;
        [StringLength(256)]
        public string ConfirmedBy { get; set; } = string.Empty;
        public DateTime ConfirmedAt { get; set; } = DateTime.Now;
    }

    /// <summary>A message as it arrived. Identical messages are kept once and counted.</summary>
    public class LabDeviceMessage : IHospitalScoped
    {
        public const string Waiting = "Waiting", Processed = "Processed", Failed = "Failed", Dismissed = "Dismissed";

        public int Id { get; set; }
        public int LabDeviceId { get; set; }
        public LabDevice LabDevice { get; set; } = null!;
        public int? HospitalId { get; set; }
        public DateTime ReceivedAt { get; set; } = DateTime.Now;
        [StringLength(20)]
        public string Source { get; set; } = string.Empty;
        [StringLength(100)]
        public string ControlId { get; set; } = string.Empty;
        [StringLength(64)]
        public string ContentHash { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        [StringLength(20)]
        public string Status { get; set; } = Waiting;
        [StringLength(500)]
        public string Problem { get; set; } = string.Empty;
        public int Attempts { get; set; }
        public DateTime? NextAttemptAt { get; set; }
        public int Repeats { get; set; }
        public DateTime? LastRepeatAt { get; set; }
        [StringLength(256)]
        public string HandledBy { get; set; } = string.Empty;
        public DateTime? HandledAt { get; set; }
        public ICollection<LabDeviceResult> Results { get; set; } = new List<LabDeviceResult>();
    }

    /// <summary>One result of a message and what became of it.</summary>
    public class LabDeviceResult
    {
        public const string Imported = "Imported", Waiting = "Waiting", Refused = "Refused";

        public int Id { get; set; }
        public int LabDeviceMessageId { get; set; }
        public LabDeviceMessage LabDeviceMessage { get; set; } = null!;
        public int Position { get; set; }
        [StringLength(60)]
        public string SampleId { get; set; } = string.Empty;
        [StringLength(60)]
        public string DeviceCode { get; set; } = string.Empty;
        [StringLength(500)]
        public string Value { get; set; } = string.Empty;
        [StringLength(40)]
        public string Unit { get; set; } = string.Empty;
        [StringLength(20)]
        public string Flag { get; set; } = string.Empty;
        public DateTime? MeasuredAt { get; set; }
        [StringLength(200)]
        public string PatientNumbers { get; set; } = string.Empty;
        [StringLength(10)]
        public string DeviceStatus { get; set; } = string.Empty;
        [StringLength(20)]
        public string Status { get; set; } = Waiting;
        [StringLength(300)]
        public string Reason { get; set; } = string.Empty;
        public int? LabResultId { get; set; }
        public LabResult? LabResult { get; set; }
    }
}
