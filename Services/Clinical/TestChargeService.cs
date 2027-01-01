using System.Globalization;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Puts laboratory tests and imaging examinations on the patient's bill when they are ordered, and takes them off when they are cancelled.
namespace MedyxHMS.Services.Clinical
{
    public class TestChargeService
    {
        public const string Setting = "Billing:TestCharges";
        public const string Office = "Admin,SuperAdmin,Accountant";
        private static readonly string[] Open = { TestCharge.NoPrice, TestCharge.RefundDue };

        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;
        public TestChargeService(ClinicalStore store) => (_store, _db) = (store, store.Db);

        public async Task<bool> IsOnAsync() => !string.Equals(await _store.SettingAsync(Setting, "true"), "false", StringComparison.OrdinalIgnoreCase);

        /// <summary>The order and its charge are saved together or not at all.</summary>
        public Task TogetherAsync(Func<Task> work) => _store.InTransactionAsync(work);

        /// <summary>For a new order: one at a time from before its numbers are chosen until it is saved, so two orders never get the same order or sample number.</summary>
        public Task OneAtATimeAsync(Func<Task> work) => TogetherAsync(async () => { await LockAsync(); await work(); });

        // ── Called by the laboratory and imaging services ────────
        public async Task OrderedAsync(LabResult r)
        {
            if (!await IsOnAsync()) return;
            var test = await _db.LabTests.AsNoTracking().FirstAsync(t => t.Id == r.LabTestId);
            await OrderedAsync(TestCharge.Laboratory, r.Id, r.PatientId, r.HospitalId, r.OrderNumber, test.Id, test.TestName, test.Price);
        }

        public async Task OrderedAsync(RadiologyResult r)
        {
            if (!await IsOnAsync()) return;
            var test = await _db.RadiologyTests.AsNoTracking().FirstAsync(t => t.Id == r.RadiologyTestId);
            await OrderedAsync(TestCharge.Imaging, r.Id, r.PatientId, r.HospitalId, r.OrderNumber, test.Id, test.TestName, test.Price);
        }

        private Task OrderedAsync(string source, int resultId, int patientId, int? hospitalId, string number, int testId, string name, decimal price) => TogetherAsync(async () =>
        {
            await LockAsync();
            if (await FindAsync(source, resultId) != null) return;
            var charge = new TestCharge
            {
                Source = source, ResultId = resultId, PatientId = patientId, HospitalId = hospitalId, OrderNumber = ClinicalStore.Cut(number, 60), TestId = testId, TestName = ClinicalStore.Cut(name, 200),
                Amount = price, Status = price > 0 ? TestCharge.Charged : TestCharge.NoPrice, CreatedBy = ClinicalStore.Cut(_store.User.Name, 200)
            };
            _db.TestCharges.Add(charge);
            if (price > 0) await PutOnBillAsync(charge);
            await _db.SaveChangesAsync();
            if (price <= 0) await TellOfficeAsync(charge, "A test has no price", $"{charge.TestName} (order {charge.OrderNumber}) has no price in the price list and is not on a bill.");
        });

        /// <summary>
        /// Follows the status of the test. Tests ordered before charges were made automatically have no row here and are left alone:
        /// they may be on a bill that was written by hand.
        /// </summary>
        public Task FollowAsync(string source, int resultId, bool cancelled) => TogetherAsync(async () =>
        {
            if (!await _db.TestCharges.IgnoreQueryFilters().AnyAsync(c => c.Source == source && c.ResultId == resultId)) return;
            await LockAsync();
            var charge = (await FindAsync(source, resultId))!;
            if (cancelled && charge.Status == TestCharge.NoPrice) Mark(charge, TestCharge.Removed, "The test was cancelled.");
            else if (cancelled && charge.Status == TestCharge.Charged)
            {
                if (await TakeOffAsync(charge)) Mark(charge, TestCharge.Removed, "The test was cancelled.");
                else
                {
                    Mark(charge, TestCharge.RefundDue, "The test was cancelled after money was paid.");
                    await _db.SaveChangesAsync();
                    await TellOfficeAsync(charge, "A cancelled test was paid", $"{charge.TestName} (order {charge.OrderNumber}) was cancelled, but its bill was paid. Decide about the money.");
                }
            }
            else if (!cancelled && charge.Status == TestCharge.RefundDue) Mark(charge, TestCharge.Charged, "The test was taken up again.");
            else if (!cancelled && charge.Status == TestCharge.Removed)
            {
                Mark(charge, charge.Amount > 0 ? TestCharge.Charged : TestCharge.NoPrice, "The test was taken up again.");
                if (charge.Amount > 0) await PutOnBillAsync(charge);
            }
            await _db.SaveChangesAsync();
        });

        // ── The page of the office ───────────────────────────────
        public async Task<List<TestCharge>> ListAsync(DateTime from, DateTime to)
        {
            RequireOffice();
            var end = to.Date.AddDays(1);
            // What needs a decision is shown whatever the dates say.
            return await _db.TestCharges.AsNoTracking().Include(c => c.Patient).Include(c => c.Bill).Where(c => Open.Contains(c.Status) || (c.CreatedAt >= from.Date && c.CreatedAt < end))
                .OrderByDescending(c => c.Id).Take(1000).ToListAsync();
        }

        /// <summary>The prices the list has today, for tests that had none when they were ordered.</summary>
        public async Task<Dictionary<int, decimal>> PricesTodayAsync(IEnumerable<TestCharge> charges)
        {
            var open = charges.Where(c => c.Status == TestCharge.NoPrice).ToList();
            var lab = open.Where(c => c.Source == TestCharge.Laboratory).Select(c => c.TestId).ToList();
            var imaging = open.Where(c => c.Source == TestCharge.Imaging).Select(c => c.TestId).ToList();
            var labPrices = await _db.LabTests.Where(t => lab.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Price);
            var imagingPrices = await _db.RadiologyTests.Where(t => imaging.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Price);
            return open.ToDictionary(c => c.Id, c => (c.Source == TestCharge.Laboratory ? labPrices : imagingPrices).GetValueOrDefault(c.TestId));
        }

        public Task PriceAsync(int id, decimal amount) => DecideAsync(id, "CHARGE", async charge =>
        {
            if (charge.Status != TestCharge.NoPrice) throw new ClinicalException("This test is not waiting for a price.");
            if (amount <= 0 || amount > 10_000_000 || decimal.Round(amount, 2) != amount) throw new ClinicalException("Enter a price above zero with at most two decimals.");
            charge.Amount = amount;
            Mark(charge, TestCharge.Charged, "The office entered the price.");
            await PutOnBillAsync(charge);
        });

        public Task WaiveAsync(int id, string? reason) => DecideAsync(id, "WAIVE", async charge =>
        {
            var why = ClinicalStore.Required(reason, "A reason", 300);
            if (charge.Status is not (TestCharge.NoPrice or TestCharge.Charged)) throw new ClinicalException($"This charge is \"{charge.Status}\" already.");
            if (charge.Status == TestCharge.Charged && !await TakeOffAsync(charge)) throw new ClinicalException("Money was paid on this bill, or an online payment is under way. The charge cannot be taken off.");
            Mark(charge, TestCharge.Waived, why);
        });

        /// <summary>A cancelled test that was paid: books the money given back, when more was paid than is left to pay, and takes the test off the bill.</summary>
        public Task SettleAsync(int id, string? method, string? reason) => DecideAsync(id, "REFUND", async charge =>
        {
            if (charge.Status != TestCharge.RefundDue) throw new ClinicalException("There is nothing to give back for this test.");
            var way = ClinicalStore.OneOf(method, "How the money was given back", "Cash", "Card", "Bank Transfer");
            var why = ClinicalStore.Required(reason, "A reason", 300);
            var bill = await BillAsync(charge.BillId!.Value);
            if (await PaymentUnderWayAsync(bill.Id)) throw new ClinicalException("An online payment of this bill is under way. Wait until it is finished.");
            var back = bill.PaidAmount - (bill.TotalAmount - charge.Amount);
            if (back > 0)
            {
                _db.Payments.Add(new Payment
                {
                    BillId = bill.Id, Amount = -back, PaymentMethod = way, TransactionId = Guid.NewGuid().ToString("N").ToUpperInvariant(), PaymentGateway = "Internal", Status = "Completed",
                    Notes = ClinicalStore.Cut($"Refund for cancelled {charge.TestName}, order {charge.OrderNumber}: {why}", 500), PaymentDate = DateTime.Now, ProcessedBy = _store.User.Name
                });
                bill.PaidAmount -= back;
                await _db.SaveChangesAsync(); // the bill is read again below
            }
            if (!await TakeOffAsync(charge)) throw new ClinicalException("The charge could not be taken off. Open the page again.");
            Mark(charge, TestCharge.Removed, back > 0 ? $"{back.ToString("0.00", CultureInfo.InvariantCulture)} given back ({way}): {why}" : why);
        });

        public async Task SwitchAsync(bool on)
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can change this.");
            var setting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == Setting);
            if (setting == null) _db.Settings.Add(setting = new Setting { Key = Setting, Type = "bool", Category = "Billing", Description = "Ordered tests go on the bill by themselves.", IsSystem = true, CreatedDate = DateTime.Now });
            (setting.Value, setting.ModifiedDate, setting.ModifiedBy) = (on ? "true" : "false", DateTime.Now, _store.User.Name);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "Setting", Setting, on ? "on" : "off");
        }

        private void RequireOffice()
        {
            if (!Office.Split(',').Any(_store.User.IsInRole)) throw new ClinicalException("Only an accountant or an administrator can do this.");
        }

        private async Task DecideAsync(int id, string action, Func<TestCharge, Task> work)
        {
            RequireOffice();
            var what = "";
            await TogetherAsync(async () =>
            {
                await LockAsync();
                // Only a charge of the own hospital.
                var charge = await _db.TestCharges.FirstOrDefaultAsync(c => c.Id == id) ?? throw new ClinicalException("The charge was not found.");
                await _db.Entry(charge).ReloadAsync();
                await work(charge);
                await _db.SaveChangesAsync();
                what = $"{charge.Source} order {charge.OrderNumber}, {charge.Amount.ToString("0.00", CultureInfo.InvariantCulture)}: {charge.Status}. {charge.Note}";
            });
            await _store.AuditAsync(action, "TestCharge", id, what);
        }

        // ── Bills ────────────────────────────────────────────────
        /// <summary>One at a time until the transaction ends: two orders at the same moment must not make the same bill number or overwrite each other's sum.</summary>
        private async Task LockAsync()
        {
            if (_db.Database.IsSqlServer())
                await _db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r = sp_getapplock N'Medyx.TestCharges', N'Exclusive', N'Transaction', 20000; IF @r < 0 THROW 51000, N'The bills are busy. Try again.', 1;");
        }

        private async Task<TestCharge?> FindAsync(string source, int resultId)
        {
            var charge = await _db.TestCharges.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Source == source && c.ResultId == resultId);
            if (charge != null) await _db.Entry(charge).ReloadAsync();
            return charge;
        }

        /// <summary>The bill as it is now, kept from payments until the transaction ends.</summary>
        private async Task<Bill> BillAsync(int id)
        {
            if (_db.Database.IsSqlServer()) await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Bills WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}");
            var bill = await _db.Bills.IgnoreQueryFilters().FirstAsync(b => b.Id == id);
            await _db.Entry(bill).ReloadAsync();
            return bill;
        }

        private Task<bool> PaymentUnderWayAsync(int billId) =>
            _db.PaymentOrders.IgnoreQueryFilters().AnyAsync(o => o.BillId == billId && (o.Status == PaymentOrder.Started || o.Status == PaymentOrder.Review));

        /// <summary>Adds the test to today's unpaid laboratory or imaging bill of the patient, or opens one.</summary>
        private async Task PutOnBillAsync(TestCharge charge)
        {
            var today = DateTime.Today;
            var mark = BillNote(charge.Source);
            var open = await _db.Bills.IgnoreQueryFilters()
                .Where(b => b.PatientId == charge.PatientId && b.HospitalId == charge.HospitalId && b.BillType == charge.Source && b.Notes == mark && b.Status == "Unpaid" && b.PaidAmount == 0 && b.BillDate >= today)
                .OrderByDescending(b => b.Id).Select(b => (int?)b.Id).FirstOrDefaultAsync();
            var bill = open == null ? null : await BillAsync(open.Value);
            // Paid while we looked, or being paid online now: the next test gets a bill of its own.
            if (bill != null && (bill.Status != "Unpaid" || bill.PaidAmount != 0 || await PaymentUnderWayAsync(bill.Id))) bill = null;
            if (bill == null)
            {
                var prefix = $"TST{DateTime.Now:yyyyMMdd}";
                var numbers = await _db.Bills.IgnoreQueryFilters().Where(b => b.BillNumber.StartsWith(prefix)).Select(b => b.BillNumber).ToListAsync();
                var next = numbers.Select(n => int.TryParse(n[prefix.Length..], out var v) ? v : 0).DefaultIfEmpty(0).Max() + 1;
                bill = new Bill
                {
                    BillNumber = $"{prefix}{next:D4}", PatientId = charge.PatientId, HospitalId = charge.HospitalId, BillDate = today, DueDate = today.AddDays(7), BillType = charge.Source,
                    Status = "Unpaid", Notes = mark, CreatedBy = _store.User.Name, CreatedDate = DateTime.Now
                };
                _db.Bills.Add(bill);
            }
            var line = new BillItem { Bill = bill, ItemName = charge.TestName, ItemType = "Test", Quantity = 1, UnitPrice = charge.Amount, TotalPrice = charge.Amount, Description = $"Order {charge.OrderNumber}", CreatedDate = DateTime.Now };
            _db.BillItems.Add(line);
            bill.TotalAmount += charge.Amount;
            bill.PendingAmount = bill.TotalAmount - bill.PaidAmount;
            bill.UpdatedDate = DateTime.Now;
            await _db.SaveChangesAsync();
            (charge.BillId, charge.BillItemId) = (bill.Id, line.Id);
        }

        public static string BillNote(string source) => source == TestCharge.Laboratory ? "Laboratory tests, added when ordered" : "Imaging examinations, added when ordered";

        /// <summary>False when more was paid than the rest of the bill costs, or an online payment is under way.</summary>
        private async Task<bool> TakeOffAsync(TestCharge charge)
        {
            var bill = await BillAsync(charge.BillId!.Value);
            var rest = bill.TotalAmount - charge.Amount;
            if (bill.PaidAmount > rest || await PaymentUnderWayAsync(bill.Id)) return false;
            if (await _db.BillItems.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == charge.BillItemId && i.BillId == bill.Id) is { } line) _db.BillItems.Remove(line);
            bill.TotalAmount = rest;
            bill.PendingAmount = rest - bill.PaidAmount;
            bill.Status = rest == 0 ? "Cancelled" : bill.PendingAmount <= 0 ? "Paid" : bill.PaidAmount > 0 ? "Partially Paid" : "Unpaid";
            bill.UpdatedDate = DateTime.Now;
            charge.BillItemId = null;
            return true;
        }

        private void Mark(TestCharge charge, string status, string note) =>
            (charge.Status, charge.Note, charge.ChangedAt, charge.ChangedBy) = (status, ClinicalStore.Cut(note, 500), DateTime.Now, ClinicalStore.Cut(_store.User.Name, 200));

        private Task TellOfficeAsync(TestCharge charge, string title, string message) => _store.NotifyRolesAsync(title, message, "Billing", "TestCharge", charge.Id, Office.Split(','));
    }
}
