using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Ordered tests on the bill. Locks and two orders at the same moment need SQL Server: tests/browser/test-charges.js. All records are synthetic.</summary>
public class TestChargeTests
{
    private readonly ClinicalSafetyTests.World _w = new("Accountant");
    private ApplicationDbContext Db => _w.Db;
    private readonly TestChargeService _charges;
    private readonly LabService _lab;
    private readonly RadiologyService _imaging;

    public TestChargeTests()
    {
        Db.LabTests.AddRange(new LabTest { Id = 1, TestName = "Count", Price = 350, IsActive = true }, new LabTest { Id = 2, TestName = "Sugar", Price = 80, IsActive = true }, new LabTest { Id = 3, TestName = "New test", Price = 0, IsActive = true });
        Db.RadiologyTests.Add(new RadiologyTest { Id = 1, TestName = "Picture", TestCode = "P", Category = "X-Ray", Description = "", SpecialInstructions = "", Price = 300, IsActive = true });
        Db.SaveChanges();
        _charges = new TestChargeService(_w.Store("Accountant"));
        _lab = new LabService(Db, new LabTraceabilityService(Db, new HttpContextAccessor()), _charges);
        _imaging = new RadiologyService(Db, _charges);
    }

    private Task<LabResult> Order(int test = 1) => _lab.CreateLabResultAsync(new LabResult { PatientId = 1, LabTestId = test, OrderDate = DateTime.Now });
    private TestCharge Charge(LabResult r) => Db.TestCharges.Single(c => c.Source == TestCharge.Laboratory && c.ResultId == r.Id);
    private Bill BillOf(TestCharge c) => Db.Bills.Include(b => b.BillItems).Single(b => b.Id == c.BillId);

    private void Pay(Bill bill, decimal amount)
    {
        bill.PaidAmount += amount; bill.PendingAmount = bill.TotalAmount - bill.PaidAmount; bill.Status = bill.PendingAmount == 0 ? "Paid" : "Partially Paid";
        Db.Payments.Add(new Payment { BillId = bill.Id, Amount = amount, PaymentMethod = "Cash", Status = "Completed" });
        Db.SaveChanges();
    }

    [Fact]
    public async Task Tests_of_one_day_go_on_one_bill_and_imaging_on_its_own()
    {
        var first = await Order(1); var second = await Order(2);
        var picture = await _imaging.CreateRadiologyResultAsync(new RadiologyResult { PatientId = 1, RadiologyTestId = 1, OrderDate = DateTime.Now });

        var bill = BillOf(Charge(first));
        Assert.Equal(bill.Id, Charge(second).BillId);
        Assert.Equal((430m, 430m, "Unpaid", "Lab", 2), (bill.TotalAmount, bill.PendingAmount, bill.Status, bill.BillType, bill.BillItems.Count));
        var other = BillOf(Db.TestCharges.Single(c => c.Source == TestCharge.Imaging && c.ResultId == picture.Id));
        Assert.Equal((300m, "Radiology"), (other.TotalAmount, other.BillType));
        Assert.NotEqual(bill.BillNumber, other.BillNumber);
    }

    [Fact]
    public async Task A_test_is_charged_once_whatever_happens_to_its_result()
    {
        var r = await Order();
        await _charges.OrderedAsync(r);
        await _lab.UpdateLabResultAsync(new LabResult { Id = r.Id, ResultValue = "5", Status = "In Progress" });
        await _lab.UpdateLabResultStatusAsync(r.Id, "Completed");
        Assert.Equal((350m, 1), (BillOf(Charge(r)).TotalAmount, Db.BillItems.Count()));
    }

    [Fact]
    public async Task The_price_of_the_order_stays_when_the_list_changes()
    {
        var r = await Order();
        Db.LabTests.Find(1)!.Price = 999; Db.SaveChanges();
        await _lab.UpdateLabResultStatusAsync(r.Id, "Completed");
        Assert.Equal(350m, BillOf(Charge(r)).TotalAmount);
    }

    [Fact]
    public async Task A_cancelled_test_comes_off_and_an_empty_bill_is_cancelled()
    {
        var first = await Order(1); var second = await Order(2);
        await _lab.UpdateLabResultStatusAsync(first.Id, "Cancelled");
        var bill = BillOf(Charge(second));
        Assert.Equal((80m, 80m, "Unpaid", 1), (bill.TotalAmount, bill.PendingAmount, bill.Status, bill.BillItems.Count));
        Assert.Equal(TestCharge.Removed, Charge(first).Status);

        await _lab.DeleteLabResultAsync(second.Id);
        bill = BillOf(Db.TestCharges.Single(c => c.ResultId == second.Id));
        Assert.Equal((0m, "Cancelled", 0), (bill.TotalAmount, bill.Status, bill.BillItems.Count));
    }

    [Fact]
    public async Task A_test_taken_up_again_is_charged_again()
    {
        var r = await Order();
        await _lab.UpdateLabResultStatusAsync(r.Id, "Cancelled");
        await _lab.UpdateLabResultStatusAsync(r.Id, "Ordered");
        Assert.Equal((TestCharge.Charged, 350m, "Unpaid"), (Charge(r).Status, BillOf(Charge(r)).TotalAmount, BillOf(Charge(r)).Status));
    }

    [Fact]
    public async Task A_bill_with_money_on_it_gets_no_further_tests()
    {
        var first = await Order(1); Pay(BillOf(Charge(first)), 100);
        var second = await Order(2);
        Assert.NotEqual(Charge(first).BillId, Charge(second).BillId);
    }

    [Fact]
    public async Task A_bill_being_paid_online_is_not_changed()
    {
        var first = await Order(1);
        Db.PaymentOrders.Add(new PaymentOrder { BillId = Charge(first).BillId!.Value, Reference = "R1", Status = PaymentOrder.Started }); Db.SaveChanges();
        var second = await Order(2);
        Assert.NotEqual(Charge(first).BillId, Charge(second).BillId);
        await _lab.UpdateLabResultStatusAsync(first.Id, "Cancelled");
        Assert.Equal((TestCharge.RefundDue, 350m), (Charge(first).Status, BillOf(Charge(first)).TotalAmount));
        await Assert.ThrowsAsync<ClinicalException>(() => _charges.SettleAsync(Charge(first).Id, "Cash", "Synthetic"));
    }

    [Fact]
    public async Task A_paid_test_that_is_cancelled_waits_for_the_office_and_the_refund_is_booked()
    {
        var first = await Order(1); var second = await Order(2);
        Pay(BillOf(Charge(first)), 430);
        await _lab.UpdateLabResultStatusAsync(first.Id, "Cancelled");
        Assert.Equal((TestCharge.RefundDue, 430m), (Charge(first).Status, BillOf(Charge(first)).TotalAmount));

        await _charges.SettleAsync(Charge(first).Id, "Cash", "Synthetic");
        var bill = BillOf(Charge(second));
        Assert.Equal((80m, 80m, 0m, "Paid"), (bill.TotalAmount, bill.PaidAmount, bill.PendingAmount, bill.Status));
        Assert.Equal(80m, Db.Payments.Where(p => p.BillId == bill.Id).Sum(p => p.Amount));
        await Assert.ThrowsAsync<ClinicalException>(() => _charges.SettleAsync(Charge(first).Id, "Cash", "Twice"));
    }

    [Fact]
    public async Task A_refund_that_was_recorded_elsewhere_is_not_booked_again()
    {
        var r = await Order(); Pay(BillOf(Charge(r)), 350);
        await _lab.UpdateLabResultStatusAsync(r.Id, "Cancelled");
        var bill = BillOf(Charge(r));
        Db.Payments.Add(new Payment { BillId = bill.Id, Amount = -350, PaymentMethod = "Online", Status = "Completed" }); bill.PaidAmount = 0; bill.PendingAmount = 350; Db.SaveChanges();
        await _charges.SettleAsync(Charge(r).Id, "Card", "Refunded online");
        Assert.Equal((2, 0m, "Cancelled"), (Db.Payments.Count(), Db.Payments.Sum(p => p.Amount), BillOf(Charge(r)).Status));
    }

    [Fact]
    public async Task A_part_payment_that_fits_the_rest_needs_no_refund()
    {
        var first = await Order(1); var second = await Order(2);
        Pay(BillOf(Charge(first)), 50);
        await _lab.UpdateLabResultStatusAsync(first.Id, "Cancelled");
        var bill = BillOf(Charge(second));
        Assert.Equal((80m, 50m, 30m, "Partially Paid"), (bill.TotalAmount, bill.PaidAmount, bill.PendingAmount, bill.Status));
    }

    [Fact]
    public async Task A_test_without_a_price_is_shown_instead_of_charged_with_zero()
    {
        var r = await Order(3);
        Assert.Equal((TestCharge.NoPrice, (int?)null), (Charge(r).Status, Charge(r).BillId));
        Assert.Empty(Db.Bills);
        await Assert.ThrowsAsync<ClinicalException>(() => _charges.PriceAsync(Charge(r).Id, 0));
        await _charges.PriceAsync(Charge(r).Id, 120.50m);
        Assert.Equal(120.50m, BillOf(Charge(r)).TotalAmount);
    }

    [Fact]
    public async Task The_office_can_decide_not_to_charge()
    {
        var r = await Order();
        await Assert.ThrowsAsync<ClinicalException>(() => _charges.WaiveAsync(Charge(r).Id, " "));
        await _charges.WaiveAsync(Charge(r).Id, "On a bill already");
        Assert.Equal((TestCharge.Waived, "Cancelled"), (Charge(r).Status, BillOf(Charge(r)).Status));
        await _lab.UpdateLabResultStatusAsync(r.Id, "Completed");
        Assert.Equal(TestCharge.Waived, Charge(r).Status);
    }

    [Fact]
    public async Task Switched_off_nothing_is_charged_and_older_orders_are_left_alone()
    {
        await new TestChargeService(_w.Store("Admin")).SwitchAsync(false);
        var r = await Order();
        await new TestChargeService(_w.Store("Admin")).SwitchAsync(true);
        await _lab.UpdateLabResultStatusAsync(r.Id, "Cancelled");
        await _lab.UpdateLabResultStatusAsync(r.Id, "Completed");
        Assert.Empty(Db.TestCharges); Assert.Empty(Db.Bills);
    }

    [Theory, InlineData("Doctor"), InlineData("Receptionist"), InlineData("LabTechnician")]
    public async Task Only_the_office_decides(string role)
    {
        var r = await Order();
        var other = new TestChargeService(_w.Store(role));
        await Assert.ThrowsAsync<ClinicalException>(() => other.WaiveAsync(Charge(r).Id, "Synthetic"));
        await Assert.ThrowsAsync<ClinicalException>(() => other.ListAsync(DateTime.Today, DateTime.Today));
        await Assert.ThrowsAsync<ClinicalException>(() => other.SwitchAsync(false));
    }

    [Fact]
    public async Task Cancelling_the_doctors_order_takes_the_test_off()
    {
        var store = _w.Store("Doctor");
        var orders = new OrderService(store, _w.Act("Doctor").Chart, _w.Support, _lab, _imaging, _charges);
        var order = await orders.PlaceAsync(new OrderRequest { PatientId = 1, OrderType = ClinicalOrder.Laboratory, LabTestId = 1, ClinicalReason = "Synthetic" });
        var charge = Db.TestCharges.Single();
        Assert.Equal((TestCharge.Charged, order.LabResultId), (charge.Status, (int?)charge.ResultId));
        await orders.CancelAsync(order.Id, "Synthetic");
        Assert.Equal((TestCharge.Removed, "Cancelled"), (charge.Status, BillOf(charge).Status));
    }
}
