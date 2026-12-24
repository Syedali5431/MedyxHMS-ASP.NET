using System.Net;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Everybody can open the return address of a payment. Only what the provider itself confirms counts.</summary>
public class PaymentGatewayTests
{
    private sealed class Provider : HttpMessageHandler, IHttpClientFactory
    {
        public List<(string Url, string Body)> Asked { get; } = new();
        public Func<string, (int Status, string Body)> Answer { get; init; } = _ => (404, "{}");
        public HttpClient CreateClient(string name) => new(this, false);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add((request.RequestUri!.ToString(), request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken)));
            var (status, body) = Answer(request.RequestUri.ToString());
            return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private const string Reference = "BILL7-20260304101530";

    private static PaymentGatewayService Service(IHttpClientFactory? http, params (string Key, string Value)[] settings)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        foreach (var (key, value) in settings) db.Settings.Add(new Setting { Key = key, Value = value, Type = "string", Category = "Payment", Description = "", ModifiedBy = "" });
        db.SaveChanges();
        return new PaymentGatewayService(db, http!, NullLogger<PaymentGatewayService>.Instance);
    }

    private static readonly (string, string)[] Keys =
    {
        ("Payment:PayPal:ClientSecret", "s"), ("Payment:Stripe:SecretKey", "s"), ("Payment:Razorpay:KeySecret", "s"), ("Payment:Paystack:SecretKey", "s"), ("Payment:Midtrans:ServerKey", "s"),
        ("Payment:Pesapal:ConsumerSecret", "s"), ("Payment:Flutterwave:SecretKey", "s"), ("Payment:Billplz:ApiKey", "s"), ("Payment:SSLCommerz:StorePassword", "s"), ("Payment:PayU:Salt", "s"), ("Payment:JazzCash:Password", "s")
    };

    private static Dictionary<string, StringValues> Values(params (string Key, string Value)[] values) => values.ToDictionary(v => v.Key, v => new StringValues(v.Value));
    private static readonly QueryCollection NoQuery = new();
    private static string Hmac(string key, string text) => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // Answers in the shape of the providers' public descriptions. Not recorded from real accounts.
    public static TheoryData<string, string, string, decimal, string> Paid => new()
    {
        { "stripe", """{"id":"cs_1","status":"complete","payment_status":"paid","amount_total":12550,"currency":"usd","payment_intent":"T1","client_reference_id":"REF"}""".Replace("REF", Reference), "USD", 125.50m, "sessions/P1" },
        { "paypal", """{"access_token":"a","status":"COMPLETED","purchase_units":[{"reference_id":"REF","payments":{"captures":[{"id":"T1","status":"COMPLETED","amount":{"currency_code":"USD","value":"125.50"}}]}}]}""".Replace("REF", Reference), "USD", 125.50m, "orders/P1" },
        { "razorpay", """{"id":"plink_1","status":"paid","reference_id":"REF","amount_paid":12550,"currency":"INR","payments":[{"payment_id":"T1"}]}""".Replace("REF", Reference), "INR", 125.50m, "payment_links/P1" },
        { "paystack", """{"data":{"id":"T1","status":"success","reference":"REF","amount":12550,"currency":"NGN"}}""".Replace("REF", Reference), "NGN", 125.50m, "verify/" + Reference },
        { "midtrans", """{"status_code":"200","transaction_status":"settlement","order_id":"REF","transaction_id":"T1","gross_amount":"125.00","currency":"IDR"}""".Replace("REF", Reference), "IDR", 125m, Reference + "/status" },
        { "pesapal", """{"token":"a","payment_status_description":"Completed","merchant_reference":"REF","confirmation_code":"T1","amount":125.5,"currency":"KES"}""".Replace("REF", Reference), "KES", 125.50m, "orderTrackingId=P1" },
        { "flutterwave", """{"data":{"id":"T1","status":"successful","tx_ref":"REF","amount":125.5,"currency":"NGN"}}""".Replace("REF", Reference), "NGN", 125.50m, "tx_ref=" + Reference },
        { "billplz", """{"id":"T1","paid":true,"paid_amount":12550,"reference_1":"REF"}""".Replace("REF", Reference), "MYR", 125.50m, "bills/P1" },
        { "sslcommerz", """{"element":[{"status":"FAILED"},{"status":"VALID","tran_id":"REF","bank_tran_id":"T1","amount":"125.50","currency":"BDT"}]}""".Replace("REF", Reference), "BDT", 125.50m, "tran_id=" + Reference }
    };

    [Theory, MemberData(nameof(Paid))]
    public async Task APaidPaymentIsReadFromTheProvider(string gateway, string answer, string currency, decimal amount, string asked)
    {
        var provider = new Provider { Answer = _ => (200, answer) };
        var result = await Service(provider, Keys).LookupAsync(gateway, Reference, "P1");
        Assert.True(result.Success, result.Error);
        Assert.Equal((Reference, amount, currency, "T1", gateway), (result.Reference, result.Amount, result.Currency, result.TransactionId, result.Gateway));
        Assert.Contains(provider.Asked, a => a.Url.Contains(asked));
    }

    [Theory]
    [InlineData("stripe", """{"status":"open","payment_status":"unpaid"}""", true)]
    [InlineData("stripe", """{"status":"expired","payment_status":"unpaid"}""", false)]
    [InlineData("paystack", """{"data":{"status":"abandoned"}}""", true)]
    [InlineData("paystack", """{"data":{"status":"failed"}}""", false)]
    [InlineData("midtrans", """{"status_code":"404"}""", true)]
    [InlineData("midtrans", """{"status_code":"200","transaction_status":"capture","fraud_status":"challenge"}""", true)]
    [InlineData("midtrans", """{"status_code":"202","transaction_status":"deny"}""", false)]
    [InlineData("razorpay", """{"status":"created"}""", true)]
    [InlineData("razorpay", """{"status":"expired"}""", false)]
    [InlineData("flutterwave", """{"data":{"status":"pending"}}""", true)]
    [InlineData("billplz", """{"paid":false,"state":"due"}""", true)]
    [InlineData("sslcommerz", """{"element":[{"status":"FAILED"}]}""", false)]
    public async Task AnUnpaidPaymentIsNeverBooked(string gateway, string answer, bool open)
    {
        var result = await Service(new Provider { Answer = _ => (200, answer) }, Keys).LookupAsync(gateway, Reference, "P1");
        Assert.False(result.Success);
        Assert.Equal(open, result.Open);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(404)]
    public async Task WhenTheProviderIsDownThePaymentStaysOpen(int status)
    {
        foreach (var gateway in PaymentGatewayService.CanLookup)
        {
            var result = await Service(new Provider { Answer = _ => (status, "") }, Keys).LookupAsync(gateway, Reference, "P1");
            Assert.False(result.Success);
            Assert.True(result.Open, gateway);
        }
    }

    [Theory]
    [InlineData("walkingm")]
    [InlineData("easypaisa")]
    [InlineData("instamojo")]
    [InlineData("paytm")]
    [InlineData("stripe")]
    [InlineData("nobody")]
    public async Task AWordOfTheBrowserIsNeverBooked(string gateway)
    {
        var values = Values(("status", "success"), ("transaction_id", "T1"), ("amount", "100"), ("ref", "BILL1"), ("responseCode", "0000"), ("payment_status", "Credit"), ("payment_id", "T1"), ("STATUS", "TXN_SUCCESS"));
        Assert.False((await Service(null, Keys).HandleCallbackAsync(gateway, new QueryCollection(values), new FormCollection(values))).Success);
    }

    [Theory]
    [InlineData("s", "s", true)]
    [InlineData("s", "guessed", false)]
    [InlineData("", "", false)] // without a secret every check would be worthless
    public async Task PayUNeedsTheRightSignature(string salt, string signedWith, bool accepted)
    {
        var hash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes($"{signedWith}|success|||||||||||a@example.test|Ann|Bill 7|100.00|{Reference}|key"))).ToLowerInvariant();
        var form = new FormCollection(Values(("status", "success"), ("mihpayid", "T1"), ("amount", "100.00"), ("txnid", Reference), ("email", "a@example.test"), ("firstname", "Ann"), ("productinfo", "Bill 7"), ("hash", hash)));
        var result = await Service(null, ("Payment:PayU:Salt", salt), ("Payment:PayU:MerchantKey", "key")).HandleCallbackAsync("payu", NoQuery, form);
        Assert.Equal(accepted, result.Success);
        if (accepted) Assert.Equal((Reference, 100m, "T1"), (result.Reference, result.Amount, result.TransactionId));
    }

    [Fact]
    public async Task ServerMessagesNeedTheRightSignature()
    {
        var service = Service(null, ("Payment:Stripe:WebhookSecret", "w"), ("Payment:Razorpay:WebhookSecret", "w"), ("Payment:Flutterwave:WebhookSecret", "w"), ("Payment:Paystack:SecretKey", "w"), ("Payment:Midtrans:ServerKey", "w"));
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var stripe = """{"data":{"object":{"id":"P1","client_reference_id":"REF"}}}""".Replace("REF", Reference);
        Task<PaymentNotification> Read(string gateway, string body, params (string, string)[] headers) => service.ReadNotificationAsync(gateway, new HeaderDictionary(Values(headers)), NoQuery, body);

        Assert.Equal(new PaymentNotification(true, Reference, "P1"), await Read("stripe", stripe, ("Stripe-Signature", $"t={now},v1={Hmac("w", $"{now}.{stripe}")}")));
        Assert.False((await Read("stripe", stripe, ("Stripe-Signature", $"t={now},v1={Hmac("x", $"{now}.{stripe}")}"))).Valid);
        Assert.False((await Read("stripe", stripe + " ", ("Stripe-Signature", $"t={now},v1={Hmac("w", $"{now}.{stripe}")}"))).Valid);
        Assert.False((await Read("stripe", stripe, ("Stripe-Signature", $"t={now - 4000},v1={Hmac("w", $"{now - 4000}.{stripe}")}"))).Valid); // recorded and sent again later
        Assert.False((await Read("stripe", stripe)).Valid);

        var link = """{"payload":{"payment_link":{"entity":{"id":"P1","reference_id":"REF"}}}}""".Replace("REF", Reference);
        Assert.True((await Read("razorpay", link, ("X-Razorpay-Signature", Hmac("w", link)))).Valid);
        Assert.False((await Read("razorpay", link, ("X-Razorpay-Signature", Hmac("x", link)))).Valid);
        var data = """{"data":{"reference":"REF","tx_ref":"REF"}}""".Replace("REF", Reference);
        Assert.Equal(Reference, (await Read("paystack", data, ("x-paystack-signature", Convert.ToHexString(HMACSHA512.HashData("w"u8.ToArray(), Encoding.UTF8.GetBytes(data)))))).Reference);
        Assert.False((await Read("paystack", data, ("x-paystack-signature", "00"))).Valid);
        Assert.Equal(Reference, (await Read("flutterwave", data, ("verif-hash", "w"))).Reference);
        Assert.False((await Read("flutterwave", data, ("verif-hash", "x"))).Valid);
        var sign = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(Reference + "200100.00w"))).ToLowerInvariant();
        Assert.True((await Read("midtrans", """{"order_id":"REF","status_code":"200","gross_amount":"100.00","signature_key":"SIGN"}""".Replace("REF", Reference).Replace("SIGN", sign))).Valid);
        Assert.False((await Read("midtrans", """{"order_id":"REF","status_code":"200","gross_amount":"900.00","signature_key":"SIGN"}""".Replace("REF", Reference).Replace("SIGN", sign))).Valid);
        Assert.False((await Read("stripe", "not json")).Valid);
        Assert.False((await Read("payu", "{}")).Valid);
    }

    [Fact]
    public async Task APatientNameCannotBreakOutOfTheForm()
    {
        var result = await Service(null, Keys).InitiateAsync(new PaymentGatewayRequest { Gateway = "payu", Reference = Reference, BillNumber = "B7", Amount = 10, PatientName = "'><script>x</script>" });
        Assert.Equal("'><script>x</script>", result.PostFields["firstname"]); // plain value; the page encodes it
        Assert.StartsWith("https://", result.PostUrl);
    }

    [Theory]
    [InlineData(125.5, "USD", 12550)]
    [InlineData(125, "JPY", 125)]
    [InlineData(1.234, "KWD", 1234)]
    public void AmountsInTheSmallestUnit(double amount, string currency, long minor)
    {
        Assert.Equal(minor, PaymentGatewayService.ToMinor((decimal)amount, currency));
        Assert.Equal((decimal)amount, PaymentGatewayService.FromMinor(minor, currency));
    }
}
