using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Models
{
    /// <summary>The language a person has chosen for the interface.</summary>
    public class UserLanguage
    {
        public int Id { get; set; }
        [Required, StringLength(450)] public string UserId { get; set; } = string.Empty;
        [Required, StringLength(10)] public string Language { get; set; } = "en";
        public DateTime ChangedAt { get; set; }
    }

    /// <summary>A doctor has read the clinical words of a language. Valid only for exactly these words.</summary>
    public class TranslationApproval
    {
        public int Id { get; set; }
        [Required, StringLength(10)] public string Language { get; set; } = string.Empty;
        [Required, StringLength(64)] public string Fingerprint { get; set; } = string.Empty;
        [Required, StringLength(450)] public string ApprovedById { get; set; } = string.Empty;
        [StringLength(256)] public string ApprovedByName { get; set; } = string.Empty;
        public DateTime ApprovedAt { get; set; }
        [StringLength(500)] public string Note { get; set; } = string.Empty;
        public DateTime? WithdrawnAt { get; set; }
        [StringLength(256)] public string? WithdrawnByName { get; set; }
    }
}
