using System.ComponentModel.DataAnnotations;

// Purpose: Versions of the hospital's triage scale with source, approval, review date and history.
namespace MedyxHMS.Models
{
    /// <summary>
    /// One wording of the whole triage scale. A version is never changed after it was written: a change is a new draft,
    /// approved by a doctor who did not write it. The categories of earlier patients stay as they were.
    /// </summary>
    public class TriageScaleVersion
    {
        /// <summary>The scale found at the installation or update; nobody has approved it here.</summary>
        public const string NotApproved = "Not approved";
        public const string Draft = "Draft";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";

        public int Id { get; set; }
        public int VersionNumber { get; set; }
        [StringLength(20)]
        public string Status { get; set; } = Draft;
        /// <summary>The levels as JSON, see <see cref="Services.Clinical.TriageLevel"/>.</summary>
        public string Levels { get; set; } = "[]";
        /// <summary>The published scale or the policy of the hospital the levels were taken from.</summary>
        [StringLength(500)]
        public string SourceReference { get; set; } = string.Empty;
        [StringLength(500)]
        public string ChangeReason { get; set; } = string.Empty;
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [StringLength(300)]
        public string ApprovingAuthority { get; set; } = string.Empty;
        [StringLength(256)]
        public string DecidedBy { get; set; } = string.Empty;
        public DateTime? DecidedAt { get; set; }
        [StringLength(1000)]
        public string DecisionNote { get; set; } = string.Empty;
        public DateTime? ReviewOn { get; set; }
    }
}
