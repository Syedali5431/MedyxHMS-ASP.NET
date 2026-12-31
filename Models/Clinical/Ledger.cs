using System.ComponentModel.DataAnnotations;

// Purpose: The books of one hospital: accounts, postings with debit and credit, and the day until which they are closed.
namespace MedyxHMS.Models
{
    /// <summary>The books of one hospital.</summary>
    public class LedgerBook : IHospitalScoped
    {
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        /// <summary>Bills and payments from this day on are posted one by one. What was open before is one opening posting.</summary>
        public DateTime StartsOn { get; set; }
        public DateTime? ClosedUntil { get; set; }
        [StringLength(256)] public string OpenedBy { get; set; } = string.Empty;
        public DateTime OpenedAt { get; set; } = DateTime.Now;
        public DateTime? CollectedAt { get; set; }
        [StringLength(256)] public string CollectedBy { get; set; } = string.Empty;
    }

    public class LedgerAccount : IHospitalScoped
    {
        public const string Asset = "Asset", Liability = "Liability", Equity = "Equity", Income = "Income", Expense = "Expense";
        public static readonly string[] Kinds = { Asset, Liability, Equity, Income, Expense };
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        [Required, StringLength(10)] public string Code { get; set; } = string.Empty;
        [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Kind { get; set; } = Expense;
        /// <summary>What the program posts here by itself; empty for an account of the accountant.</summary>
        [StringLength(40)] public string UsedFor { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        /// <summary>Assets and expenses grow with a debit, the others with a credit.</summary>
        public bool GrowsWithDebit => Kind is Asset or Expense;
    }

    /// <summary>One posting. Its lines have the same sum in debit and credit. Never changed or deleted: a wrong one is reversed.</summary>
    public class LedgerEntry : IHospitalScoped
    {
        public const string Manual = "Manual", Opening = "Opening", Reversal = "Reversal", Bill = "Bill", Payment = "Payment", Pharmacy = "Pharmacy bill",
            Purchase = "Purchase bill", VendorPayment = "Supplier payment", Payroll = "Salary", PayrollPaid = "Salary payment";
        public int Id { get; set; }
        public int? HospitalId { get; set; }
        public int Number { get; set; }
        public DateTime EntryDate { get; set; }
        [Required, StringLength(300)] public string Text { get; set; } = string.Empty;
        [Required, StringLength(20)] public string Source { get; set; } = Manual;
        /// <summary>Id of the bill, payment or salary the posting comes from; for a reversal the posting it takes back.</summary>
        public int? SourceId { get; set; }
        [StringLength(256)] public string PostedBy { get; set; } = string.Empty;
        public DateTime PostedAt { get; set; } = DateTime.Now;
        public ICollection<LedgerLine> Lines { get; set; } = new List<LedgerLine>();
        public string Label => $"J-{Number:D6}";
    }

    public class LedgerLine
    {
        public int Id { get; set; }
        public int LedgerEntryId { get; set; }
        public LedgerEntry LedgerEntry { get; set; } = null!;
        public int LedgerAccountId { get; set; }
        public LedgerAccount LedgerAccount { get; set; } = null!;
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }
}
