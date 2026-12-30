using System.ComponentModel.DataAnnotations;

// Purpose: Register of controlled medicines. The hospital marks a medicine as controlled; from then on every unit is written
// into a register of its place (pharmacy, ward, theatre ...), signed by two people, with a running balance. Entries are never
// changed or removed: a mistake is corrected by another entry.
namespace MedyxHMS.Models
{
    /// <summary>A medicine of the pharmacy that is kept under control. Which medicines these are is decided by the hospital.</summary>
    public class ControlledMedicine : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int MedicineId { get; set; }
        public Medicine Medicine { get; set; } = null!;
        /// <summary>What is counted: tablet, ampoule, ml ...</summary>
        [StringLength(30)]
        public string Unit { get; set; } = string.Empty;
        /// <summary>The class in the law of the country, as the hospital writes it.</summary>
        [StringLength(100)]
        public string LegalClass { get; set; } = string.Empty;
        [StringLength(256)]
        public string MarkedBy { get; set; } = string.Empty;
        public DateTime MarkedAt { get; set; } = DateTime.Now;
        public DateTime? EndedAt { get; set; }
        [StringLength(256)]
        public string EndedBy { get; set; } = string.Empty;
        [StringLength(500)]
        public string EndReason { get; set; } = string.Empty;
    }

    /// <summary>A locked cupboard: the pharmacy, a ward, a theatre, the emergency department.</summary>
    public class ControlledPlace : IHospitalScoped
    {
        public const string EveryShift = "Every shift";
        public const string EveryDay = "Every day";
        public const string EveryWeek = "Every week";
        public static readonly string[] Rhythms = { EveryShift, EveryDay, EveryWeek };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;
        public bool IsPharmacy { get; set; }
        /// <summary>The ward the cupboard belongs to; null for the pharmacy and other places.</summary>
        public int? WardId { get; set; }
        public Ward? Ward { get; set; }
        [StringLength(20)]
        public string CountEvery { get; set; } = EveryShift;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? LastCountAt { get; set; }
        /// <summary>Start of the shift or day for which the missing count was reported, so it is reported once.</summary>
        public DateTime? ReportedFor { get; set; }
    }

    /// <summary>The register of one medicine in one place.</summary>
    public class ControlledRegister : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int ControlledMedicineId { get; set; }
        public ControlledMedicine ControlledMedicine { get; set; } = null!;
        public int ControlledPlaceId { get; set; }
        public ControlledPlace ControlledPlace { get; set; } = null!;
        public decimal Balance { get; set; }
        /// <summary>Number of the last entry.</summary>
        public int LastEntry { get; set; }
    }

    /// <summary>One line of a register, signed by two people.</summary>
    public class ControlledEntry : IHospitalScoped
    {
        public const string FirstCount = "First count";
        public const string Received = "Received";
        public const string Sent = "Sent";
        public const string Given = "Given";
        public const string Dispensed = "Given out";
        public const string Discarded = "Discarded";
        public const string Correction = "Correction";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int ControlledRegisterId { get; set; }
        public ControlledRegister ControlledRegister { get; set; } = null!;
        public int EntryNumber { get; set; }
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        [StringLength(20)]
        public string Kind { get; set; } = string.Empty;
        public decimal QuantityIn { get; set; }
        public decimal QuantityOut { get; set; }
        /// <summary>The part of QuantityOut that was not given but destroyed (the rest of an ampoule).</summary>
        public decimal QuantityDiscarded { get; set; }
        public decimal BalanceAfter { get; set; }
        public int? PatientId { get; set; }
        public Patient? Patient { get; set; }
        /// <summary>The dose on the medication chart, when it was recorded there.</summary>
        public int? MedicationAdministrationId { get; set; }
        public MedicationAdministration? MedicationAdministration { get; set; }
        /// <summary>The entry of the same register that this one corrects.</summary>
        public int? CorrectsEntry { get; set; }
        [StringLength(1000)]
        public string Details { get; set; } = string.Empty;
        [StringLength(450)]
        public string EnteredByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string EnteredBy { get; set; } = string.Empty;
        [StringLength(450)]
        public string SecondUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string SecondPerson { get; set; } = string.Empty;
        /// <summary>Why nobody signed as second person. Only possible for a dose; it is checked afterwards.</summary>
        [StringLength(500)]
        public string NoSecondReason { get; set; } = string.Empty;
        public DateTime? CheckedAt { get; set; }
        [StringLength(256)]
        public string CheckedBy { get; set; } = string.Empty;
        [StringLength(500)]
        public string CheckNote { get; set; } = string.Empty;
    }

    /// <summary>A count of everything in one place by two people.</summary>
    public class ControlledCount : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int ControlledPlaceId { get; set; }
        public ControlledPlace ControlledPlace { get; set; } = null!;
        public DateTime CountedAt { get; set; } = DateTime.Now;
        [StringLength(50)]
        public string ShiftName { get; set; } = string.Empty;
        [StringLength(450)]
        public string CountedByUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string CountedBy { get; set; } = string.Empty;
        [StringLength(450)]
        public string SecondUserId { get; set; } = string.Empty;
        [StringLength(256)]
        public string SecondPerson { get; set; } = string.Empty;
        [StringLength(500)]
        public string Note { get; set; } = string.Empty;
        public ICollection<ControlledCountLine> Lines { get; set; } = new List<ControlledCountLine>();
    }

    public class ControlledCountLine
    {
        public const string Agrees = "Agrees";
        public const string Open = "Open";
        public const string Replaced = "Counted again";
        public const string Closed = "Closed";

        public int Id { get; set; }
        public int ControlledCountId { get; set; }
        public ControlledCount ControlledCount { get; set; } = null!;
        public int ControlledRegisterId { get; set; }
        public ControlledRegister ControlledRegister { get; set; } = null!;
        /// <summary>The balance of the register at that moment.</summary>
        public decimal Expected { get; set; }
        public decimal Counted { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Agrees;
        [StringLength(1000)]
        public string Explanation { get; set; } = string.Empty;
        [StringLength(256)]
        public string ClosedBy { get; set; } = string.Empty;
        public DateTime? ClosedAt { get; set; }
        public decimal Difference => Counted - Expected;
    }
}
