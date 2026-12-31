using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: The books of the active hospital. Bills, payments, purchases and salaries are posted from what the other modules
// saved; when one of them changes later, only the difference is posted. Postings are never changed or deleted.
namespace MedyxHMS.Services.Clinical
{
    public sealed class LedgerLineInput
    {
        public int AccountId { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
    }

    public sealed record AccountBalance(LedgerAccount Account, decimal Before, decimal Debit, decimal Credit)
    {
        /// <summary>Debit minus credit at the end.</summary>
        public decimal After => Before + Debit - Credit;
        /// <summary>The balance as people read it: what the account holds, owes, earned or spent.</summary>
        public decimal Shown => Account.GrowsWithDebit ? After : -After;
    }

    public sealed class LedgerOverview
    {
        public LedgerBook Book { get; init; } = null!;
        public DateTime From { get; init; }
        public DateTime Until { get; init; }
        public List<AccountBalance> Accounts { get; init; } = new();
        public decimal Of(string kind) => Accounts.Where(a => a.Account.Kind == kind).Sum(a => a.Shown);
        /// <summary>Income less expenses of the shown days.</summary>
        public decimal ResultOfPeriod => Accounts.Where(a => a.Account.Kind is LedgerAccount.Income or LedgerAccount.Expense).Sum(a => a.Credit - a.Debit);
        /// <summary>Income less expenses since the books were opened.</summary>
        public decimal Result => Of(LedgerAccount.Income) - Of(LedgerAccount.Expense);
        public decimal DebitSum => Accounts.Where(a => a.After > 0).Sum(a => a.After);
        public decimal CreditSum => Accounts.Where(a => a.After < 0).Sum(a => -a.After);
        public bool Balanced => DebitSum == CreditSum;
        public decimal PatientsInBooks { get; init; }
        public decimal PatientsOnBills { get; init; }
        public decimal SuppliersInBooks { get; init; }
        public decimal SuppliersOnBills { get; init; }
        public int NotPosted { get; init; }
    }

    public sealed record AccountLine(LedgerEntry Entry, decimal Debit, decimal Credit, decimal Balance);
    public sealed record AccountStatement(LedgerAccount Account, DateTime From, DateTime Until, decimal Before, List<AccountLine> Lines, bool Cut);

    public class LedgerService
    {
        public const string Users = "SuperAdmin,Admin,Accountant";
        /// <summary>Documents posted with one press, so that the page answers in time.</summary>
        public const int AtOnce = 3000;
        private const string Patients = "Patients", Suppliers = "Suppliers", Cash = "Cash", Bank = "Bank", Cards = "Cards", Tax = "Purchase tax", Supplies = "Supplies",
            Salaries = "Salaries", SalariesOwed = "Salaries owed", Deductions = "Deductions", OpeningBalance = "Opening", Income = "Income";

        /// <summary>The accounts the program posts to. Code and name can be changed; what they are used for cannot.</summary>
        public static readonly (string Code, string Name, string Kind, string UsedFor)[] FirstAccounts =
        {
            ("1000", "Cash", LedgerAccount.Asset, Cash), ("1010", "Bank", LedgerAccount.Asset, Bank), ("1020", "Card and online payments", LedgerAccount.Asset, Cards),
            ("1100", "Owed by patients", LedgerAccount.Asset, Patients), ("1500", "Tax paid on purchases", LedgerAccount.Asset, Tax),
            ("2000", "Owed to suppliers", LedgerAccount.Liability, Suppliers), ("2100", "Salaries to be paid", LedgerAccount.Liability, SalariesOwed), ("2110", "Deductions from salaries", LedgerAccount.Liability, Deductions),
            ("3000", "Opening balances", LedgerAccount.Equity, OpeningBalance),
            ("4000", "Other income", LedgerAccount.Income, Income), ("4010", "Outpatients", LedgerAccount.Income, "Income:OPD"), ("4020", "Hospital stays", LedgerAccount.Income, "Income:IPD"),
            ("4030", "Operations", LedgerAccount.Income, "Income:OT"), ("4040", "Emergency", LedgerAccount.Income, "Income:Emergency"), ("4050", "Pharmacy", LedgerAccount.Income, "Income:Pharmacy"),
            ("4060", "Laboratory", LedgerAccount.Income, "Income:Lab"), ("4070", "Imaging", LedgerAccount.Income, "Income:Radiology"), ("4080", "Consumables", LedgerAccount.Income, "Income:Consumables"),
            ("5000", "Medicines, supplies and services", LedgerAccount.Expense, Supplies), ("5100", "Salaries", LedgerAccount.Expense, Salaries), ("5900", "Other expenses", LedgerAccount.Expense, "")
        };

        private readonly ClinicalStore _store;
        private readonly IHospitalContext _hospital;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public LedgerService(ClinicalStore store, IHospitalContext hospital)
        {
            _store = store;
            _hospital = hospital;
            _db = store.Db;
        }

        // ── The books ────────────────────────────────────────────
        /// <summary>Books belong to one hospital. With "All hospitals" chosen there is nothing to show.</summary>
        public int? HospitalId => _hospital.ActiveHospitalId ?? (_hospital.FilterEnabled || _hospital.AllHospitals.Count > 1 ? null : _hospital.HospitalIdForNewRecords ?? _hospital.DefaultHospitalId);
        private int Hospital => HospitalId ?? throw new ClinicalException("Choose one hospital at the top of the page. Every hospital has its own books.");

        private void RequireFinance()
        {
            if (!User.IsManager && !User.IsInRole("Accountant")) throw new ClinicalException("Only an accountant or an administrator can do this.");
        }

        public async Task<LedgerBook?> BookAsync()
        {
            var id = Hospital;
            return await _db.LedgerBooks.FirstOrDefaultAsync(b => b.HospitalId == id);
        }

        private async Task<LedgerBook> RequireBookAsync() => await BookAsync() ?? throw new ClinicalException("The books of this hospital have not been opened yet.");
        private IQueryable<LedgerAccount> Accounts { get { var id = Hospital; return _db.LedgerAccounts.Where(a => a.HospitalId == id); } }
        private IQueryable<LedgerLine> Lines { get { var id = Hospital; return _db.LedgerLines.Where(l => l.LedgerEntry.HospitalId == id); } }

        public async Task OpenAsync(DateTime? startsOn)
        {
            RequireFinance();
            var id = Hospital;
            var start = startsOn?.Date ?? throw new ClinicalException("Enter the first day of the books.");
            if (start > DateTime.Today || start < new DateTime(2000, 1, 1)) throw new ClinicalException("The first day must be from the year 2000 to today.");
            if (await BookAsync() != null) throw new ClinicalException("The books of this hospital are already open.");
            await _store.InTransactionAsync(async () =>
            {
                _db.LedgerBooks.Add(new LedgerBook { HospitalId = id, StartsOn = start, OpenedBy = User.Name });
                foreach (var (code, name, kind, usedFor) in FirstAccounts) _db.LedgerAccounts.Add(new LedgerAccount { HospitalId = id, Code = code, Name = name, Kind = kind, UsedFor = usedFor });
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException) { throw new ClinicalException("Somebody else opened the books at the same moment. Reload the page."); }

                await WriteAsync(id, (await DifferencesAsync(await RequireBookAsync(), id)).Where(p => p.Source == LedgerEntry.Opening).Select(p => (start, p.Document!.Text, p.Source, (int?)p.Id, p.Difference)).ToList());
            });
            await _store.AuditAsync("CREATE", "Ledger", id, $"Books opened from {start:yyyy-MM-dd}");
        }

        public async Task CloseAsync(DateTime? until)
        {
            RequireFinance();
            var book = await RequireBookAsync();
            var day = until?.Date ?? throw new ClinicalException("Enter the last day to close.");
            if (day >= DateTime.Today) throw new ClinicalException("Only days that have passed can be closed.");
            if (day < book.StartsOn) throw new ClinicalException("The day is before the first day of the books.");
            if (book.ClosedUntil >= day) throw new ClinicalException($"The books are already closed until {book.ClosedUntil:dd-MMM-yyyy}.");
            if (await WaitingAsync(book, day) is > 0 and var waiting) throw new ClinicalException($"{waiting} bills, payments or salaries until this day are not posted yet. Post them first.");
            book.ClosedUntil = day;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CLOSE", "Ledger", book.Id, $"Closed until {day:yyyy-MM-dd}");
        }

        public async Task ReopenAsync(DateTime? until, string? reason)
        {
            if (!User.IsManager) throw new ClinicalException("Only an administrator can open closed days again.");
            var book = await RequireBookAsync();
            var why = ClinicalStore.Required(reason, "A reason", 300);
            if (book.ClosedUntil == null) throw new ClinicalException("No days are closed.");
            if (until?.Date >= book.ClosedUntil) throw new ClinicalException("Enter an earlier day, or leave the day empty to open all.");
            var before = book.ClosedUntil;
            book.ClosedUntil = until?.Date < book.StartsOn ? null : until?.Date;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REOPEN", "Ledger", book.Id, $"Closed until {before:yyyy-MM-dd}, now {book.ClosedUntil:yyyy-MM-dd}. {why}");
        }

        // ── Documents of the other modules ───────────────────────
        /// <summary>What a document must have in the books now: use of the account → debit minus credit.</summary>
        private sealed record Document(string Source, int Id, DateTime On, string Text, Dictionary<string, decimal> Amounts);

        private static Dictionary<string, decimal> Amounts(params (string Use, decimal Amount)[] parts) =>
            parts.GroupBy(p => p.Use).Select(g => (g.Key, Sum: g.Sum(p => p.Amount))).Where(g => g.Sum != 0).ToDictionary(g => g.Key, g => g.Sum);

        /// <summary>Cash stays in the till; cards and online payments arrive through a provider; everything else goes to the bank.</summary>
        public static string MoneyAccount(string? method) => (method ?? "").Trim().ToLowerInvariant() switch { "cash" => Cash, "card" or "online" or "upi / wallet" or "upi" => Cards, _ => Bank };

        private async Task<List<Document>> DocumentsAsync(int id)
        {
            var documents = new List<Document>();
            var bills = await _db.Bills.IgnoreQueryFilters().AsNoTracking().Where(b => b.HospitalId == id).Select(b => new { b.Id, b.BillNumber, b.BillDate, b.BillType, b.TotalAmount, b.Status }).ToListAsync();
            documents.AddRange(bills.Select(b => new Document(LedgerEntry.Bill, b.Id, b.BillDate.Date, $"Bill {b.BillNumber}", b.Status == "Cancelled" ? new() : Amounts((Patients, b.TotalAmount), ("Income:" + b.BillType, -b.TotalAmount)))));

            var payments = await _db.Payments.IgnoreQueryFilters().AsNoTracking().Where(p => p.Bill.HospitalId == id && (p.Status == "Completed" || p.Status == "Refunded")).Select(p => new { p.Id, p.PaymentDate, p.Amount, p.PaymentMethod, p.Status, p.Bill.BillNumber }).ToListAsync();
            documents.AddRange(payments.Select(p =>
            {
                var amount = p.Status == "Refunded" ? -Math.Abs(p.Amount) : p.Amount; // as in the transaction reports
                return new Document(LedgerEntry.Payment, p.Id, p.PaymentDate.Date, $"{(amount < 0 ? "Refund" : "Payment")} for bill {p.BillNumber}, {p.PaymentMethod}", Amounts((MoneyAccount(p.PaymentMethod), amount), (Patients, -amount)));
            }));

            var pharmacy = await _db.PharmacyBills.IgnoreQueryFilters().AsNoTracking().Where(b => b.HospitalId == id).Select(b => new { b.Id, b.BillNumber, b.BillDate, b.TotalAmount, b.PaidAmount, b.PaymentMethod, b.Status }).ToListAsync();
            documents.AddRange(pharmacy.Select(b => new Document(LedgerEntry.Pharmacy, b.Id, b.BillDate.Date, $"Pharmacy bill {b.BillNumber}",
                b.Status == "Cancelled" ? new() : Amounts((Patients, b.TotalAmount - b.PaidAmount), (MoneyAccount(b.PaymentMethod), b.PaidAmount), ("Income:Pharmacy", -b.TotalAmount)))));

            // A supplier bill counts when the goods have arrived.
            var purchases = await _db.PurchaseBills.IgnoreQueryFilters().AsNoTracking().Where(b => b.HospitalId == id && b.Status == "Received").Select(b => new { b.Id, b.BillNumber, b.InvoiceDate, b.ReceivedAt, b.TotalAmount, b.TaxAmount, Vendor = b.Vendor.Name }).ToListAsync();
            documents.AddRange(purchases.Select(b => new Document(LedgerEntry.Purchase, b.Id, (b.ReceivedAt ?? b.InvoiceDate).Date, $"Purchase bill {b.BillNumber}, {b.Vendor}", Amounts((Supplies, b.TotalAmount - b.TaxAmount), (Tax, b.TaxAmount), (Suppliers, -b.TotalAmount)))));
            var paid = await _db.VendorPayments.IgnoreQueryFilters().AsNoTracking().Where(p => p.PurchaseBill.HospitalId == id).Select(p => new { p.Id, p.PaymentDate, p.Amount, p.Method, p.PurchaseBill.BillNumber }).ToListAsync();
            documents.AddRange(paid.Select(p => new Document(LedgerEntry.VendorPayment, p.Id, p.PaymentDate.Date, $"Payment of purchase bill {p.BillNumber}, {p.Method}", Amounts((Suppliers, p.Amount), (MoneyAccount(p.Method) == Cash ? Cash : Bank, -p.Amount)))));

            // Staff belong to the hospital that opens after their sign-in, otherwise to the main hospital of the group.
            var main = await _db.Hospitals.IgnoreQueryFilters().Where(h => h.IsActive).OrderByDescending(h => h.IsDefault).ThenBy(h => h.Id).Select(h => h.Id).FirstOrDefaultAsync();
            var own = (await _db.UserHospitalAccesses.IgnoreQueryFilters().AsNoTracking().Select(a => new { a.UserId, a.HospitalId, a.IsDefault }).ToListAsync()).GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.IsDefault).ThenBy(a => a.HospitalId).First().HospitalId);
            foreach (var p in (await _db.PayrollRecords.IgnoreQueryFilters().AsNoTracking().Where(p => p.Status == "Processed" || p.Status == "Paid").ToListAsync()).Where(p => own.GetValueOrDefault(p.StaffId, main) == id))
            {
                // No name in the books: the number of the record leads to it.
                var text = $"Salary {p.PayrollMonth:MMM yyyy}, record {p.Id}";
                var earned = p.PayrollMonth.Date.AddMonths(1).AddDays(-1);
                if (p.CreatedDate.Date < earned) earned = p.CreatedDate.Date;
                documents.Add(new Document(LedgerEntry.Payroll, p.Id, earned, text, Amounts((Salaries, p.NetSalary + p.Deductions), (Deductions, -p.Deductions), (SalariesOwed, -p.NetSalary))));
                if (p.Status == "Paid") documents.Add(new Document(LedgerEntry.PayrollPaid, p.Id, (p.PaymentDate ?? earned).Date, "Payment of " + text.ToLowerInvariant()[..1] + text[1..], Amounts((SalariesOwed, p.NetSalary), (Bank, -p.NetSalary))));
            }
            return documents;
        }

        private async Task<Dictionary<string, LedgerAccount>> ByUseAsync() => (await Accounts.AsNoTracking().Where(a => a.UsedFor != "").ToListAsync()).ToDictionary(a => a.UsedFor);

        /// <summary>Income of a kind without an account of its own goes to the common income account.</summary>
        private static Dictionary<int, decimal> Resolve(Dictionary<string, decimal> amounts, Dictionary<string, LedgerAccount> accounts) =>
            amounts.GroupBy(a => (accounts.GetValueOrDefault(a.Key) ?? (a.Key.StartsWith("Income:", StringComparison.Ordinal) ? accounts[Income] : throw new ClinicalException($"The account for \"{a.Key}\" is missing."))).Id)
                .Select(g => (g.Key, Sum: g.Sum(a => a.Value))).Where(g => g.Sum != 0).ToDictionary(g => g.Key, g => g.Sum);

        private sealed record Posting(Document? Document, string Source, int Id, bool First, Dictionary<int, decimal> Difference);

        /// <summary>Everything that differs between the documents and the books.</summary>
        private async Task<List<Posting>> DifferencesAsync(LedgerBook book, int id)
        {
            var accounts = await ByUseAsync();
            var posted = (await Lines.AsNoTracking().Where(l => l.LedgerEntry.SourceId != null && l.LedgerEntry.Source != LedgerEntry.Reversal)
                    .GroupBy(l => new { l.LedgerEntry.Source, Id = l.LedgerEntry.SourceId!.Value, l.LedgerAccountId }).Select(g => new { g.Key.Source, g.Key.Id, g.Key.LedgerAccountId, Sum = g.Sum(l => l.Debit) - g.Sum(l => l.Credit) }).ToListAsync())
                .GroupBy(p => (p.Source, p.Id)).ToDictionary(g => g.Key, g => g.ToDictionary(p => p.LedgerAccountId, p => p.Sum));
            // The use of an account never changes, so a renamed account does not move old amounts.
            var result = new List<Posting>();
            var seen = new HashSet<(string, int)>();
            var documents = await DocumentsAsync(id);
            // What was open the evening before the first day: unpaid bills, supplier bills and salaries. It follows later corrections of old bills too.
            var open = new Dictionary<string, decimal>();
            foreach (var old in documents.Where(d => d.On < book.StartsOn && !posted.ContainsKey((d.Source, d.Id))))
                foreach (var (use, amount) in old.Amounts.Where(a => a.Key is Patients or Suppliers or SalariesOwed)) open[use] = open.GetValueOrDefault(use) + amount;
            open[OpeningBalance] = -open.Values.Sum();
            documents.Add(new Document(LedgerEntry.Opening, book.Id, book.StartsOn, "Open before the first day: bills of patients, supplier bills and salaries", open));
            foreach (var d in documents)
            {
                var key = (d.Source, d.Id);
                var before = posted.GetValueOrDefault(key);
                seen.Add(key);
                if (before == null && (d.On < book.StartsOn || d.On > DateTime.Today)) continue;
                var difference = Difference(Resolve(d.Amounts, accounts), before);
                if (difference.Count > 0) result.Add(new Posting(d, d.Source, d.Id, before == null, difference));
            }
            // The document is gone, or no longer counts.
            foreach (var (key, before) in posted.Where(p => !seen.Contains(p.Key)))
                if (Difference(new(), before) is { Count: > 0 } difference) result.Add(new Posting(null, key.Source, key.Id, false, difference));
            return result.OrderBy(p => p.First ? p.Document!.On : DateTime.MaxValue).ThenBy(p => p.Id).ToList();
        }

        private static Dictionary<int, decimal> Difference(Dictionary<int, decimal> wanted, Dictionary<int, decimal>? posted) =>
            wanted.Keys.Union(posted?.Keys ?? Enumerable.Empty<int>()).Select(a => (a, Amount: wanted.GetValueOrDefault(a) - (posted?.GetValueOrDefault(a) ?? 0))).Where(x => x.Amount != 0).ToDictionary(x => x.a, x => x.Amount);

        private async Task<int> WaitingAsync(LedgerBook book, DateTime until) =>
            (await DifferencesAsync(book, Hospital)).Count(p => !p.First || p.Document!.On <= until);

        /// <summary>Posts what is new or has changed. Returns how many documents were posted and how many are left.</summary>
        public async Task<(int Posted, int Left)> CollectAsync()
        {
            RequireFinance();
            var id = Hospital;
            var book = await RequireBookAsync();
            var all = await DifferencesAsync(book, id);
            var now = all.Take(AtOnce).ToList();
            await _store.InTransactionAsync(async () =>
            {
                await WriteAsync(id, now.Select(p =>
                {
                    var text = p.First ? p.Document!.Text : p.Document != null ? $"Change: {p.Document.Text}" : $"Removed: {p.Source} with the number {p.Id}";
                    var day = p.First ? p.Document!.On : DateTime.Today;
                    // Closed days stay as they are: what belongs to them comes on the first open day.
                    if (book.ClosedUntil is { } closed && day <= closed) { text += $" (of {day:dd-MMM-yyyy}, days closed)"; day = closed.AddDays(1); }
                    return (day, text, p.Source, (int?)p.Id, p.Difference);
                }).ToList());
                book = await RequireBookAsync();
                book.CollectedAt = DateTime.Now;
                book.CollectedBy = User.Name;
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("POST", "Ledger", book.Id, $"{now.Count} documents posted");
            return (now.Count, all.Count - now.Count);
        }

        /// <summary>Writes postings with the next numbers. Every one must be balanced.</summary>
        private async Task<List<int>> WriteAsync(int id, List<(DateTime Day, string Text, string Source, int? SourceId, Dictionary<int, decimal> Amounts)> postings)
        {
            var number = await _db.LedgerEntries.Where(e => e.HospitalId == id).MaxAsync(e => (int?)e.Number) ?? 0;
            var numbers = new List<int>();
            foreach (var part in postings.Where(p => p.Amounts.Count > 0).Chunk(500))
            {
                var added = new List<LedgerEntry>();
                foreach (var (day, text, source, sourceId, amounts) in part)
                {
                    if (amounts.Values.Sum() != 0) throw new ClinicalException($"\"{text}\" is not balanced. Nothing was posted.");
                    var entry = new LedgerEntry { HospitalId = id, Number = ++number, EntryDate = day, Text = ClinicalStore.Cut(text, 300), Source = source, SourceId = sourceId, PostedBy = User.Name };
                    foreach (var (account, amount) in amounts.OrderByDescending(a => a.Value)) entry.Lines.Add(new LedgerLine { LedgerAccountId = account, Debit = Math.Max(amount, 0), Credit = Math.Max(-amount, 0) });
                    added.Add(entry);
                    numbers.Add(number);
                }
                _db.LedgerEntries.AddRange(added);
                try { await _db.SaveChangesAsync(); }
                catch (DbUpdateException) { throw new ClinicalException("Somebody else posted at the same moment. Nothing was posted. Try again."); }
                foreach (var entry in added) { foreach (var line in entry.Lines) _db.Entry(line).State = EntityState.Detached; _db.Entry(entry).State = EntityState.Detached; }
            }
            return numbers;
        }

        // ── Postings by hand ─────────────────────────────────────
        private static void CheckOpen(LedgerBook book, DateTime day)
        {
            if (day > DateTime.Today) throw new ClinicalException("The day is in the future.");
            if (day < book.StartsOn) throw new ClinicalException($"The books start on {book.StartsOn:dd-MMM-yyyy}.");
            if (book.ClosedUntil >= day) throw new ClinicalException($"The books are closed until {book.ClosedUntil:dd-MMM-yyyy}.");
        }

        public async Task<string> PostAsync(DateTime? on, string? text, IEnumerable<LedgerLineInput> input)
        {
            RequireFinance();
            var id = Hospital;
            var book = await RequireBookAsync();
            var day = on?.Date ?? throw new ClinicalException("Enter the day.");
            CheckOpen(book, day);
            var what = ClinicalStore.Required(text, "The text", 300);
            var lines = input.Where(l => l.AccountId > 0 || l.Debit is not (null or 0) || l.Credit is not (null or 0)).ToList();
            if (lines.Count is < 2 or > 20) throw new ClinicalException("A posting needs two to twenty lines.");
            if (lines.Any(l => l.AccountId <= 0)) throw new ClinicalException("Choose an account for every line.");
            if (lines.Any(l => l.Debit < 0 || l.Credit < 0)) throw new ClinicalException("Amounts cannot be below zero. Use the other side.");
            if (lines.Any(l => (l.Debit ?? 0) > 0 == (l.Credit ?? 0) > 0)) throw new ClinicalException("Every line needs an amount in debit or in credit, not in both.");
            if (lines.Any(l => (l.Debit ?? l.Credit ?? 0) > 9_999_999_999m || decimal.Round(l.Debit ?? 0, 2) != (l.Debit ?? 0) || decimal.Round(l.Credit ?? 0, 2) != (l.Credit ?? 0))) throw new ClinicalException("Enter amounts with at most two decimals.");
            if (lines.Select(l => l.AccountId).Distinct().Count() != lines.Count) throw new ClinicalException("Every account can be there once.");
            decimal debit = lines.Sum(l => l.Debit ?? 0), credit = lines.Sum(l => l.Credit ?? 0);
            if (debit != credit) throw new ClinicalException($"Debit {debit:0.00} and credit {credit:0.00} are not the same.");
            var ids = lines.Select(l => l.AccountId).ToList();
            if (await Accounts.CountAsync(a => ids.Contains(a.Id) && a.IsActive) != ids.Count) throw new ClinicalException("One of the accounts is not in use.");
            var number = 0;
            await _store.InTransactionAsync(async () => number = (await WriteAsync(id, new() { (day, what, LedgerEntry.Manual, null, lines.ToDictionary(l => l.AccountId, l => (l.Debit ?? 0) - (l.Credit ?? 0))) })).Single());
            await _store.AuditAsync("CREATE", "LedgerEntry", number, $"{day:yyyy-MM-dd}, {debit:0.00}: {what}");
            return $"J-{number:D6}";
        }

        public async Task<string> ReverseAsync(int entryId, string? reason)
        {
            RequireFinance();
            var id = Hospital;
            var book = await RequireBookAsync();
            var entry = await _db.LedgerEntries.AsNoTracking().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == entryId && e.HospitalId == id) ?? throw new ClinicalException("The posting was not found.");
            if (entry.Source != LedgerEntry.Manual) throw new ClinicalException("Only a posting made by hand can be reversed. Correct the bill or payment itself; the books follow with the next posting.");
            if (await _db.LedgerEntries.AnyAsync(e => e.HospitalId == id && e.Source == LedgerEntry.Reversal && e.SourceId == entryId)) throw new ClinicalException("This posting is already reversed.");
            var why = ClinicalStore.Required(reason, "A reason", 200);
            CheckOpen(book, DateTime.Today);
            var number = 0;
            await _store.InTransactionAsync(async () => number = (await WriteAsync(id, new() { (DateTime.Today, $"Reversal of {entry.Label}: {why}", LedgerEntry.Reversal, entryId, entry.Lines.ToDictionary(l => l.LedgerAccountId, l => l.Credit - l.Debit)) })).Single());
            await _store.AuditAsync("REVERSE", "LedgerEntry", entry.Number, why);
            return $"J-{number:D6}";
        }

        // ── Accounts ─────────────────────────────────────────────
        public async Task SaveAccountAsync(int? accountId, string? code, string? name, string? kind, bool active)
        {
            RequireFinance();
            await RequireBookAsync();
            var id = Hospital;
            var number = ClinicalStore.Required(code, "The number of the account", 10);
            if (!System.Text.RegularExpressions.Regex.IsMatch(number, "^[0-9]{3,10}$")) throw new ClinicalException("The number of the account needs 3 to 10 digits.");
            var title = ClinicalStore.Required(name, "The name", 120);
            if (await Accounts.AnyAsync(a => a.Code == number && a.Id != (accountId ?? 0))) throw new ClinicalException($"The number {number} is already used.");
            LedgerAccount account;
            if (accountId is > 0)
            {
                account = await Accounts.FirstOrDefaultAsync(a => a.Id == accountId) ?? throw new ClinicalException("The account was not found.");
                if (!active && account.UsedFor.Length > 0) throw new ClinicalException("The program posts to this account. It cannot be taken out of use.");
                if (!active && await Lines.Where(l => l.LedgerAccountId == account.Id).SumAsync(l => l.Debit - l.Credit) != 0) throw new ClinicalException("The account still has a balance. Move it to another account first.");
            }
            else _db.LedgerAccounts.Add(account = new LedgerAccount { HospitalId = id, Kind = ClinicalStore.OneOf(kind, "Kind", LedgerAccount.Kinds) });
            account.Code = number;
            account.Name = title;
            account.IsActive = active;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(accountId is > 0 ? "UPDATE" : "CREATE", "LedgerAccount", account.Id, $"{number} {title}, {(active ? "in use" : "out of use")}");
        }

        // ── Reading ──────────────────────────────────────────────
        public async Task<LedgerOverview> OverviewAsync(DateTime? from, DateTime? until)
        {
            var book = await RequireBookAsync();
            var id = Hospital;
            var last = (until ?? DateTime.Today).Date;
            var first = (from ?? new DateTime(last.Year, last.Month, 1)).Date;
            if (first > last) throw new ClinicalException("The first day is after the last day.");
            var accounts = await Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync();
            var sums = await Lines.AsNoTracking().Where(l => l.LedgerEntry.EntryDate <= last).GroupBy(l => new { l.LedgerAccountId, Before = l.LedgerEntry.EntryDate < first })
                .Select(g => new { g.Key.LedgerAccountId, g.Key.Before, Debit = g.Sum(l => l.Debit), Credit = g.Sum(l => l.Credit) }).ToListAsync();
            var all = await Lines.AsNoTracking().Where(l => l.LedgerAccount.UsedFor == Patients || l.LedgerAccount.UsedFor == Suppliers).GroupBy(l => l.LedgerAccount.UsedFor).Select(g => new { g.Key, Sum = g.Sum(l => l.Debit) - g.Sum(l => l.Credit) }).ToListAsync();
            // The same money counted from the bills. A difference shows a posting that is missing or was made by hand.
            var documents = await DocumentsAsync(id);
            return new LedgerOverview
            {
                Book = book, From = first, Until = last,
                Accounts = accounts.Select(a => new AccountBalance(a, sums.Where(s => s.LedgerAccountId == a.Id && s.Before).Sum(s => s.Debit - s.Credit), sums.Where(s => s.LedgerAccountId == a.Id && !s.Before).Sum(s => s.Debit), sums.Where(s => s.LedgerAccountId == a.Id && !s.Before).Sum(s => s.Credit))).ToList(),
                PatientsInBooks = all.Where(a => a.Key == Patients).Sum(a => a.Sum), PatientsOnBills = documents.Where(d => d.On <= DateTime.Today).Sum(d => d.Amounts.GetValueOrDefault(Patients)),
                SuppliersInBooks = -all.Where(a => a.Key == Suppliers).Sum(a => a.Sum), SuppliersOnBills = -documents.Where(d => d.On <= DateTime.Today).Sum(d => d.Amounts.GetValueOrDefault(Suppliers)),
                NotPosted = (await DifferencesAsync(book, id)).Count
            };
        }

        public async Task<AccountStatement> StatementAsync(int accountId, DateTime? from, DateTime? until)
        {
            await RequireBookAsync();
            var account = await Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId) ?? throw new ClinicalException("The account was not found.");
            var last = (until ?? DateTime.Today).Date;
            var first = (from ?? new DateTime(last.Year, last.Month, 1)).Date;
            if (first > last) throw new ClinicalException("The first day is after the last day.");
            var sign = account.GrowsWithDebit ? 1 : -1;
            var before = sign * await Lines.Where(l => l.LedgerAccountId == accountId && l.LedgerEntry.EntryDate < first).SumAsync(l => l.Debit - l.Credit);
            var rows = await Lines.AsNoTracking().Include(l => l.LedgerEntry).Where(l => l.LedgerAccountId == accountId && l.LedgerEntry.EntryDate >= first && l.LedgerEntry.EntryDate <= last)
                .OrderBy(l => l.LedgerEntry.EntryDate).ThenBy(l => l.LedgerEntry.Number).Take(1001).ToListAsync();
            var balance = before;
            return new AccountStatement(account, first, last, before, rows.Take(1000).Select(l => new AccountLine(l.LedgerEntry, l.Debit, l.Credit, balance += sign * (l.Debit - l.Credit))).ToList(), rows.Count > 1000);
        }
    }
}
