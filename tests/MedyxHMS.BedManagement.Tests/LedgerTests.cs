using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: The books: what is posted from bills and payments, that changes follow, and that debit always equals credit.
public class LedgerTests
{
    private static readonly DateTime Start = DateTime.Today.AddDays(-30);
    private static async Task<ClinicalException> Refused(Func<Task> work) => await Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static LedgerService Books(World w, string role = "Accountant", int? hospital = 1) => new(w.Store(role), new HospitalContext { ActiveHospitalId = hospital, FilterEnabled = hospital != null });

    private static World Group()
    {
        var w = new World("Admin");
        w.Db.Hospitals.AddRange(new Hospital { Id = 1, Name = "One", Code = "H1", IsActive = true, IsDefault = true }, new Hospital { Id = 2, Name = "Two", Code = "H2", IsActive = true });
        w.Db.SaveChanges();
        return w;
    }

    private static Bill Bill(World w, decimal total, int day = -5, string type = "OPD", int hospital = 1, params (string Method, decimal Amount)[] paid)
    {
        var bill = new Bill { HospitalId = hospital, BillNumber = "B-" + Guid.NewGuid().ToString("N")[..8], PatientId = 1, BillDate = DateTime.Today.AddDays(day), TotalAmount = total, Status = "Unpaid", BillType = type };
        foreach (var (method, amount) in paid) bill.Payments.Add(new Payment { Amount = amount, PaymentMethod = method, PaymentDate = DateTime.Today.AddDays(day), Status = "Completed" });
        w.Db.Bills.Add(bill);
        w.Db.SaveChanges();
        return bill;
    }

    private static async Task<decimal> Balance(LedgerService books, string code) => (await books.OverviewAsync(null, null)).Accounts.Single(a => a.Account.Code == code).Shown;

    private static async Task Balanced(World w, LedgerService books)
    {
        foreach (var e in await w.Db.LedgerEntries.AsNoTracking().Include(e => e.Lines).ToListAsync())
        {
            Assert.Equal(e.Lines.Sum(l => l.Debit), e.Lines.Sum(l => l.Credit));
            Assert.All(e.Lines, l => Assert.True(l.Debit >= 0 && l.Credit >= 0 && (l.Debit == 0) != (l.Credit == 0)));
        }
        var view = await books.OverviewAsync(null, null);
        Assert.True(view.Balanced);
        Assert.Equal(view.Of(LedgerAccount.Asset), view.Of(LedgerAccount.Liability) + view.Of(LedgerAccount.Equity) + view.Result);
    }

    [Fact]
    public async Task BillsAndPayments_ArePostedOnce()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        Bill(w, 100, paid: new[] { ("Cash", 60m), ("Card", 10m) });
        Bill(w, 200, type: "IPD", paid: new[] { ("Insurance", 200m) });
        Bill(w, 30, type: "BloodBank");
        Assert.Equal((6, 0), await books.CollectAsync());
        Assert.Equal((0, 0), await books.CollectAsync());
        Assert.Equal(60, await Balance(books, "1000"));
        Assert.Equal(200, await Balance(books, "1010"));
        Assert.Equal(10, await Balance(books, "1020"));
        Assert.Equal(60, await Balance(books, "1100"));
        Assert.Equal(100, await Balance(books, "4010"));
        Assert.Equal(200, await Balance(books, "4020"));
        Assert.Equal(30, await Balance(books, "4000"));
        var view = await books.OverviewAsync(Start, null);
        Assert.Equal((60, 60, 330, 0), ((int)view.PatientsInBooks, (int)view.PatientsOnBills, (int)view.Result, view.NotPosted));
        await Balanced(w, books);
    }

    [Fact]
    public async Task ChangedCancelledAndRefundedBills_AreFollowedWithTheDifferenceOnly()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        var bill = Bill(w, 100, paid: new[] { ("Cash", 100m) });
        await books.CollectAsync();
        bill.TotalAmount = 120;
        await w.Db.SaveChangesAsync();
        Assert.Equal((1, 0), await books.CollectAsync());
        var change = await w.Db.LedgerEntries.AsNoTracking().Include(e => e.Lines).OrderBy(e => e.Id).LastAsync();
        Assert.Equal((20m, DateTime.Today), (change.Lines.Sum(l => l.Debit), change.EntryDate));
        w.Db.Payments.Add(new Payment { BillId = bill.Id, Amount = -100, PaymentMethod = "Cash", PaymentDate = DateTime.Now, Status = "Completed" });
        bill.Status = "Cancelled";
        await w.Db.SaveChangesAsync();
        await books.CollectAsync();
        foreach (var code in new[] { "1000", "1100", "4010" }) Assert.Equal(0, await Balance(books, code));
        await Balanced(w, books);
    }

    [Fact]
    public async Task ADeletedPayment_IsTakenBack()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        var bill = Bill(w, 100, paid: new[] { ("Cash", 40m) });
        await books.CollectAsync();
        w.Db.Payments.Remove(bill.Payments.Single());
        await w.Db.SaveChangesAsync();
        await books.CollectAsync();
        Assert.Equal((0m, 100m), (await Balance(books, "1000"), await Balance(books, "1100")));
        await Balanced(w, books);
    }

    [Fact]
    public async Task WhatWasOpenBefore_IsOnePosting_AndFollowsLaterCorrections()
    {
        var w = Group();
        var old = Bill(w, 500, day: -60, paid: new[] { ("Cash", 100m) });
        var books = Books(w);
        await books.OpenAsync(Start);
        Assert.Equal(400, await Balance(books, "1100"));
        Assert.Equal(400, await Balance(books, "3000"));
        Assert.Equal(0, await Balance(books, "4010"));
        w.Db.Payments.Add(new Payment { BillId = old.Id, Amount = 150, PaymentMethod = "Cash", PaymentDate = DateTime.Now, Status = "Completed" });
        await w.Db.SaveChangesAsync();
        Assert.Equal((1, 0), await books.CollectAsync());
        Assert.Equal(250, await Balance(books, "1100"));
        old.Status = "Cancelled";
        await w.Db.SaveChangesAsync();
        await books.CollectAsync();
        var view = await books.OverviewAsync(null, null);
        Assert.Equal(view.PatientsOnBills, view.PatientsInBooks);
        await Balanced(w, books);
    }

    [Fact]
    public async Task PharmacyPurchasesAndSalaries_ArePosted()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        w.Db.PharmacyBills.Add(new PharmacyBill { HospitalId = 1, BillNumber = "PH1", PatientId = 1, BillDate = DateTime.Today, TotalAmount = 50, PaidAmount = 20, Status = "Pending", PaymentMethod = "Cash", Notes = "", CreatedBy = "t" });
        w.Db.Vendors.Add(new Vendor { Id = 1, Name = "Supplier" });
        w.Db.PurchaseBills.Add(new PurchaseBill { Id = 1, HospitalId = 1, BillNumber = "PB1", VendorId = 1, VendorInvoiceNumber = "1", Status = "Received", ReceivedAt = DateTime.Now, TotalAmount = 110, TaxAmount = 10 });
        w.Db.PurchaseBills.Add(new PurchaseBill { Id = 2, HospitalId = 1, BillNumber = "PB2", VendorId = 1, VendorInvoiceNumber = "2", Status = "Approved", TotalAmount = 999 });
        w.Db.VendorPayments.Add(new VendorPayment { PurchaseBillId = 1, Amount = 60 });
        w.Db.PayrollRecords.AddRange(
            new PayrollRecord { StaffId = "a", PayrollMonth = DateTime.Today, BasicSalary = 1000, Deductions = 200, NetSalary = 800, Status = "Paid", PaymentDate = DateTime.Today },
            new PayrollRecord { StaffId = "b", PayrollMonth = DateTime.Today, BasicSalary = 500, NetSalary = 500, Status = "Processed" },
            new PayrollRecord { StaffId = "c", PayrollMonth = DateTime.Today, BasicSalary = 500, NetSalary = 500, Status = "Pending" },
            new PayrollRecord { StaffId = "other", PayrollMonth = DateTime.Today, BasicSalary = 300, NetSalary = 300, Status = "Processed" });
        w.Db.UserHospitalAccesses.Add(new UserHospitalAccess { UserId = "other", HospitalId = 2, IsDefault = true });
        await w.Db.SaveChangesAsync();
        await books.CollectAsync();
        var expected = new Dictionary<string, decimal> { ["1000"] = 20, ["1100"] = 30, ["4050"] = 50, ["5000"] = 100, ["1500"] = 10, ["2000"] = 50, ["1010"] = -860, ["5100"] = 1500, ["2110"] = 200, ["2100"] = 500 };
        foreach (var (code, amount) in expected) Assert.Equal((code, amount), (code, await Balance(books, code)));
        await Balanced(w, books);
    }

    [Fact]
    public async Task EveryHospital_HasItsOwnBooks()
    {
        var w = Group();
        Bill(w, 100);
        Bill(w, 70, hospital: 2);
        var (one, two) = (Books(w), Books(w, hospital: 2));
        await one.OpenAsync(Start);
        await two.OpenAsync(Start);
        await one.CollectAsync();
        await two.CollectAsync();
        Assert.Equal((100m, 70m), (await Balance(one, "1100"), await Balance(two, "1100")));
        Assert.Equal(new[] { 1, 1 }, w.Db.LedgerEntries.Select(e => e.Number).ToArray());
        await Refused(() => Books(w, hospital: null).BookAsync());
        var foreign = w.Db.LedgerAccounts.First(a => a.HospitalId == 2).Id;
        await Refused(() => one.StatementAsync(foreign, null, null));
        await Refused(() => one.PostAsync(DateTime.Today, "x", new[] { new LedgerLineInput { AccountId = foreign, Debit = 1 }, new LedgerLineInput { AccountId = w.Db.LedgerAccounts.First(a => a.HospitalId == 1).Id, Credit = 1 } }));
    }

    [Fact]
    public async Task PostingsByHand_MustBeBalanced_AndAreReversedNotChanged()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        int A(string code) => w.Db.LedgerAccounts.Single(a => a.Code == code).Id;
        LedgerLineInput L(string code, decimal? debit = null, decimal? credit = null) => new() { AccountId = A(code), Debit = debit, Credit = credit };
        await Refused(() => books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", 100), L("1010", credit: 99) }));
        await Refused(() => books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", 100) }));
        await Refused(() => books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", 100, 100), L("1010", 5, 5) }));
        await Refused(() => books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", -100), L("1010", credit: -100) }));
        await Refused(() => books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", 0.001m), L("1010", credit: 0.001m) }));
        await Refused(() => books.PostAsync(DateTime.Today, "", new[] { L("5900", 100), L("1010", credit: 100) }));
        await Refused(() => books.PostAsync(DateTime.Today.AddDays(1), "Rent", new[] { L("5900", 100), L("1010", credit: 100) }));
        await Refused(() => books.PostAsync(Start.AddDays(-1), "Rent", new[] { L("5900", 100), L("1010", credit: 100) }));
        await Refused(() => Books(w, "Doctor").PostAsync(DateTime.Today, "Rent", new[] { L("5900", 100), L("1010", credit: 100) }));
        Assert.Empty(w.Db.LedgerEntries);
        Assert.Equal("J-000001", await books.PostAsync(DateTime.Today, "Rent", new[] { L("5900", 100), L("1010", credit: 100) }));
        Assert.Equal(100, await Balance(books, "5900"));
        await books.ReverseAsync(1, "Wrong month");
        Assert.Equal(0, await Balance(books, "5900"));
        Assert.Contains("already", (await Refused(() => books.ReverseAsync(1, "again"))).Message);
        await Refused(() => books.ReverseAsync(2, "a reversal"));
        Assert.Equal((0, 0), await books.CollectAsync());
        await Balanced(w, books);
    }

    [Fact]
    public async Task ClosedDays_ReceiveNothingMore()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        var bill = Bill(w, 100, day: -20);
        Assert.Contains("not posted yet", (await Refused(() => books.CloseAsync(DateTime.Today.AddDays(-10)))).Message);
        await books.CollectAsync();
        await books.CloseAsync(DateTime.Today.AddDays(-10));
        Bill(w, 40, day: -15);
        await books.CollectAsync();
        var late = await w.Db.LedgerEntries.OrderBy(e => e.Id).LastAsync();
        Assert.Equal(DateTime.Today.AddDays(-9), late.EntryDate);
        Assert.Contains("days closed", late.Text);
        var accounts = w.Db.LedgerAccounts.ToList();
        var lines = new[] { new LedgerLineInput { AccountId = accounts[0].Id, Debit = 1 }, new LedgerLineInput { AccountId = accounts[1].Id, Credit = 1 } };
        await Refused(() => books.PostAsync(DateTime.Today.AddDays(-10), "x", lines));
        await Refused(() => books.CloseAsync(DateTime.Today));
        await Refused(() => books.CloseAsync(DateTime.Today.AddDays(-11)));
        await Refused(() => books.ReopenAsync(null, "x"));
        await Refused(() => Books(w, "Admin").ReopenAsync(null, ""));
        await Books(w, "Admin").ReopenAsync(null, "Correction of the auditor");
        await books.PostAsync(DateTime.Today.AddDays(-10), "x", lines);
        await Balanced(w, books);
    }

    [Fact]
    public async Task TheStatement_RunsFromTheBalanceBefore()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        Bill(w, 100, day: -20, paid: new[] { ("Cash", 30m) });
        Bill(w, 50, day: -2);
        await books.CollectAsync();
        var s = await books.StatementAsync(w.Db.LedgerAccounts.Single(a => a.Code == "1100").Id, DateTime.Today.AddDays(-10), DateTime.Today);
        Assert.Equal((70m, 120m), (s.Before, s.Lines.Single().Balance));
        var income = await books.StatementAsync(w.Db.LedgerAccounts.Single(a => a.Code == "4010").Id, Start, DateTime.Today);
        Assert.Equal(new[] { 100m, 150m }, income.Lines.Select(l => l.Balance).ToArray());
    }

    [Fact]
    public async Task Accounts_OfTheProgram_CannotBeSwitchedOff()
    {
        var w = Group();
        var books = Books(w);
        await books.OpenAsync(Start);
        var cash = w.Db.LedgerAccounts.Single(a => a.Code == "1000");
        await Refused(() => books.SaveAccountAsync(cash.Id, "1000", "Till", null, false));
        await Refused(() => books.SaveAccountAsync(cash.Id, "1010", "Till", null, true));
        await books.SaveAccountAsync(cash.Id, "1001", "Till", null, true);
        Bill(w, 10, paid: new[] { ("Cash", 10m) });
        await books.CollectAsync();
        Assert.Equal(10, await Balance(books, "1001"));
        await books.SaveAccountAsync(null, "5200", "Rent", "Expense", true);
        await Refused(() => books.SaveAccountAsync(null, "5200", "Again", "Expense", true));
        await Refused(() => books.SaveAccountAsync(null, "52a", "Text", "Expense", true));
        await Refused(() => books.SaveAccountAsync(null, "5300", "Kind", "Something", true));
        await Refused(() => books.OpenAsync(Start));
    }
}
