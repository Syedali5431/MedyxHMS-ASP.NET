using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Models
{
    /// <summary>A phone or tablet that is signed in through the mobile app. Only fingerprints of its keys are stored.</summary>
    public class MobileSession
    {
        public int Id { get; set; }
        [Required, StringLength(450)]
        public string UserId { get; set; } = string.Empty;
        [StringLength(100)]
        public string DeviceName { get; set; } = string.Empty;
        [StringLength(20)]
        public string Platform { get; set; } = string.Empty;
        /// <summary>Fingerprint of the key that gets the next access token. It changes with every use.</summary>
        [Required, StringLength(64)]
        public string RefreshHash { get; set; } = string.Empty;
        /// <summary>The key before. When it turns up again, somebody has copied it, and the device is signed out.</summary>
        [StringLength(64)]
        public string PreviousHash { get; set; } = string.Empty;
        /// <summary>State of the account at sign-in: a new password or "sign out everywhere" ends the session.</summary>
        [StringLength(100)]
        public string SecurityStamp { get; set; } = string.Empty;
        /// <summary>The hospital the person works in on this device. Empty: the usual one.</summary>
        public int? HospitalId { get; set; }
        [StringLength(64)]
        public string IpAddress { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime LastUsedAt { get; set; } = DateTime.Now;
        public DateTime ExpiresAt { get; set; }
        public DateTime? EndedAt { get; set; }
        [StringLength(100)]
        public string EndReason { get; set; } = string.Empty;
    }
}
