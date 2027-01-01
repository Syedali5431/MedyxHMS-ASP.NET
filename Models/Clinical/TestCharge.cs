using System.ComponentModel.DataAnnotations;

// Purpose: What a laboratory test or imaging examination costs the patient. One row per ordered test, so that nothing is charged twice.
namespace MedyxHMS.Models
{
    public class TestCharge : IHospitalScoped
    {
        public const string Laboratory = "Lab", Imaging = "Radiology";
        /// <summary>On a bill.</summary>
        public const string Charged = "Charged";
        /// <summary>The price list has no price: the office decides.</summary>
        public const string NoPrice = "No price";
        /// <summary>The test was cancelled, but money was paid: the office decides.</summary>
        public const string RefundDue = "Refund due";
        /// <summary>Taken off because the test was cancelled.</summary>
        public const string Removed = "Removed";
        /// <summary>The office decided not to charge.</summary>
        public const string Waived = "Not charged";

        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        /// <summary>Laboratory or Imaging; the same words as the type of the bill.</summary>
        [MaxLength(20)] public string Source { get; set; } = Laboratory;
        /// <summary>Id of the laboratory or imaging result. The row stays when the result is deleted.</summary>
        public int ResultId { get; set; }
        [MaxLength(60)] public string OrderNumber { get; set; } = "";
        [MaxLength(200)] public string TestName { get; set; } = "";
        public int TestId { get; set; }
        /// <summary>Price at the time of the order. A later change of the price list does not change it.</summary>
        public decimal Amount { get; set; }
        [MaxLength(20)] public string Status { get; set; } = Charged;
        public int? BillId { get; set; }
        public Bill? Bill { get; set; }
        public int? BillItemId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        [MaxLength(200)] public string CreatedBy { get; set; } = "";
        public DateTime? ChangedAt { get; set; }
        [MaxLength(200)] public string ChangedBy { get; set; } = "";
        [MaxLength(500)] public string Note { get; set; } = "";
    }
}
