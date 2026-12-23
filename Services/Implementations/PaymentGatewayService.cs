using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MedyxHMS.Services.Implementations
{
    public class PaymentGatewayService : IPaymentGatewayService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PaymentGatewayService> _logger;

        public PaymentGatewayService(
            ApplicationDbContext db,
            IHttpClientFactory httpClientFactory,
            ILogger<PaymentGatewayService> logger)
        {
            _db = db;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public const string HttpName = "payments";

        // ── helpers ─────────────────────────────────────────────────────────────
        private async Task<string?> Cfg(string key)
        {
            var s = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key);
            return s?.Value;
        }

        private static string Hmac256Hex(string secret, string data)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secret);
            using var hmac = new HMACSHA256(keyBytes);
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
        }

        private static string Md5Hex(string input)
        {
            var bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToUpperInvariant();
        }

        // ════════════════════════════════════════════════════════════════════════
        // INITIATE
        // ════════════════════════════════════════════════════════════════════════
        public async Task<PaymentGatewayResult> InitiateAsync(PaymentGatewayRequest req)
        {
            try
            {
                return req.Gateway.ToLowerInvariant() switch
                {
                    "paypal"      => await InitiatePayPal(req),
                    "stripe"      => await InitiateStripe(req),
                    "razorpay"    => await InitiateRazorpay(req),
                    "paytm"       => await InitiatePaytm(req),
                    "payu"        => InitiatePayU(req),
                    "ccavenue"    => await InitiateCCAvenue(req),
                    "instamojo"   => await InitiateInstamojo(req),
                    "paystack"    => await InitiatePaystack(req),
                    "midtrans"    => await InitiateMidtrans(req),
                    "pesapal"     => await InitiatePesapal(req),
                    "flutterwave" => await InitiateFlutterwave(req),
                    "ipayafrica"  => InitiateIPayAfrica(req),
                    "jazzcash"    => await InitiateJazzCash(req),
                    "billplz"     => await InitiateBillplz(req),
                    "sslcommerz"  => await InitiateSSLCommerz(req),
                    "walkingm"    => InitiateWalkingm(req),
                    "easypaisa"   => await InitiateEasyPaisa(req),
                    _ => new PaymentGatewayResult { Success = false, Error = $"Gateway '{req.Gateway}' is not supported." }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment gateway initiation failed for {Gateway}", req.Gateway);
                return new PaymentGatewayResult { Success = false, Error = "Payment initiation failed. Please try again." };
            }
        }

        // ── PayPal ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiatePayPal(PaymentGatewayRequest req)
        {
            var clientId = await Cfg("Payment:PayPal:ClientId") ?? string.Empty;
            var secret   = await Cfg("Payment:PayPal:ClientSecret") ?? string.Empty;
            var testMode = (await Cfg("Payment:PayPal:TestMode")) != "false";
            var baseUrl  = testMode ? "https://api-m.sandbox.paypal.com" : "https://api-m.paypal.com";

            var http = _httpClientFactory.CreateClient(HttpName);
            // Get access token
            var tokenReq = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/oauth2/token");
            tokenReq.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{secret}")));
            tokenReq.Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("grant_type", "client_credentials") });
            var tokenRes = await http.SendAsync(tokenReq);
            if (!tokenRes.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "PayPal authentication failed." };

            var tokenJson = await tokenRes.Content.ReadFromJsonAsync<JsonElement>();
            var accessToken = tokenJson.GetProperty("access_token").GetString() ?? string.Empty;

            // Create order
            var orderPayload = new
            {
                intent = "CAPTURE",
                purchase_units = new[] { new {
                    reference_id = req.Reference, custom_id = req.Reference,
                    amount = new { currency_code = req.Currency, value = Plain(req.Amount) },
                    description = $"Bill #{req.BillNumber}"
                }},
                application_context = new {
                    return_url = req.ReturnUrl,
                    cancel_url = req.CancelUrl
                }
            };
            var orderReq = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v2/checkout/orders");
            orderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            orderReq.Headers.Add("PayPal-Request-Id", req.Reference);
            orderReq.Content = new StringContent(JsonSerializer.Serialize(orderPayload), Encoding.UTF8, "application/json");
            var orderRes = await http.SendAsync(orderReq);
            if (!orderRes.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "PayPal order creation failed." };

            var orderJson = await orderRes.Content.ReadFromJsonAsync<JsonElement>();
            var orderId   = orderJson.GetProperty("id").GetString();
            var approveLink = orderJson.GetProperty("links").EnumerateArray()
                .FirstOrDefault(l => l.TryGetProperty("rel", out var rel) && rel.GetString() == "approve");
            if (approveLink.ValueKind == JsonValueKind.Undefined)
                return new PaymentGatewayResult { Success = false, Error = "PayPal approve URL not found." };
            var approveUrl = approveLink.GetProperty("href").GetString();

            return new PaymentGatewayResult { Success = true, RedirectUrl = approveUrl, ProviderId = orderId ?? string.Empty };
        }

        // ── Stripe ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateStripe(PaymentGatewayRequest req)
        {
            var secretKey    = await Cfg("Payment:Stripe:SecretKey") ?? string.Empty;
            var http = _httpClientFactory.CreateClient(HttpName);
            var sessionReq = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions");
            sessionReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
            sessionReq.Headers.Add("Idempotency-Key", req.Reference);
            var fields = new Dictionary<string, string>
            {
                ["payment_method_types[]"] = "card",
                ["mode"] = "payment",
                ["line_items[0][price_data][currency]"] = req.Currency.ToLowerInvariant(),
                ["line_items[0][price_data][unit_amount]"] = ToMinor(req.Amount, req.Currency).ToString(),
                ["line_items[0][price_data][product_data][name]"] = $"Bill #{req.BillNumber}",
                ["line_items[0][quantity]"] = "1",
                ["client_reference_id"] = req.Reference,
                ["success_url"] = req.ReturnUrl,
                ["cancel_url"] = req.CancelUrl
            };
            if (!string.IsNullOrWhiteSpace(req.PatientEmail)) fields["customer_email"] = req.PatientEmail;
            sessionReq.Content = new FormUrlEncodedContent(fields);
            var sessionRes = await http.SendAsync(sessionReq);
            if (!sessionRes.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Stripe session creation failed." };

            var json = await sessionRes.Content.ReadFromJsonAsync<JsonElement>();
            var url  = json.GetProperty("url").GetString();
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = json.GetProperty("id").GetString() ?? string.Empty };
        }

        // ── Razorpay ─────────────────────────────────────────────────────────────
        // A payment link opens Razorpay's own page, so no foreign script runs inside the hospital's pages.
        private async Task<PaymentGatewayResult> InitiateRazorpay(PaymentGatewayRequest req)
        {
            var r = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/payment_links") { Content = Json(new
            {
                amount = ToMinor(req.Amount, req.Currency), currency = req.Currency, reference_id = req.Reference, description = $"Bill {req.BillNumber}",
                accept_partial = false, callback_url = req.ReturnUrl, callback_method = "get"
            }) };
            r.Headers.Authorization = await RazorpaySignInAsync();
            var res = await _httpClientFactory.CreateClient(HttpName).SendAsync(r);
            if (!res.IsSuccessStatusCode) return new PaymentGatewayResult { Success = false, Error = "Razorpay did not accept the payment." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            return new PaymentGatewayResult { Success = true, RedirectUrl = Text(json, "short_url"), ProviderId = Text(json, "id") };
        }

        private async Task<AuthenticationHeaderValue> RazorpaySignInAsync() => Basic(await Cfg("Payment:Razorpay:KeyId"), await Cfg("Payment:Razorpay:KeySecret"));

        // ── Paytm ─────────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiatePaytm(PaymentGatewayRequest req)
        {
            var merchantId  = await Cfg("Payment:Paytm:MerchantId") ?? string.Empty;
            var merchantKey = await Cfg("Payment:Paytm:MerchantKey") ?? string.Empty;
            var testMode    = (await Cfg("Payment:Paytm:TestMode")) != "false";
            var baseUrl     = testMode
                ? "https://securegw-stage.paytm.in/theia/api/v1/initiateTransaction"
                : "https://securegw.paytm.in/theia/api/v1/initiateTransaction";

            var txnToken = Guid.NewGuid().ToString("N");
            var orderId  = req.Reference;
            var payload  = new
            {
                body = new {
                    requestType   = "Payment",
                    mid           = merchantId,
                    websiteName   = testMode ? "WEBSTAGING" : "WEBPROD",
                    orderId,
                    callbackUrl   = req.CallbackUrl,
                    txnAmount     = new { value = req.Amount.ToString("0.00"), currency = req.Currency },
                    userInfo      = new { custId = req.BillId.ToString() }
                }
            };
            var http = _httpClientFactory.CreateClient(HttpName);
            var r = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}?mid={merchantId}&orderId={orderId}");
            r.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var res = await http.SendAsync(r);
            if (!res.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Paytm initiation failed." };

            var json  = await res.Content.ReadFromJsonAsync<JsonElement>();
            var token = json.GetProperty("body").GetProperty("txnToken").GetString();
            var host  = testMode ? "https://securegw-stage.paytm.in" : "https://securegw.paytm.in";
            var redirectUrl = $"{host}/theia/api/v1/showPaymentPage?mid={merchantId}&orderId={orderId}&txnToken={token}";
            return new PaymentGatewayResult { Success = true, RedirectUrl = redirectUrl, ProviderId = orderId };
        }

        // ── PayU ──────────────────────────────────────────────────────────────────
        private PaymentGatewayResult InitiatePayU(PaymentGatewayRequest req)
        {
            // PayU uses a POST form redirect — return form HTML
            var key  = _db.Settings.AsNoTracking().FirstOrDefault(x => x.Key == "Payment:PayU:MerchantKey")?.Value ?? string.Empty;
            var salt = _db.Settings.AsNoTracking().FirstOrDefault(x => x.Key == "Payment:PayU:Salt")?.Value ?? string.Empty;
            var amount = Plain(req.Amount);
            var productInfo = $"Bill {req.BillNumber}";
            var hash = Sha512Hex($"{key}|{req.Reference}|{amount}|{productInfo}|{req.PatientName}|{req.PatientEmail}|||||||||||{salt}");
            return new PaymentGatewayResult { Success = true, PostUrl = "https://secure.payu.in/_payment", ProviderId = req.Reference, PostFields = new()
            {
                ["key"] = key, ["txnid"] = req.Reference, ["productinfo"] = productInfo, ["amount"] = amount, ["email"] = req.PatientEmail, ["firstname"] = req.PatientName,
                ["surl"] = req.ReturnUrl, ["furl"] = req.ReturnUrl, ["hash"] = hash
            } };
        }

        // ── CCAvenue ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateCCAvenue(PaymentGatewayRequest req)
        {
            var merchantId  = await Cfg("Payment:CCAvenue:MerchantId") ?? string.Empty;
            var accessCode  = await Cfg("Payment:CCAvenue:AccessCode") ?? string.Empty;
            var workingKey  = await Cfg("Payment:CCAvenue:WorkingKey") ?? string.Empty;
            var orderId     = req.Reference;
            var plain = $"merchant_id={merchantId}&order_id={orderId}&currency={req.Currency}&amount={req.Amount:0.00}&redirect_url={req.ReturnUrl}&cancel_url={req.CancelUrl}&billing_name={req.PatientName}&billing_email={req.PatientEmail}";
            var encrypted = AesEncryptCCAvenue(plain, workingKey);
            var url  = $"https://secure.ccavenue.com/transaction/transaction.do?command=initiateTransaction&merchant_id={merchantId}&encRequest={HttpUtility.UrlEncode(encrypted)}&access_code={accessCode}";
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = orderId };
        }

        // ── Instamojo ─────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateInstamojo(PaymentGatewayRequest req)
        {
            var apiKey    = await Cfg("Payment:Instamojo:ApiKey") ?? string.Empty;
            var authToken = await Cfg("Payment:Instamojo:AuthToken") ?? string.Empty;
            var testMode  = (await Cfg("Payment:Instamojo:TestMode")) != "false";
            var baseUrl   = testMode ? "https://test.instamojo.com/api/1.1" : "https://www.instamojo.com/api/1.1";
            var http = _httpClientFactory.CreateClient(HttpName);
            var r = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/payment-requests/");
            r.Headers.Add("X-Api-Key", apiKey);
            r.Headers.Add("X-Auth-Token", authToken);
            r.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["purpose"] = $"Bill #{req.BillNumber}",
                ["amount"]  = req.Amount.ToString("0.00"),
                ["email"]   = req.PatientEmail,
                ["phone"]   = req.PatientPhone,
                ["redirect_url"] = req.ReturnUrl,
                ["allow_repeated_payments"] = "false"
            });
            var res = await http.SendAsync(r);
            if (!res.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Instamojo request creation failed." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            var url  = json.GetProperty("payment_request").GetProperty("longurl").GetString();
            return new PaymentGatewayResult { Success = true, RedirectUrl = url };
        }

        // ── Paystack ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiatePaystack(PaymentGatewayRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.PatientEmail)) return new PaymentGatewayResult { Success = false, Error = "Paystack needs an e-mail address of the patient." };
            var r = new HttpRequestMessage(HttpMethod.Post, "https://api.paystack.co/transaction/initialize") { Content = Json(new { email = req.PatientEmail, amount = ToMinor(req.Amount, req.Currency), currency = req.Currency, reference = req.Reference, callback_url = req.ReturnUrl }) };
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Cfg("Payment:Paystack:SecretKey"));
            var res = await _httpClientFactory.CreateClient(HttpName).SendAsync(r);
            if (!res.IsSuccessStatusCode) return new PaymentGatewayResult { Success = false, Error = "Paystack did not accept the payment." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            return new PaymentGatewayResult { Success = true, RedirectUrl = Text(json.GetProperty("data"), "authorization_url"), ProviderId = req.Reference };
        }

        // ── Midtrans ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateMidtrans(PaymentGatewayRequest req)
        {
            var serverKey = await Cfg("Payment:Midtrans:ServerKey") ?? string.Empty;
            if (req.Amount != decimal.Truncate(req.Amount)) return new PaymentGatewayResult { Success = false, Error = "Midtrans accepts whole amounts only." };
            var testMode  = (await Cfg("Payment:Midtrans:TestMode")) != "false";
            var baseUrl   = testMode ? "https://app.sandbox.midtrans.com" : "https://app.midtrans.com";
            var http = _httpClientFactory.CreateClient(HttpName);
            var r = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/snap/v1/transactions");
            r.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{serverKey}:")));
            var payload = new
            {
                transaction_details = new { order_id = req.Reference, gross_amount = (long)req.Amount },
                callbacks           = new { finish = req.ReturnUrl },
                customer_details    = new { first_name = req.PatientName, email = req.PatientEmail, phone = req.PatientPhone }
            };
            r.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var res = await http.SendAsync(r);
            if (!res.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Midtrans snap token creation failed." };
            var json  = await res.Content.ReadFromJsonAsync<JsonElement>();
            return new PaymentGatewayResult { Success = true, RedirectUrl = Text(json, "redirect_url"), ProviderId = req.Reference };
        }

        // ── Pesapal ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiatePesapal(PaymentGatewayRequest req)
        {
            var consumerKey    = await Cfg("Payment:Pesapal:ConsumerKey") ?? string.Empty;
            var consumerSecret = await Cfg("Payment:Pesapal:ConsumerSecret") ?? string.Empty;
            var testMode       = (await Cfg("Payment:Pesapal:TestMode")) != "false";
            var baseUrl        = testMode ? "https://cybqa.pesapal.com/pesapalv3" : "https://pay.pesapal.com/v3";
            var http = _httpClientFactory.CreateClient(HttpName);
            // Get token
            var tokenReq = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/Auth/RequestToken");
            tokenReq.Content = new StringContent(JsonSerializer.Serialize(new { consumer_key = consumerKey, consumer_secret = consumerSecret }), Encoding.UTF8, "application/json");
            var tokenRes = await http.SendAsync(tokenReq);
            if (!tokenRes.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Pesapal authentication failed." };
            var tokenJson  = await tokenRes.Content.ReadFromJsonAsync<JsonElement>();
            var token      = tokenJson.GetProperty("token").GetString();
            // The address for server messages has to be registered first.
            var register = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/URLSetup/RegisterIPN") { Content = Json(new { url = req.CallbackUrl, ipn_notification_type = "GET" }) };
            register.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var registered = await http.SendAsync(register);
            if (!registered.IsSuccessStatusCode) return new PaymentGatewayResult { Success = false, Error = "Pesapal did not accept the notification address." };
            var notification = Text(await registered.Content.ReadFromJsonAsync<JsonElement>(), "ipn_id");
            // Submit order
            var orderReq = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/Transactions/SubmitOrderRequest");
            orderReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var orderPayload = new
            {
                id                = req.Reference,
                currency          = req.Currency,
                amount            = req.Amount,
                description       = $"Bill #{req.BillNumber}",
                callback_url      = req.ReturnUrl,
                notification_id   = notification,
                billing_address   = new { email_address = req.PatientEmail, phone_number = req.PatientPhone, first_name = req.PatientName }
            };
            orderReq.Content = new StringContent(JsonSerializer.Serialize(orderPayload), Encoding.UTF8, "application/json");
            var orderRes = await http.SendAsync(orderReq);
            if (!orderRes.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Pesapal order submission failed." };
            var orderJson = await orderRes.Content.ReadFromJsonAsync<JsonElement>();
            return new PaymentGatewayResult { Success = true, RedirectUrl = Text(orderJson, "redirect_url"), ProviderId = Text(orderJson, "order_tracking_id") };
        }

        // ── Flutterwave ───────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateFlutterwave(PaymentGatewayRequest req)
        {
            var r = new HttpRequestMessage(HttpMethod.Post, "https://api.flutterwave.com/v3/payments") { Content = Json(new { tx_ref = req.Reference, amount = Plain(req.Amount), currency = req.Currency, redirect_url = req.ReturnUrl, customer = new { email = req.PatientEmail, name = req.PatientName } }) };
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Cfg("Payment:Flutterwave:SecretKey"));
            var res = await _httpClientFactory.CreateClient(HttpName).SendAsync(r);
            if (!res.IsSuccessStatusCode) return new PaymentGatewayResult { Success = false, Error = "Flutterwave did not accept the payment." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            return new PaymentGatewayResult { Success = true, RedirectUrl = Text(json.GetProperty("data"), "link"), ProviderId = req.Reference };
        }

        // ── iPay Africa ───────────────────────────────────────────────────────────
        private PaymentGatewayResult InitiateIPayAfrica(PaymentGatewayRequest req)
        {
            var merchantId = _db.Settings.AsNoTracking().FirstOrDefault(x => x.Key == "Payment:IPayAfrica:MerchantId")?.Value ?? string.Empty;
            var hashKey    = _db.Settings.AsNoTracking().FirstOrDefault(x => x.Key == "Payment:IPayAfrica:HashKey")?.Value ?? string.Empty;
            var orderId    = req.Reference;
            var hash       = Hmac256Hex(hashKey, $"{merchantId}{orderId}{req.Amount:0.00}{req.Currency}");
            var url = $"https://www.ipayafrica.com/ipn/?vendor={merchantId}&oid={orderId}&inv={req.BillNumber}&ttl={req.Amount:0.00}&curr={req.Currency}&p1=bill&p2=&p3=&p4=&cbk={HttpUtility.UrlEncode(req.ReturnUrl)}&cst=0&crl=0&hsh={hash}";
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = orderId };
        }

        // ── JazzCash ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateJazzCash(PaymentGatewayRequest req)
        {
            var merchantId  = await Cfg("Payment:JazzCash:MerchantId") ?? string.Empty;
            var password    = await Cfg("Payment:JazzCash:Password") ?? string.Empty;
            var testMode    = (await Cfg("Payment:JazzCash:TestMode")) != "false";
            var baseUrl     = testMode ? "https://sandbox.jazzcash.com.pk/CustomerPortal/transactionmanagement/merchantform/"
                                       : "https://payments.jazzcash.com.pk/CustomerPortal/transactionmanagement/merchantform/";
            var txnDateTime = DateTime.Now.ToString("yyyyMMddHHmmss");
            var txnExpiry   = DateTime.Now.AddHours(1).ToString("yyyyMMddHHmmss");
            var txnRefNo    = $"T{txnDateTime}";
            var amount      = ((long)(req.Amount * 100)).ToString();
            var hashStr     = $"{password}&{merchantId}&{txnRefNo}&{txnDateTime}&{txnExpiry}&{amount}&{req.Currency}&C&{req.ReturnUrl}";
            var hash        = Hmac256Hex(password, hashStr);
            return new PaymentGatewayResult { Success = true, PostUrl = baseUrl, ProviderId = req.Reference, PostFields = new()
            {
                ["pp_Version"] = $"1.1",
                ["pp_TxnType"] = $"MWALLET",
                ["pp_Language"] = $"EN",
                ["pp_MerchantID"] = $"{merchantId}",
                ["pp_SubMerchantID"] = $"",
                ["pp_Password"] = $"{password}",
                ["pp_BankID"] = $"TBANK",
                ["pp_ProductID"] = $"RETL",
                ["pp_TxnRefNo"] = $"{txnRefNo}",
                ["pp_Amount"] = $"{amount}",
                ["pp_TxnCurrency"] = $"{req.Currency}",
                ["pp_TxnDateTime"] = $"{txnDateTime}",
                ["pp_BillReference"] = $"{req.Reference}",
                ["pp_Description"] = $"Bill {req.BillNumber}",
                ["pp_TxnExpiryDateTime"] = $"{txnExpiry}",
                ["pp_ReturnURL"] = $"{req.ReturnUrl}",
                ["pp_SecureHash"] = $"{hash}"
            } };
        }

        // ── Billplz ──────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateBillplz(PaymentGatewayRequest req)
        {
            var collectionId = await Cfg("Payment:Billplz:CollectionId") ?? string.Empty;
            var apiKey       = await Cfg("Payment:Billplz:ApiKey") ?? string.Empty;
            var http = _httpClientFactory.CreateClient(HttpName);
            var r = new HttpRequestMessage(HttpMethod.Post, "https://www.billplz.com/api/v3/bills");
            r.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{apiKey}:")));
            r.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["collection_id"]  = collectionId,
                ["email"]          = req.PatientEmail,
                ["name"]           = req.PatientName,
                ["amount"]         = ((long)(req.Amount * 100)).ToString(),
                ["description"]    = $"Bill #{req.BillNumber}",
                ["callback_url"]   = req.CallbackUrl,
                ["redirect_url"]   = req.ReturnUrl,
                ["reference_1_label"] = "Payment",
                ["reference_1"]    = req.Reference
            });
            var res = await http.SendAsync(r);
            if (!res.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "Billplz bill creation failed." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            var url  = json.GetProperty("url").GetString();
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = Text(json, "id") };
        }

        // ── SSLCommerz ───────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateSSLCommerz(PaymentGatewayRequest req)
        {
            var storeId  = await Cfg("Payment:SSLCommerz:StoreId") ?? string.Empty;
            var storePass = await Cfg("Payment:SSLCommerz:StorePassword") ?? string.Empty;
            var testMode = (await Cfg("Payment:SSLCommerz:TestMode")) != "false";
            var baseUrl  = testMode ? "https://sandbox.sslcommerz.com" : "https://securepay.sslcommerz.com";
            var http = _httpClientFactory.CreateClient(HttpName);
            var r = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/gwprocess/v4/api.php");
            r.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["store_id"]         = storeId,
                ["store_passwd"]     = storePass,
                ["total_amount"]     = req.Amount.ToString("0.00"),
                ["currency"]         = req.Currency,
                ["tran_id"]          = req.Reference,
                ["success_url"]      = req.ReturnUrl,
                ["fail_url"]         = req.ReturnUrl,
                ["cancel_url"]       = req.CancelUrl,
                ["ipn_url"]          = req.CallbackUrl,
                ["cus_name"]         = req.PatientName,
                ["cus_email"]        = req.PatientEmail,
                ["cus_phone"]        = req.PatientPhone,
                ["product_name"]     = $"Bill #{req.BillNumber}",
                ["product_category"] = "Medical",
                ["product_profile"]  = "general"
            });
            var res = await http.SendAsync(r);
            if (!res.IsSuccessStatusCode)
                return new PaymentGatewayResult { Success = false, Error = "SSLCommerz initiation failed." };
            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            if (Text(json, "status") == "FAILED") return new PaymentGatewayResult { Success = false, Error = "SSLCommerz did not accept the payment." };
            var url  = json.GetProperty("GatewayPageURL").GetString();
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = req.Reference };
        }

        // ── Walkingm ─────────────────────────────────────────────────────────────
        private PaymentGatewayResult InitiateWalkingm(PaymentGatewayRequest req)
        {
            var clientId = _db.Settings.AsNoTracking().FirstOrDefault(x => x.Key == "Payment:Walkingm:ClientId")?.Value ?? string.Empty;
            var url = $"https://walkingm.com/pay?client_id={clientId}&amount={req.Amount:0.00}&currency={req.Currency}&ref={req.Reference}&return_url={HttpUtility.UrlEncode(req.ReturnUrl)}&cancel_url={HttpUtility.UrlEncode(req.CancelUrl)}";
            return new PaymentGatewayResult { Success = true, RedirectUrl = url };
        }

        // ── EasyPaisa ────────────────────────────────────────────────────────────
        private async Task<PaymentGatewayResult> InitiateEasyPaisa(PaymentGatewayRequest req)
        {
            var merchantId = await Cfg("Payment:EasyPaisa:MerchantId") ?? string.Empty;
            var hashKey    = await Cfg("Payment:EasyPaisa:HashKey") ?? string.Empty;
            var testMode   = (await Cfg("Payment:EasyPaisa:TestMode")) != "false";
            var baseUrl    = testMode ? "https://easypay.easypaisa.com.pk/tpg/js" : "https://easypay.easypaisa.com.pk/tpg/js";
            var orderId    = req.Reference;
            var expiry     = DateTime.Now.AddHours(1).ToString("yyyyMMddHHmmss");
            var hash       = Hmac256Hex(hashKey, $"{merchantId}|{orderId}|{req.Amount:0.00}|{req.Currency}|{expiry}");
            var url = $"{baseUrl}?storeId={merchantId}&orderId={orderId}&transactionAmount={req.Amount:0.00}&mobileAccountNo={req.PatientPhone}&emailAddress={req.PatientEmail}&transactionType=InitialRequest&tokenExpiry={expiry}&bankIdentificationNumber=&encryptedHashRequest={hash}&postBackURL={HttpUtility.UrlEncode(req.ReturnUrl)}";
            return new PaymentGatewayResult { Success = true, RedirectUrl = url, ProviderId = orderId };
        }

        // ════════════════════════════════════════════════════════════════════════
        // CONFIRMATION
        // ════════════════════════════════════════════════════════════════════════
        private const string CheckByHand = "The payment could not be confirmed automatically. Check it in the account of the payment provider, then record it on the bill by hand.";

        /// <summary>Providers this program asks itself what became of a payment. Only these are offered to patients.</summary>
        public static readonly HashSet<string> CanLookup = new() { "paypal", "stripe", "razorpay", "paystack", "midtrans", "pesapal", "flutterwave", "billplz", "sslcommerz" };

        /// <summary>Providers whose signed message through the browser is checked.</summary>
        public static readonly HashSet<string> SignedReturn = new() { "payu", "ccavenue", "ipayafrica", "jazzcash" };

        // The secret a confirmation is checked with. Without it every check would be worthless.
        private static readonly Dictionary<string, string> SecretSettings = new()
        {
            ["paypal"] = "Payment:PayPal:ClientSecret", ["stripe"] = "Payment:Stripe:SecretKey", ["razorpay"] = "Payment:Razorpay:KeySecret",
            ["payu"] = "Payment:PayU:Salt", ["ccavenue"] = "Payment:CCAvenue:WorkingKey", ["paystack"] = "Payment:Paystack:SecretKey",
            ["midtrans"] = "Payment:Midtrans:ServerKey", ["pesapal"] = "Payment:Pesapal:ConsumerSecret", ["flutterwave"] = "Payment:Flutterwave:SecretKey",
            ["ipayafrica"] = "Payment:IPayAfrica:HashKey", ["jazzcash"] = "Payment:JazzCash:Password", ["billplz"] = "Payment:Billplz:ApiKey",
            ["sslcommerz"] = "Payment:SSLCommerz:StorePassword"
        };

        public async Task<bool> IsSetUpAsync(string gateway) =>
            (SecretSettings.TryGetValue(gateway, out var secret) || ByHandSettings.TryGetValue(gateway, out secret)) && !string.IsNullOrWhiteSpace(await Cfg(secret));

        // These providers send back only plain values, or a signature this program cannot check. A person confirms the payment.
        private static readonly Dictionary<string, string> ByHandSettings = new()
        {
            ["paytm"] = "Payment:Paytm:MerchantKey", ["instamojo"] = "Payment:Instamojo:AuthToken", ["walkingm"] = "Payment:Walkingm:ClientId", ["easypaisa"] = "Payment:EasyPaisa:HashKey"
        };

        private static PaymentGatewayCallbackResult Fail(string error) => new() { Success = false, Error = error };
        private static PaymentGatewayCallbackResult Waiting(string error = "The payment has not arrived yet.") => new() { Success = false, Open = true, Error = error };
        private static PaymentGatewayCallbackResult Ok(string reference, decimal amount, string txnId, string gateway, string currency) =>
            new() { Success = true, Reference = reference, Amount = amount, TransactionId = txnId, Gateway = gateway, Currency = currency.ToUpperInvariant() };

        public async Task<PaymentGatewayCallbackResult> HandleCallbackAsync(string gateway, IQueryCollection query, IFormCollection form)
        {
            try
            {
                gateway = (gateway ?? string.Empty).ToLowerInvariant();
                // Anybody can call the return address. A payment is booked only when the provider's own proof can be checked.
                if (!SignedReturn.Contains(gateway)) return Fail(CheckByHand);
                if (string.IsNullOrWhiteSpace(await Cfg(SecretSettings[gateway]))) return Fail("This payment provider is not set up.");
                var result = gateway switch
                {
                    "payu"       => await CallbackPayU(form),
                    "ccavenue"   => await CallbackCCAvenue(form),
                    "ipayafrica" => await CallbackIPayAfrica(form),
                    _            => await CallbackJazzCash(form)
                };
                return result.Success && (result.Amount <= 0 || string.IsNullOrWhiteSpace(result.TransactionId)) ? Fail(CheckByHand) : result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Callback handling failed for {Gateway}", gateway);
                return Fail("Callback processing error.");
            }
        }

        public async Task<PaymentGatewayCallbackResult> LookupAsync(string gateway, string reference, string providerId)
        {
            if (!CanLookup.Contains(gateway)) return Fail(CheckByHand);
            if (!await IsSetUpAsync(gateway)) return Fail("This payment provider is not set up.");
            try
            {
                var id = Uri.EscapeDataString(gateway is "stripe" or "paypal" or "razorpay" or "pesapal" or "billplz" ? providerId : reference);
                if (id.Length == 0) return Waiting();
                var result = gateway switch
                {
                    "stripe"      => await LookupStripe(id),
                    "paypal"      => await LookupPayPal(id, reference),
                    "razorpay"    => await LookupRazorpay(id),
                    "paystack"    => await LookupPaystack(id),
                    "midtrans"    => await LookupMidtrans(id),
                    "pesapal"     => await LookupPesapal(id),
                    "flutterwave" => await LookupFlutterwave(id),
                    "billplz"     => await LookupBillplz(id),
                    _             => await LookupSSLCommerz(id)
                };
                return result.Success && (result.Amount <= 0 || string.IsNullOrWhiteSpace(result.TransactionId)) ? Fail(CheckByHand) : result;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return Waiting("The payment provider does not answer at the moment. The payment is checked again automatically.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment lookup failed at {Gateway}", gateway);
                return Waiting("The answer of the payment provider could not be read. The payment is checked again automatically.");
            }
        }

        /// <summary>A GET with its JSON answer; null when the provider does not know the payment (yet).</summary>
        private async Task<JsonElement?> AskAsync(string url, AuthenticationHeaderValue? signIn)
        {
            var r = new HttpRequestMessage(HttpMethod.Get, url);
            r.Headers.Authorization = signIn;
            var res = await _httpClientFactory.CreateClient(HttpName).SendAsync(r);
            if ((int)res.StatusCode is 400 or 404) return null;
            res.EnsureSuccessStatusCode();
            return await res.Content.ReadFromJsonAsync<JsonElement>();
        }

        private async Task<AuthenticationHeaderValue> BearerAsync(string setting) => new("Bearer", await Cfg(setting));
        private static AuthenticationHeaderValue Basic(string? user, string? password) => new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        private static StringContent Json(object value) => new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
        private static string Plain(decimal amount) => amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        private static string Text(JsonElement e, string name) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.ValueKind == JsonValueKind.Null ? "" : v.ToString() : "";

        private static decimal Money(JsonElement e, string name) =>
            decimal.TryParse(Text(e, name), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0m;

        // Some currencies have no cents, some have a thousand parts.
        private static int MinorDigits(string currency) => currency.ToUpperInvariant() switch
        {
            "BIF" or "CLP" or "DJF" or "GNF" or "JPY" or "KMF" or "KRW" or "MGA" or "PYG" or "RWF" or "VND" or "VUV" or "XAF" or "XOF" or "XPF" => 0,
            "BHD" or "JOD" or "KWD" or "OMR" or "TND" => 3,
            _ => 2
        };
        private static decimal MinorFactor(string currency) => MinorDigits(currency) switch { 0 => 1m, 3 => 1000m, _ => 100m };
        public static long ToMinor(decimal amount, string currency) => (long)decimal.Round(amount * MinorFactor(currency), 0, MidpointRounding.AwayFromZero);
        public static decimal FromMinor(decimal amount, string currency) => amount / MinorFactor(currency);

        private async Task<PaymentGatewayCallbackResult> LookupStripe(string id)
        {
            if (await AskAsync($"https://api.stripe.com/v1/checkout/sessions/{id}", await BearerAsync("Payment:Stripe:SecretKey")) is not { } s) return Waiting();
            if (Text(s, "payment_status") == "paid") return Ok(Text(s, "client_reference_id"), FromMinor(Money(s, "amount_total"), Text(s, "currency")), Text(s, "payment_intent"), "stripe", Text(s, "currency"));
            return Text(s, "status") == "expired" ? Fail("The payment page has expired.") : Waiting();
        }

        private async Task<PaymentGatewayCallbackResult> LookupPayPal(string id, string reference)
        {
            var http = _httpClientFactory.CreateClient(HttpName);
            var baseUrl = (await Cfg("Payment:PayPal:TestMode")) != "false" ? "https://api-m.sandbox.paypal.com" : "https://api-m.paypal.com";
            var signIn = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/oauth2/token") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" }) };
            signIn.Headers.Authorization = Basic(await Cfg("Payment:PayPal:ClientId"), await Cfg("Payment:PayPal:ClientSecret"));
            var signedIn = await http.SendAsync(signIn);
            signedIn.EnsureSuccessStatusCode();
            var token = new AuthenticationHeaderValue("Bearer", Text(await signedIn.Content.ReadFromJsonAsync<JsonElement>(), "access_token"));
            if (await AskAsync($"{baseUrl}/v2/checkout/orders/{id}", token) is not { } order) return Waiting();
            if (Text(order, "status") == "APPROVED")
            {
                // The patient has agreed at PayPal; the money moves with this call. The same number never charges twice.
                var capture = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v2/checkout/orders/{id}/capture") { Content = Json(new { }) };
                capture.Headers.Authorization = token;
                capture.Headers.Add("PayPal-Request-Id", reference + "-capture");
                var captured = await http.SendAsync(capture);
                if (!captured.IsSuccessStatusCode) return (int)captured.StatusCode == 422 ? Fail("PayPal declined the payment.") : Waiting();
                order = await captured.Content.ReadFromJsonAsync<JsonElement>();
            }
            if (Text(order, "status") == "VOIDED") return Fail("The payment was cancelled.");
            if (Text(order, "status") != "COMPLETED") return Waiting();
            var unit = order.GetProperty("purchase_units")[0];
            var payment = unit.GetProperty("payments").GetProperty("captures")[0];
            return Text(payment, "status") switch
            {
                "COMPLETED" => Ok(Text(unit, "reference_id"), Money(payment.GetProperty("amount"), "value"), Text(payment, "id"), "paypal", Text(payment.GetProperty("amount"), "currency_code")),
                "PENDING"   => Waiting("PayPal is still checking the payment."),
                _           => Fail("PayPal declined the payment.")
            };
        }

        private async Task<PaymentGatewayCallbackResult> LookupRazorpay(string id)
        {
            if (await AskAsync($"https://api.razorpay.com/v1/payment_links/{id}", await RazorpaySignInAsync()) is not { } link) return Waiting();
            if (Text(link, "status") is "expired" or "cancelled") return Fail("The payment was cancelled or has expired.");
            if (Text(link, "status") != "paid") return Waiting();
            var payment = link.TryGetProperty("payments", out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() > 0 ? Text(list[0], "payment_id") : Text(link, "id");
            return Ok(Text(link, "reference_id"), FromMinor(Money(link, "amount_paid"), Text(link, "currency")), payment, "razorpay", Text(link, "currency"));
        }

        private async Task<PaymentGatewayCallbackResult> LookupPaystack(string reference)
        {
            if (await AskAsync($"https://api.paystack.co/transaction/verify/{reference}", await BearerAsync("Payment:Paystack:SecretKey")) is not { } json) return Waiting();
            var data = json.GetProperty("data");
            return Text(data, "status") switch
            {
                "success" => Ok(Text(data, "reference"), FromMinor(Money(data, "amount"), Text(data, "currency")), Text(data, "id"), "paystack", Text(data, "currency")),
                "failed" or "reversed" => Fail("The payment was declined."),
                _ => Waiting()
            };
        }

        private async Task<PaymentGatewayCallbackResult> LookupMidtrans(string reference)
        {
            var baseUrl = (await Cfg("Payment:Midtrans:TestMode")) != "false" ? "https://api.sandbox.midtrans.com" : "https://api.midtrans.com";
            if (await AskAsync($"{baseUrl}/v2/{reference}/status", Basic(await Cfg("Payment:Midtrans:ServerKey"), "")) is not { } t || Text(t, "status_code") == "404") return Waiting();
            var status = Text(t, "transaction_status");
            if (status is "deny" or "cancel" or "expire" or "failure") return Fail("The payment was declined, cancelled or has expired.");
            if (status != "settlement" && !(status == "capture" && Text(t, "fraud_status") == "accept")) return Waiting();
            return Ok(Text(t, "order_id"), Money(t, "gross_amount"), Text(t, "transaction_id"), "midtrans", Text(t, "currency"));
        }

        private async Task<PaymentGatewayCallbackResult> LookupPesapal(string id)
        {
            var baseUrl = (await Cfg("Payment:Pesapal:TestMode")) != "false" ? "https://cybqa.pesapal.com/pesapalv3" : "https://pay.pesapal.com/v3";
            var signedIn = await _httpClientFactory.CreateClient(HttpName).PostAsync($"{baseUrl}/api/Auth/RequestToken", Json(new { consumer_key = await Cfg("Payment:Pesapal:ConsumerKey"), consumer_secret = await Cfg("Payment:Pesapal:ConsumerSecret") }));
            signedIn.EnsureSuccessStatusCode();
            var token = new AuthenticationHeaderValue("Bearer", Text(await signedIn.Content.ReadFromJsonAsync<JsonElement>(), "token"));
            if (await AskAsync($"{baseUrl}/api/Transactions/GetTransactionStatus?orderTrackingId={id}", token) is not { } t) return Waiting();
            return Text(t, "payment_status_description").ToLowerInvariant() switch
            {
                "completed" => Ok(Text(t, "merchant_reference"), Money(t, "amount"), Text(t, "confirmation_code") is { Length: > 0 } code ? code : id, "pesapal", Text(t, "currency")),
                "failed" or "reversed" => Fail("The payment was declined."),
                _ => Waiting()
            };
        }

        private async Task<PaymentGatewayCallbackResult> LookupFlutterwave(string reference)
        {
            if (await AskAsync($"https://api.flutterwave.com/v3/transactions/verify_by_reference?tx_ref={reference}", await BearerAsync("Payment:Flutterwave:SecretKey")) is not { } json || !json.TryGetProperty("data", out var data)) return Waiting();
            return Text(data, "status") switch
            {
                "successful" => Ok(Text(data, "tx_ref"), Money(data, "amount"), Text(data, "id"), "flutterwave", Text(data, "currency")),
                "failed" => Fail("The payment was declined."),
                _ => Waiting()
            };
        }

        private async Task<PaymentGatewayCallbackResult> LookupBillplz(string id)
        {
            if (await AskAsync($"https://www.billplz.com/api/v3/bills/{id}", Basic(await Cfg("Payment:Billplz:ApiKey"), "")) is not { } bill) return Waiting();
            return Text(bill, "paid").Equals("true", StringComparison.OrdinalIgnoreCase) ? Ok(Text(bill, "reference_1"), Money(bill, "paid_amount") / 100m, Text(bill, "id"), "billplz", "MYR") : Text(bill, "state") == "deleted" ? Fail("The payment was cancelled.") : Waiting();
        }

        private async Task<PaymentGatewayCallbackResult> LookupSSLCommerz(string reference)
        {
            var baseUrl = (await Cfg("Payment:SSLCommerz:TestMode")) != "false" ? "https://sandbox.sslcommerz.com" : "https://securepay.sslcommerz.com";
            var store = $"store_id={Uri.EscapeDataString(await Cfg("Payment:SSLCommerz:StoreId") ?? "")}&store_passwd={Uri.EscapeDataString(await Cfg("Payment:SSLCommerz:StorePassword") ?? "")}";
            if (await AskAsync($"{baseUrl}/validator/api/merchantTransIDvalidationAPI.php?tran_id={reference}&{store}&format=json", null) is not { } json) return Waiting();
            var attempts = json.TryGetProperty("element", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().ToList() : new();
            var paid = attempts.FirstOrDefault(a => Text(a, "status") is "VALID" or "VALIDATED");
            if (paid.ValueKind != JsonValueKind.Undefined) return Ok(Text(paid, "tran_id"), Money(paid, "currency_amount") is > 0 and var own ? own : Money(paid, "amount"), Text(paid, "bank_tran_id"), "sslcommerz", Text(paid, "currency_type") is { Length: 3 } c ? c : Text(paid, "currency"));
            return attempts.Count > 0 && attempts.All(a => Text(a, "status") is "FAILED" or "CANCELLED" or "EXPIRED") ? Fail("The payment was declined or cancelled.") : Waiting();
        }

        // ── Server messages ─────────────────────────────────────
        /// <summary>A server message only says which payment to look at; <see cref="LookupAsync"/> then asks the provider. Where a provider signs, the signature must be right.</summary>
        public async Task<PaymentNotification> ReadNotificationAsync(string gateway, IHeaderDictionary headers, IQueryCollection query, string body)
        {
            static JsonElement Parse(string text) { try { return JsonDocument.Parse(text).RootElement; } catch (JsonException) { return default; } }
            static JsonElement At(JsonElement e, params string[] path) { foreach (var p in path) { if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(p, out var next)) return default; e = next; } return e; }
            var no = new PaymentNotification(false);
            var json = Parse(body);
            switch (gateway)
            {
                case "stripe":
                {
                    var secret = await Cfg("Payment:Stripe:WebhookSecret");
                    var parts = headers["Stripe-Signature"].ToString().Split(',').Select(p => p.Trim().Split('=', 2)).Where(p => p.Length == 2).ToList();
                    var time = parts.FirstOrDefault(p => p[0] == "t")?[1];
                    if (string.IsNullOrEmpty(secret) || !long.TryParse(time, out var sent) || Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - sent) > 300) return no;
                    var wanted = Hmac256Hex(secret, $"{time}.{body}");
                    return parts.Any(p => p[0] == "v1" && Same(p[1], wanted)) ? new(true, Text(At(json, "data", "object"), "client_reference_id"), Text(At(json, "data", "object"), "id")) : no;
                }
                case "paystack":
                {
                    var secret = await Cfg("Payment:Paystack:SecretKey");
                    return !string.IsNullOrEmpty(secret) && Same(headers["x-paystack-signature"], Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)))) ? new(true, Text(At(json, "data"), "reference")) : no;
                }
                case "razorpay":
                {
                    var secret = await Cfg("Payment:Razorpay:WebhookSecret");
                    return !string.IsNullOrEmpty(secret) && Same(headers["X-Razorpay-Signature"], Hmac256Hex(secret, body)) ? new(true, Text(At(json, "payload", "payment_link", "entity"), "reference_id"), Text(At(json, "payload", "payment_link", "entity"), "id")) : no;
                }
                case "midtrans":
                {
                    var key = await Cfg("Payment:Midtrans:ServerKey");
                    return !string.IsNullOrEmpty(key) && Same(Text(json, "signature_key"), Sha512Hex($"{Text(json, "order_id")}{Text(json, "status_code")}{Text(json, "gross_amount")}{key}")) ? new(true, Text(json, "order_id")) : no;
                }
                case "flutterwave":
                {
                    var hash = await Cfg("Payment:Flutterwave:WebhookSecret");
                    return !string.IsNullOrEmpty(hash) && Same(headers["verif-hash"], hash) ? new(true, Text(At(json, "data"), "tx_ref")) : no;
                }
                // These messages carry no signature this program checks. They can start a question to the provider, nothing else.
                case "paypal":
                    return new(true, "", Text(At(json, "resource", "supplementary_data", "related_ids"), "order_id") is { Length: > 0 } order ? order : Text(At(json, "resource"), "id"));
                case "pesapal":
                    return new(true, query["OrderMerchantReference"].ToString(), query["OrderTrackingId"].ToString());
                case "billplz":
                    return new(true, "", HttpUtility.ParseQueryString(body)["id"] ?? "");
                case "sslcommerz":
                    return new(true, HttpUtility.ParseQueryString(body)["tran_id"] ?? "");
                default:
                    return no;
            }
        }

        private static bool Same(string? given, string wanted) =>
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes((given ?? "").ToLowerInvariant()), Encoding.UTF8.GetBytes(wanted.ToLowerInvariant()));

        // ── Signed messages through the browser ─────────────────
        private async Task<PaymentGatewayCallbackResult> CallbackPayU(IFormCollection f)
        {
            var status   = f["status"].ToString();
            if (status != "success") return Fail("PayU payment not successful.");
            var txnId    = f["mihpayid"].ToString();
            var amount   = decimal.TryParse(f["amount"].ToString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0m;
            var txnIdRef = f["txnid"].ToString(); // BILL{id}...
            // Verify hash
            var salt     = await Cfg("Payment:PayU:Salt") ?? string.Empty;
            var key      = await Cfg("Payment:PayU:MerchantKey") ?? string.Empty;
            var retroHash = Sha512Hex($"{salt}|{status}|||||||||||{f["email"]}|{f["firstname"]}|{f["productinfo"]}|{amount:0.00}|{txnIdRef}|{key}");
            if (!string.Equals(retroHash, f["hash"].ToString(), StringComparison.OrdinalIgnoreCase))
                return Fail("PayU hash verification failed.");
            return Ok(txnIdRef, amount, txnId, "payu", "");
        }

        private async Task<PaymentGatewayCallbackResult> CallbackCCAvenue(IFormCollection f)
        {
            var workingKey = await Cfg("Payment:CCAvenue:WorkingKey") ?? string.Empty;
            var encrypted  = f["encResp"].ToString();
            var plain      = AesDecryptCCAvenue(encrypted, workingKey);
            var parts      = plain.Split('&').Select(x => x.Split('=')).Where(x => x.Length == 2).ToDictionary(x => x[0], x => HttpUtility.UrlDecode(x[1]));
            if (parts.GetValueOrDefault("order_status") != "Success") return Fail("CCAvenue payment not successful.");
            var txnId   = parts.GetValueOrDefault("tracking_id") ?? string.Empty;
            var amount  = decimal.TryParse(parts.GetValueOrDefault("amount"), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0m;
            var orderId = parts.GetValueOrDefault("order_id") ?? string.Empty;
            return Ok(orderId, amount, txnId, "ccavenue", parts.GetValueOrDefault("currency") ?? "");
        }

        private async Task<PaymentGatewayCallbackResult> CallbackIPayAfrica(IFormCollection f)
        {
            var status    = f["status"].ToString();
            if (status != "aei7p7yrx4ae34" /* iPay success code */) return Fail("iPay Africa payment not successful.");
            var txnRef    = f["txncd"].ToString();
            var amount    = decimal.TryParse(f["mc"].ToString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0m;
            var orderId   = f["id"].ToString(); // BILL{id}...
            // Verify hash
            var merchantId = await Cfg("Payment:IPayAfrica:MerchantId") ?? string.Empty;
            var hashKey    = await Cfg("Payment:IPayAfrica:HashKey") ?? string.Empty;
            var expected   = Hmac256Hex(hashKey, $"{merchantId}{orderId}{amount:0.00}{f["curr"]}");
            if (!string.Equals(expected, f["hash"].ToString(), StringComparison.OrdinalIgnoreCase))
                return Fail("iPay Africa hash mismatch.");
            return Ok(orderId, amount, txnRef, "ipayafrica", f["curr"].ToString());
        }

        private async Task<PaymentGatewayCallbackResult> CallbackJazzCash(IFormCollection f)
        {
            var responseCode = f["pp_ResponseCode"].ToString();
            if (responseCode != "000") return Fail($"JazzCash payment failed: {f["pp_ResponseMessage"]}");
            var txnId  = f["pp_TxnRefNo"].ToString();
            var amount = decimal.TryParse(f["pp_Amount"].ToString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a / 100m : 0m;
            var billRef = f["pp_BillReference"].ToString(); // BILL{id}
            // Verify hash
            var password = await Cfg("Payment:JazzCash:Password") ?? string.Empty;
            var fields   = new[] { f["pp_Amount"].ToString(), f["pp_BankID"].ToString(), f["pp_BillReference"].ToString(),
                                   f["pp_Language"].ToString(), f["pp_MerchantID"].ToString(), f["pp_Password"].ToString(),
                                   f["pp_ProductID"].ToString(), f["pp_ResponseCode"].ToString(), f["pp_ResponseMessage"].ToString(),
                                   f["pp_ReturnURL"].ToString(), f["pp_SubMerchantID"].ToString(), f["pp_TxnCurrency"].ToString(),
                                   f["pp_TxnDateTime"].ToString(), f["pp_TxnExpiryDateTime"].ToString(), f["pp_TxnRefNo"].ToString(),
                                   f["pp_TxnType"].ToString(), f["pp_Version"].ToString() };
            var expected = Hmac256Hex(password, string.Join("&", fields.Where(x => !string.IsNullOrEmpty(x))));
            if (!string.Equals(expected, f["pp_SecureHash"].ToString(), StringComparison.OrdinalIgnoreCase))
                return Fail("JazzCash hash verification failed.");
            return Ok(billRef, amount, txnId, "jazzcash", f["pp_TxnCurrency"].ToString());
        }

        // ════════════════════════════════════════════════════════════════════════
        // CRYPTO HELPERS
        // ════════════════════════════════════════════════════════════════════════
        private static string Sha512Hex(string input)
        {
            var bytes = SHA512.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static string AesEncryptCCAvenue(string plainText, string workingKey)
        {
            var keyBytes = Md5Hex(workingKey).ToLower();
            using var aes = Aes.Create();
            aes.Key     = Encoding.UTF8.GetBytes(keyBytes)[..16];
            aes.IV      = new byte[16];
            aes.Mode    = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var enc = aes.CreateEncryptor();
            var data   = Encoding.UTF8.GetBytes(plainText);
            var result = enc.TransformFinalBlock(data, 0, data.Length);
            return Convert.ToHexString(result).ToLowerInvariant();
        }

        private static string AesDecryptCCAvenue(string hexCipher, string workingKey)
        {
            var keyBytes = Md5Hex(workingKey).ToLower();
            using var aes = Aes.Create();
            aes.Key     = Encoding.UTF8.GetBytes(keyBytes)[..16];
            aes.IV      = new byte[16];
            aes.Mode    = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var dec = aes.CreateDecryptor();
            var data   = Convert.FromHexString(hexCipher);
            var result = dec.TransformFinalBlock(data, 0, data.Length);
            return Encoding.UTF8.GetString(result);
        }
    }
}
