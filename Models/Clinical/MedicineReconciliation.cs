using System.ComponentModel.DataAnnotations;

// Purpose: The medicines a patient takes at home, and the comparison of that list with the hospital orders at admission,
// at a move to another ward and at discharge.
namespace MedyxHMS.Models
{
    /// <summary>One medicine the patient takes at home. The list belongs to the patient and is the same in every hospital of the group.</summary>
    public class HomeMedicine
    {
        public const string Taken = "Taken";
        public const string Paused = "Paused";
        public const string Stopped = "Stopped";
        public const string InError = "Entered in error";
        public static readonly string[] Sources = { "Patient", "Family or carer", "Medicine packs brought along", "Pharmacy", "Letter of the family doctor", "Care home", "Earlier hospital report", "Discharge" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>The item of the pharmacy it was found in. A hint without a database link: the list is shared by all hospitals, the pharmacy is not.</summary>
        public int? MedicineId { get; set; }
        [Required, StringLength(250)]
        [Display(Name = "Medicine")]
        public string MedicineName { get; set; } = string.Empty;
        [StringLength(250)]
        public string GenericName { get; set; } = string.Empty;
        [StringLength(100)]
        public string Dose { get; set; } = string.Empty;
        [StringLength(30)]
        public string Route { get; set; } = "Oral";
        [StringLength(60)]
        [Display(Name = "How often")]
        public string Frequency { get; set; } = string.Empty;
        [StringLength(200)]
        [Display(Name = "Taken for")]
        public string Reason { get; set; } = string.Empty;
        /// <summary>Free text, because people often only know "yesterday evening".</summary>
        [StringLength(100)]
        [Display(Name = "Last taken")]
        public string LastTaken { get; set; } = string.Empty;
        [Required, StringLength(40)]
        public string Source { get; set; } = "Patient";
        [StringLength(20)]
        public string Status { get; set; } = Taken;
        [StringLength(500)]
        public string StatusReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime? ChangedAt { get; set; }

        public bool IsCurrent => Status is Taken or Paused;
    }

    /// <summary>One finished comparison. It is never changed: a new comparison of the same step gets the next version.</summary>
    public class MedicineReconciliation : IHospitalScoped
    {
        public const string Admission = "Admission";
        public const string Transfer = "Transfer";
        public const string Discharge = "Discharge";
        public static readonly string[] Stages = { Admission, Transfer, Discharge };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        [Required, StringLength(20)]
        public string Stage { get; set; } = Admission;
        public int Version { get; set; } = 1;
        /// <summary>The ward at that moment. Another ward later means that the medicines are to be compared again.</summary>
        public int? WardId { get; set; }
        [StringLength(150)]
        public string WardName { get; set; } = string.Empty;
        /// <summary>Somebody asked, and the patient takes nothing at home.</summary>
        public bool NoHomeMedicines { get; set; }
        /// <summary>With whom or what the list of home medicines was checked.</summary>
        [StringLength(40)]
        public string CheckedWith { get; set; } = string.Empty;
        [StringLength(1000)]
        public string Notes { get; set; } = string.Empty;
        [StringLength(450)]
        public string CompletedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string CompletedBy { get; set; } = string.Empty;
        public DateTime CompletedAt { get; set; } = DateTime.Now;
        public ICollection<MedicineDecision> Decisions { get; set; } = new List<MedicineDecision>();
    }

    /// <summary>What the doctor decided about one medicine. Name and dose are copied, so that it reads the same later.</summary>
    public class MedicineDecision
    {
        public const string Continue = "Continue";
        public const string Change = "Change";
        public const string Pause = "Pause";
        public const string Stop = "Stop";

        public int Id { get; set; }
        public int MedicineReconciliationId { get; set; }
        public MedicineReconciliation MedicineReconciliation { get; set; } = null!;
        public int? HomeMedicineId { get; set; }
        public HomeMedicine? HomeMedicine { get; set; }
        public int? MedicationOrderId { get; set; }
        public MedicationOrder? MedicationOrder { get; set; }
        [Required, StringLength(250)]
        public string MedicineName { get; set; } = string.Empty;
        /// <summary>As taken at home; empty when the medicine began in the hospital.</summary>
        [StringLength(200)]
        public string AtHome { get; set; } = string.Empty;
        /// <summary>As ordered in the hospital; empty when it was not ordered.</summary>
        [StringLength(200)]
        public string InHospital { get; set; } = string.Empty;
        [Required, StringLength(20)]
        public string Decision { get; set; } = Continue;
        // How it is taken from now on (Continue and Change).
        [StringLength(100)]
        public string Dose { get; set; } = string.Empty;
        [StringLength(30)]
        public string Route { get; set; } = string.Empty;
        [StringLength(60)]
        public string Frequency { get; set; } = string.Empty;
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public bool GoesOn => Decision is Continue or Change;
    }
}
