using MedyxHMS.Models;
using System.ComponentModel.DataAnnotations;

// Purpose: Contains application code for ChatbotViewModels and its related runtime behavior.
namespace MedyxHMS.ViewModels
{
    public class ChatbotPageViewModel
    {
        public string? SessionId { get; set; }
    }

    public class ChatbotAskRequestViewModel
    {
        public string? SessionId { get; set; }

        [MaxLength(12)]
        public string? LanguageCode { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Prompt { get; set; } = string.Empty;

        /// <summary>The page the person is on, the button or field pointed at, and refused fields (labels, no values).</summary>
        [MaxLength(300)]
        public string? PagePath { get; set; }
        public string? PageTarget { get; set; }
        public List<string> PageProblems { get; set; } = new();
    }

    public class ChatbotEscalationRequestViewModel
    {
        [Required]
        [MaxLength(64)]
        public string SessionId { get; set; } = string.Empty;

        public long? MessageId { get; set; }

        [Required]
        [MaxLength(1200)]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(30)]
        public string EscalationType { get; set; } = "Support";
    }

    public class ChatbotFeedbackRequestViewModel
    {
        [Required]
        [MaxLength(64)]
        public string SessionId { get; set; } = string.Empty;

        public long? MessageId { get; set; }

        [Required]
        [RegularExpression("^(Helpful|NotHelpful)$")]
        public string FeedbackType { get; set; } = "Helpful";

        [MaxLength(1000)]
        public string? Comment { get; set; }
    }

    public class ChatbotAdminSettingsViewModel
    {
        public bool Enabled { get; set; }
        public bool EnableEscalation { get; set; }
        public bool EnableMultilingual { get; set; }
        public bool EnabledForPatients { get; set; }
        public bool EnabledForStaff { get; set; }
        public bool EnabledForAdmins { get; set; }
        public string Model { get; set; } = "";
        public decimal Temperature { get; set; } = 0.2m;
        public int MaxTokens { get; set; } = 350;
        public decimal UnresolvedThreshold { get; set; } = 0.45m;
        public int HourlyUsageLimit { get; set; } = 100;
        public string SupportedLanguagesCsv { get; set; } = "en";
        public string DefaultLanguage { get; set; } = "en";
        public int RetentionDays { get; set; } = 90;
        public int EventLogRetentionDays { get; set; } = 30;
        public bool EnablePiiRedaction { get; set; } = true;
        public string RedactionLevel { get; set; } = "Standard";
        public bool DeleteUnconsentedData { get; set; } = true;

        /// <summary>Installed models of the local model server. Null: the server does not answer.</summary>
        public IReadOnlyList<string>? InstalledModels { get; set; }
        public string ConfiguredModel { get; set; } = "";
        public bool IsLocal { get; set; } = true;
        public int HelpTopics { get; set; }
        public int HelpPages { get; set; }
        public DateTime HelpChanged { get; set; }
        public IReadOnlyList<string> HelpProblems { get; set; } = Array.Empty<string>();
    }

    public class ChatbotAdminAnalyticsViewModel
    {
        public ChatbotAnalyticsSnapshot Snapshot { get; set; } = new ChatbotAnalyticsSnapshot();
        public int Days { get; set; } = 30;
        public IReadOnlyList<ChatbotEventLog> Unanswered { get; set; } = Array.Empty<ChatbotEventLog>();
    }

    public class ChatbotEscalationsViewModel
    {
        public string Status { get; set; } = "Pending";
        public List<ChatEscalation> Items { get; set; } = new List<ChatEscalation>();
    }

    /// <summary>The points a person agrees to before using the assistant.</summary>
    public class ChatbotConsentAcceptViewModel
    {
        public bool ConsentedToAiProcessing { get; set; }
        public bool ConsentedToDataRetention { get; set; }
        /// <summary>Needed only when an external provider is used.</summary>
        public bool ConsentedToThirdPartyProcessing { get; set; }
    }
}
