using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedyxHMS.Models
{
    /// <summary>One attempt to pay a bill online. Card details never reach this program, so there is no place for them here.</summary>
    public class PaymentOrder : IHospitalScoped
    {
        public const string Started = "Started", Paid = "Paid", Failed = "Failed", Expired = "Expired", Review = "Needs review";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int BillId { get; set; }
        public Bill Bill { get; set; } = null!;
        /// <summary>Our number of the attempt; the provider sends it back.</summary>
        [Required, StringLength(60)]
        public string Reference { get; set; } = string.Empty;
        [Required, StringLength(30)]
        public string Gateway { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        [Required, StringLength(3)]
        public string Currency { get; set; } = string.Empty;
        [Required, StringLength(20)]
        public string Status { get; set; } = Started;
        /// <summary>Portal or Counter.</summary>
        [Required, StringLength(20)]
        public string Channel { get; set; } = "Counter";
        [StringLength(200)]
        public string ProviderId { get; set; } = string.Empty;
        [StringLength(2000)]
        public string ContinueUrl { get; set; } = string.Empty;
        [StringLength(200)]
        public string TransactionId { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal ReceivedAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal RefundedAmount { get; set; }
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;
        [StringLength(256)]
        public string StartedBy { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; } = DateTime.Now;
        public DateTime? FinishedAt { get; set; }
        public DateTime? NextCheckAt { get; set; }
        public int Checks { get; set; }
        [StringLength(256)]
        public string ReviewedBy { get; set; } = string.Empty;
    }
}
