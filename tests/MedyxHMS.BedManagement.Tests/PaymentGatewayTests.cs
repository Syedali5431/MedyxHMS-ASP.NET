using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Everybody can open the return address of a payment. Only a confirmation with the provider's proof counts.</summary>
public class PaymentGatewayTests
{
    private static PaymentGatewayService Service(params (string Key, string Value)[] settings)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        foreach (var (key, value) in settings) db.Settings.Add(new Setting { Key = key, Value = value, Type = "string", Category = "Payment", Description = "", ModifiedBy = "" });
        db.SaveChanges();
        return new PaymentGatewayService(db, null!, NullLogger<PaymentGatewayService>.Instance);
    }

    private static Dictionary<string, StringValues> Values(params (string Key, string Value)[] values) => values.ToDictionary(v => v.Key, v => new StringValues(v.Value));
    private static readonly QueryCollection NoQuery = new();

    [Theory]
    [InlineData("walkingm")]
    [InlineData("easypaisa")]
    [InlineData("instamojo")]
    [InlineData("paytm")]
    public async Task AProviderWithoutProofIsNeverBooked(string gateway)
    {
        var values = Values(("status", "success"), ("transaction_id", "T1"), ("amount", "100"), ("ref", "BILL1"), ("responseCode", "0000"), ("payment_status", "Credit"), ("payment_id", "T1"), ("STATUS", "TXN_SUCCESS"));
        Assert.False((await Service().HandleCallbackAsync(gateway, new QueryCollection(values), new FormCollection(values))).Success);
    }

    [Fact]
    public async Task WithoutASecretNothingIsAccepted()
    {
        var hash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes("|success|||||||||||||||100.00|BILL1|"))).ToLowerInvariant();
        var form = new FormCollection(Values(("status", "success"), ("mihpayid", "T1"), ("amount", "100.00"), ("txnid", "BILL1"), ("hash", hash)));
        var result = await Service(("Payment:PayU:Salt", "")).HandleCallbackAsync("payu", NoQuery, form);
        Assert.False(result.Success);
        Assert.Contains("not set up", result.Error);
    }

    [Theory]
    [InlineData("server-key", true)]
    [InlineData("guessed", false)]
    public async Task MidtransNeedsTheRightSignature(string signedWith, bool accepted)
    {
        var signature = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes("BILL7200100.00" + signedWith))).ToLowerInvariant();
        var form = new FormCollection(Values(("transaction_status", "settlement"), ("transaction_id", "T1"), ("order_id", "BILL7"), ("status_code", "200"), ("gross_amount", "100.00"), ("signature_key", signature)));
        var result = await Service(("Payment:Midtrans:ServerKey", "server-key")).HandleCallbackAsync("midtrans", NoQuery, form);
        Assert.Equal(accepted, result.Success);
        if (accepted) Assert.Equal((7, 100m, "T1"), (result.BillId, result.Amount, result.TransactionId));
    }

    [Fact]
    public async Task AForgedRazorpayReturnIsRefused()
    {
        var form = new FormCollection(Values(("razorpay_payment_id", "pay_1"), ("razorpay_order_id", "order_1"), ("razorpay_order_receipt", "BILL1"), ("razorpay_signature", "x")));
        Assert.False((await Service(("Payment:Razorpay:KeySecret", "secret")).HandleCallbackAsync("razorpay", NoQuery, form)).Success);
    }

    [Theory]
    [InlineData("BILL12", 12)]
    [InlineData("BILL1220261220101010", 12)] // with the time of the order; was read as one huge number
    [InlineData("BILL-12-20261220101010", 12)]
    [InlineData("12", 0)]
    [InlineData(null, 0)]
    public void ReadsTheBillFromTheReference(string? reference, int bill) => Assert.Equal(bill, PaymentGatewayService.BillOf(reference));
}
