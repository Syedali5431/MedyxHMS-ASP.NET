using System.ComponentModel.DataAnnotations;

// Purpose: Patient safety: decisions about resuscitation and limits of treatment, advance care documents, the hospital's
// dose limits with the kidney values behind them, and diets. The application brings no medical limits of its own.
namespace MedyxHMS.Models
{
    /// <summary>A doctor's decision. It is never changed: a new one replaces it. The newest one that was not withdrawn counts.</summary>
    public class ResuscitationDecision
    {
        public const string Attempt = "For resuscitation";
        public const string DoNotAttempt = "Not for resuscitation";
        public static readonly string[] Decisions = { Attempt, DoNotAttempt };
        public static readonly string[] Goals = { "Full treatment", "Ward treatment, no intensive care", "Selected treatment only", "Comfort care" };
        public const string NotDiscussed = "Not discussed";
        public static readonly string[] Discussions = { "Patient", "Patient and family", "Substitute decision maker", NotDiscussed };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(40)] public string Decision { get; set; } = string.Empty;
        [Required, StringLength(60)] public string Goal { get; set; } = string.Empty;
        /// <summary>What is given and what is not, in words.</summary>
        [StringLength(1000)] public string Limits { get; set; } = string.Empty;
        [Required, StringLength(1000)] public string Reason { get; set; } = string.Empty;
        [Required, StringLength(40)] public string DiscussedWith { get; set; } = string.Empty;
        [StringLength(1000)] public string Discussion { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
        [StringLength(450)] public string DecidedByUserId { get; set; } = string.Empty;
        [StringLength(256)] public string DecidedBy { get; set; } = string.Empty;
        public DateTime DecidedAt { get; set; } = DateTime.Now;
        /// <summary>Replaced by a newer decision, or withdrawn.</summary>
        public DateTime? EndedAt { get; set; }
        [StringLength(256)] public string EndedBy { get; set; } = string.Empty;
        [StringLength(500)] public string EndReason { get; set; } = string.Empty;
    }

    /// <summary>An advance care directive or the person who decides for the patient.</summary>
    public class AdvanceCareDocument
    {
        public const string Directive = "Advance care directive", DecisionMaker = "Substitute decision maker", Wishes = "Statement of wishes";
        public static readonly string[] Kinds = { Directive, DecisionMaker, Wishes };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        [Required, StringLength(40)] public string Kind { get; set; } = string.Empty;
        [StringLength(200)] public string PersonName { get; set; } = string.Empty;
        [StringLength(100)] public string Relationship { get; set; } = string.Empty;
        [StringLength(40)] public string Phone { get; set; } = string.Empty;
        [StringLength(2000)] public string Summary { get; set; } = string.Empty;
        public DateTime? SignedOn { get; set; }
        [StringLength(300)] public string WhereKept { get; set; } = string.Empty;
        [StringLength(256)] public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        public DateTime? EndedAt { get; set; }
        [StringLength(256)] public string EndedBy { get; set; } = string.Empty;
        [StringLength(500)] public string EndReason { get; set; } = string.Empty;
    }

    /// <summary>
    /// The highest dose of one substance for the patients it names. Entered by a pharmacist or doctor and used only after
    /// a second one has approved it. An approved limit is never changed: a new draft replaces it.
    /// </summary>
    public class DoseLimit
    {
        public const string Draft = "Draft", Approved = "Approved", Rejected = "Rejected", Ended = "Out of use";

        public int Id { get; set; }
        /// <summary>Name as in the pharmacy list, usually the generic name.</summary>
        [Required, StringLength(200)] public string Substance { get; set; } = string.Empty;
        /// <summary>Empty: every route.</summary>
        [StringLength(30)] public string Route { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Unit { get; set; } = "mg";
        public decimal? MaxSingle { get; set; }
        public decimal? MaxDaily { get; set; }
        public decimal? MaxSinglePerKg { get; set; }
        public decimal? MaxDailyPerKg { get; set; }
        public int? FromMonths { get; set; }
        /// <summary>Up to, but not including this age.</summary>
        public int? UntilMonths { get; set; }
        /// <summary>The limit is for patients whose kidney value (mL/min) is below this one. Empty: for everybody.</summary>
        public decimal? KidneyBelow { get; set; }
        /// <summary>The medicine should not be used at all for these patients.</summary>
        public bool Avoid { get; set; }
        [Required, StringLength(20)] public string Severity { get; set; } = "Critical";
        [StringLength(500)] public string Advice { get; set; } = string.Empty;
        [Required, StringLength(500)] public string Source { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Status { get; set; } = Draft;
        public int? ReplacesId { get; set; }
        [StringLength(450)] public string EnteredByUserId { get; set; } = string.Empty;
        [StringLength(256)] public string EnteredBy { get; set; } = string.Empty;
        public DateTime EnteredAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(500)] public string DecisionNote { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
        [StringLength(256)] public string EndedBy { get; set; } = string.Empty;
        public DateTime? EndedAt { get; set; }
        [StringLength(500)] public string EndReason { get; set; } = string.Empty;
    }

    /// <summary>A kidney value entered by hand, for example a calculated creatinine clearance.</summary>
    public class KidneyValue
    {
        public static readonly string[] Methods = { "eGFR reported by a laboratory", "Creatinine clearance, calculated", "Creatinine clearance, measured" };

        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public DateTime MeasuredOn { get; set; } = DateTime.Today;
        /// <summary>mL/min, or mL/min/1.73 m² for an eGFR.</summary>
        public decimal Value { get; set; }
        [Required, StringLength(60)] public string Method { get; set; } = string.Empty;
        [StringLength(256)] public string RecordedBy { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; } = DateTime.Now;
        public bool IsStruckOut { get; set; }
        [StringLength(300)] public string StrikeOutReason { get; set; } = string.Empty;
        [StringLength(256)] public string StruckOutBy { get; set; } = string.Empty;
    }

    /// <summary>What a patient of the ward may eat and drink from a point in time. A new order replaces the one before.</summary>
    public class DietOrder : IHospitalScoped
    {
        public const string Normal = "Food and drink", NilByMouth = "Nil by mouth";
        public static readonly string[] Kinds = { Normal, NilByMouth, "Clear fluids only", "All fluids, no solid food", "Tube feeding only" };
        public static readonly string[] Needs = { "Diabetic", "Low salt", "Low fat", "Kidney diet", "High energy", "High protein", "Gluten free", "Lactose free", "Vegetarian", "Vegan", "Halal", "Kosher" };
        public static readonly string[] Textures = { "Regular", "Easy to chew (7)", "Soft and bite-sized (6)", "Minced and moist (5)", "Pureed (4)", "Liquidised (3)" };
        public static readonly string[] Drinks = { "Thin (0)", "Slightly thick (1)", "Mildly thick (2)", "Moderately thick (3)", "Extremely thick (4)" };

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public Hospital? Hospital { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public int IPDAdmissionId { get; set; }
        public IPDAdmission IPDAdmission { get; set; } = null!;
        [Required, StringLength(40)] public string Kind { get; set; } = Normal;
        /// <summary>Separated by commas, from <see cref="Needs"/>.</summary>
        [StringLength(300)] public string SpecialNeeds { get; set; } = string.Empty;
        [StringLength(40)] public string Texture { get; set; } = Textures[0];
        [StringLength(40)] public string DrinkThickness { get; set; } = Drinks[0];
        public int? FluidLimitMl { get; set; }
        public bool NeedsHelp { get; set; }
        [StringLength(500)] public string Notes { get; set; } = string.Empty;
        public DateTime StartAt { get; set; } = DateTime.Now;
        [StringLength(256)] public string OrderedBy { get; set; } = string.Empty;
        public DateTime OrderedAt { get; set; } = DateTime.Now;
        /// <summary>A planned change can be taken back before it starts.</summary>
        public DateTime? CancelledAt { get; set; }
        [StringLength(256)] public string CancelledBy { get; set; } = string.Empty;
        [StringLength(300)] public string CancelReason { get; set; } = string.Empty;
    }
}
