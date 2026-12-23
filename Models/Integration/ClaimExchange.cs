using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedyxHMS.Models
{
    /// <summary>How the claim files of one insurer look. Set up by the hospital from the insurer's own description.</summary>
    public class ClaimProfile
    {
        public int Id { get; set; }
        public int TpaProviderId { get; set; }
        public TpaProvider TpaProvider { get; set; } = null!;
        [Required, StringLength(10)]
        public string Format { get; set; } = "CSV";
        [Required, StringLength(1)]
        public string Separator { get; set; } = ",";
        [Required, StringLength(30)]
        public string DateFormat { get; set; } = "yyyy-MM-dd";
        /// <summary>One column per line: name in the file = our field, with * when it must not be empty.</summary>
        [Required, StringLength(4000)]
        public string Layout { get; set; } = string.Empty;
        /// <summary>The columns of the insurer's answers.</summary>
        [Required, StringLength(1000)]
        public string ResponseLayout { get; set; } = string.Empty;
        /// <summary>The insurer's words for a status = our status.</summary>
        [Required, StringLength(1000)]
        public string StatusWords { get; set; } = string.Empty;
        [StringLength(256)]
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; } = DateTime.Now;
    }

    /// <summary>A file with claims for one insurer.</summary>
    public class ClaimBatch : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int TpaProviderId { get; set; }
        public TpaProvider TpaProvider { get; set; } = null!;
        [Required, StringLength(40)]
        public string BatchNumber { get; set; } = string.Empty;
        [Required, StringLength(10)]
        public string Format { get; set; } = "CSV";
        public string Content { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
        /// <summary>Created, Sent, Acknowledged, Refused, Withdrawn.</summary>
        [Required, StringLength(20)]
        public string Status { get; set; } = "Created";
        [StringLength(256)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? SentAt { get; set; }
        public DateTime? AnsweredAt { get; set; }
        [StringLength(150)]
        public string InsurerReference { get; set; } = string.Empty;
        [StringLength(500)]
        public string Note { get; set; } = string.Empty;
        public ICollection<ClaimBatchLine> Lines { get; set; } = new List<ClaimBatchLine>();
    }

    public class ClaimBatchLine
    {
        public int Id { get; set; }
        public int ClaimBatchId { get; set; }
        public ClaimBatch ClaimBatch { get; set; } = null!;
        public int TpaClaimId { get; set; }
        public TpaClaim TpaClaim { get; set; } = null!;
        [StringLength(500)]
        public string Correction { get; set; } = string.Empty;
    }

    /// <summary>An answer file of an insurer. Kept with the lines that did not fit, so nothing gets lost.</summary>
    public class ClaimResponse : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int TpaProviderId { get; set; }
        public TpaProvider TpaProvider { get; set; } = null!;
        [StringLength(200)]
        public string FileName { get; set; } = string.Empty;
        [Required, StringLength(64)]
        public string ContentHash { get; set; } = string.Empty;
        public int Lines { get; set; }
        public int Applied { get; set; }
        public string Problems { get; set; } = string.Empty;
        [StringLength(256)]
        public string ImportedBy { get; set; } = string.Empty;
        public DateTime ImportedAt { get; set; } = DateTime.Now;
    }
}
