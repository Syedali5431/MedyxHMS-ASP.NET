using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: The course of an online payment: started, confirmed by the provider, booked once, checked again after an interruption.
namespace MedyxHMS.Services.Integration
{
    public sealed record StatementLine(string TransactionId, decimal Amount, string Result, int? OrderId);

    public class OnlinePaymentService
    {
        // The browser, the provider's server and the regular check may report the same payment at the same moment.
        private static readonly SemaphoreSlim Booking = new(1, 1);
        private static readonly TimeSpan GiveUpAfter = TimeSpan.FromDays(3);

        private readonly ApplicationDbContext _db;
        private readonly ClinicalStore _store;
        private readonly IPaymentGatewayService _gateways;
        private readonly IBillingService _billing;

        public OnlinePaymentService(ClinicalStore store, IPaymentGatewayService gateways, IBillingService billing)
        {
            _store = store;
            _db = store.Db;
            _gateways = gateways;
            _billing = billing;
        }

        private IQueryable<PaymentOrder> All => _db.PaymentOrders.IgnoreQueryFilters();

        /// <summary>The provider patients can pay with now, or null.</summary>
        public async Task<string?> PortalGatewayAsync()
        {
            var active = (await _store.SettingAsync("Payment:ActiveGateway", "none")).ToLowerInvariant();
            return PaymentGatewayService.CanLookup.Contains(active) && await _gateways.IsSetUpAsync(active) ? active : null;
        }

        public Task<string> CurrencyAsync() => _store.SettingAsync("Payment:Currency", "PKR");

        /// <summary>Starts a payment of the whole open amount. An attempt that is still open is continued, so nobody pays twice by pressing the button twice.</summary>
        public async Task<(PaymentOrder Order, PaymentGatewayResult Next)> StartAsync(Bill bill, string gateway, string channel, string site)
        {
            gateway = (gateway ?? "").ToLowerInvariant();
            if (!bill.CanPay || bill.PendingAmount <= 0) throw new ClinicalException("There is nothing to pay on this bill.");
            if (!await _gateways.IsSetUpAsync(gateway)) throw new ClinicalException("Online payment is not set up.");
            if (channel == "Portal" && !PaymentGatewayService.CanLookup.Contains(gateway)) throw new ClinicalException("Online payment is not available at the moment.");
            var currency = (await CurrencyAsync()).ToUpperInvariant();
            var amount = decimal.Round(bill.PendingAmount, 2);

            var open = await All.Where(o => o.BillId == bill.Id && o.Status == PaymentOrder.Started).OrderByDescending(o => o.Id).ToListAsync();
            foreach (var before in open)
            {
                await CheckAsync(before);
                if (before.Status == PaymentOrder.Paid) throw new ClinicalException("This bill has just been paid.");
                if (before.Status == PaymentOrder.Review) throw new ClinicalException("A payment for this bill is being checked. Please wait for the answer of the billing office.");
                if (before.Status == PaymentOrder.Started && before.StartedAt > DateTime.Now.AddMinutes(-30) && before.Gateway == gateway && before.Amount == amount && before.Currency == currency && before.ContinueUrl.Length > 0)
                    return (before, new PaymentGatewayResult { Success = true, RedirectUrl = before.ContinueUrl });
            }

            var patient = bill.Patient ?? await _db.Patients.FirstOrDefaultAsync(p => p.Id == bill.PatientId);
            var time = DateTime.UtcNow;
            while (await All.AnyAsync(o => o.Reference == $"BILL{bill.Id}-{time:yyyyMMddHHmmss}")) time = time.AddSeconds(1);
            var order = new PaymentOrder
            {
                HospitalId = bill.HospitalId, BillId = bill.Id, Reference = $"BILL{bill.Id}-{time:yyyyMMddHHmmss}", Gateway = gateway, Amount = amount, Currency = currency, Channel = channel,
                StartedBy = _store.User.Name, NextCheckAt = DateTime.Now.AddMinutes(3)
            };
            _db.PaymentOrders.Add(order);
            await _db.SaveChangesAsync();

            var back = $"{site}/Billing/GatewayReturn/{bill.Id}?gateway={gateway}&order={order.Reference}";
            var next = await _gateways.InitiateAsync(new PaymentGatewayRequest
            {
                BillId = bill.Id, BillNumber = bill.BillNumber, Amount = amount, Currency = currency, Gateway = gateway, Reference = order.Reference,
                PatientName = patient == null ? "Patient" : $"{patient.FirstName} {patient.LastName}".Trim(), PatientEmail = patient?.Email ?? "", PatientPhone = patient?.Phone ?? "",
                ReturnUrl = back, CancelUrl = back + "&cancelled=1", CallbackUrl = $"{site}/Billing/GatewayCallback?gateway={gateway}"
            });
            var target = next.PostUrl ?? next.RedirectUrl;
            if (next.Success && (!Uri.TryCreate(target, UriKind.Absolute, out var url) || (url.Scheme != "https" && !url.IsLoopback))) next = new PaymentGatewayResult { Success = false, Error = "The payment provider sent no usable address." };
            if (!next.Success) Finish(order, PaymentOrder.Failed, next.Error ?? "The payment could not be started.");
            else
            {
                order.ProviderId = ClinicalStore.Cut(next.ProviderId, 200);
                // Without room for the whole address the attempt cannot be continued, only started anew.
                order.ContinueUrl = next.RedirectUrl is { Length: <= 2000 } go ? go : "";
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync("START", "OnlinePayment", order.Id, $"{order.Reference}, {gateway}, {amount:0.00} {currency}, {channel}{(next.Success ? "" : ": " + next.Error)}");
            if (!next.Success) throw new ClinicalException(next.Error ?? "The payment could not be started. Please try again.");
            return (order, next);
        }

        private static void Finish(PaymentOrder order, string status, string message)
        {
            order.Status = status;
            order.Message = ClinicalStore.Cut(message, 500);
            order.FinishedAt = DateTime.Now;
            order.NextCheckAt = null;
        }

        public Task<PaymentOrder?> FindAsync(string? reference) => All.Include(o => o.Bill).FirstOrDefaultAsync(o => o.Reference == reference);

        public Task<List<PaymentOrder>> ForPatientAsync(int patientId) => All.AsNoTracking().Include(o => o.Bill).Where(o => o.Bill.PatientId == patientId).OrderByDescending(o => o.Id).Take(200).ToListAsync();

        /// <summary>The browser came back. What it says is ignored unless the provider has signed it.</summary>
        public async Task<PaymentOrder?> ReturnAsync(string? reference, string gateway, IQueryCollection query, IFormCollection form)
        {
            if (PaymentGatewayService.SignedReturn.Contains(gateway))
            {
                var signed = await _gateways.HandleCallbackAsync(gateway, query, form);
                var mine = await FindAsync(signed.Success ? signed.Reference : reference);
                if (mine == null || mine.Gateway != gateway) return null;
                if (signed.Success) await BookAsync(mine, signed);
                return mine;
            }
            var order = await FindAsync(reference);
            if (order == null || order.Gateway != gateway) return null;
            await CheckAsync(order);
            return order;
        }

        /// <summary>A message of the provider's server. False: the signature is wrong.</summary>
        public async Task<bool> NotifiedAsync(string gateway, IHeaderDictionary headers, IQueryCollection query, IFormCollection form, string body)
        {
            if (PaymentGatewayService.SignedReturn.Contains(gateway)) { var order = await ReturnAsync(null, gateway, query, form); return order != null; }
            var note = await _gateways.ReadNotificationAsync(gateway, headers, query, body);
            if (!note.Valid) return false;
            var about = await All.Include(o => o.Bill).FirstOrDefaultAsync(o => o.Gateway == gateway && ((note.Reference != "" && o.Reference == note.Reference) || (note.ProviderId != "" && o.ProviderId == note.ProviderId)));
            if (about != null) await CheckAsync(about);
            return true;
        }

        /// <summary>Asks the provider about an attempt that is not finished.</summary>
        public async Task CheckAsync(PaymentOrder order)
        {
            if (order.Status is PaymentOrder.Paid or PaymentOrder.Review || !PaymentGatewayService.CanLookup.Contains(order.Gateway)) return;
            var result = await _gateways.LookupAsync(order.Gateway, order.Reference, order.ProviderId);
            if (result.Success) { await BookAsync(order, result); return; }
            // An attempt that failed or expired stays so, but money that arrives later is still found.
            if (order.Status != PaymentOrder.Started) return;
            order.Checks++;
            order.NextCheckAt = DateTime.Now.AddMinutes(Math.Min(360, 3 * Math.Pow(2, Math.Min(order.Checks, 8))));
            if (!result.Open) Finish(order, PaymentOrder.Failed, result.Error ?? "The payment failed.");
            else if (order.StartedAt < DateTime.Now - GiveUpAfter) Finish(order, PaymentOrder.Expired, "No payment arrived.");
            else order.Message = ClinicalStore.Cut(result.Error, 500);
            await _db.SaveChangesAsync();
            if (order.Status != PaymentOrder.Started) await _store.AuditAsync("FAIL", "OnlinePayment", order.Id, $"{order.Reference}: {order.Message}");
        }

        /// <summary>Books a confirmed payment once. What does not fit exactly goes to a person and changes no bill.</summary>
        private async Task BookAsync(PaymentOrder order, PaymentGatewayCallbackResult paid)
        {
            await Booking.WaitAsync();
            try
            {
                await _db.Entry(order).ReloadAsync();
                if (order.Status is PaymentOrder.Paid or PaymentOrder.Review) return;
                var transaction = ClinicalStore.Cut(paid.TransactionId, 200);
                if (await All.AnyAsync(o => o.Gateway == order.Gateway && o.TransactionId == transaction && o.Id != order.Id)) { await _store.AuditAsync("REFUSE", "OnlinePayment", order.Id, $"{transaction} belongs to another payment"); return; }
                order.TransactionId = transaction;
                order.ReceivedAmount = paid.Amount;
                var booked = await _db.Payments.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.TransactionId == transaction && p.PaymentGateway == order.Gateway);
                var bill = await _db.Bills.IgnoreQueryFilters().AsNoTracking().FirstAsync(b => b.Id == order.BillId);
                string? problem =
                    paid.Reference != order.Reference ? "The provider names a different payment." :
                    paid.Currency.Length > 0 && !paid.Currency.Equals(order.Currency, StringComparison.OrdinalIgnoreCase) ? $"Paid in {paid.Currency}, not in {order.Currency}." :
                    paid.Amount != order.Amount ? $"Received {paid.Amount:0.00}, expected {order.Amount:0.00}." :
                    booked != null && booked.BillId != order.BillId ? "This transaction is booked on another bill." :
                    booked == null && bill.Status == "Cancelled" ? "The bill was cancelled." :
                    booked == null && bill.PendingAmount < paid.Amount ? "The bill was paid another way in the meantime." : null;
                if (problem == null && booked == null && !await _billing.ProcessPaymentAsync(new Payment
                    {
                        BillId = order.BillId, Amount = paid.Amount, PaymentMethod = "Online", TransactionId = transaction, PaymentGateway = order.Gateway, Status = "Completed",
                        Notes = $"Online payment {order.Reference}", ProcessedBy = order.Channel == "Portal" ? "Patient portal" : order.StartedBy
                    })) problem = "The payment could not be recorded on the bill.";
                Finish(order, problem == null ? PaymentOrder.Paid : PaymentOrder.Review, problem ?? "Paid.");
                await _db.SaveChangesAsync();
                await _store.AuditAsync(problem == null ? "PAID" : "REVIEW", "OnlinePayment", order.Id, $"{order.Reference}, {transaction}, {paid.Amount:0.00} {order.Currency}. {problem}");
                if (problem != null) await _store.NotifyRolesAsync("Online payment needs a decision", $"{order.Reference}: {problem} The money was received and is not on the bill.", "Billing", "OnlinePayment", order.Id, "Accountant", "Admin");
                else if (await _db.Patients.Where(p => p.Id == bill.PatientId).Select(p => p.UserId).FirstOrDefaultAsync() is { Length: > 0 } user)
                    await _store.NotifyUserAsync(user, "Payment received", $"We received {paid.Amount:0.00} {order.Currency} for bill {bill.BillNumber}. Thank you.", "Billing", "OnlinePayment", order.Id);
            }
            finally { Booking.Release(); }
        }

        /// <summary>For the background: asks about attempts whose browser never came back.</summary>
        public async Task<int> CheckDueAsync()
        {
            var now = DateTime.Now;
            var due = await All.Where(o => o.Status == PaymentOrder.Started && o.NextCheckAt != null && o.NextCheckAt <= now).OrderBy(o => o.NextCheckAt).Take(50).ToListAsync();
            foreach (var order in due)
            {
                if (PaymentGatewayService.CanLookup.Contains(order.Gateway)) await CheckAsync(order);
                else if (order.StartedAt < now - GiveUpAfter) { Finish(order, PaymentOrder.Expired, "Not confirmed automatically. Check the account of the provider."); await _db.SaveChangesAsync(); }
                else { order.NextCheckAt = now.AddHours(12); await _db.SaveChangesAsync(); }
            }
            return due.Count;
        }

        // ── Decisions of the billing office ──────────────────────
        private async Task<PaymentOrder> OrderAsync(int id) => await _db.PaymentOrders.FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The payment was not found.");

        /// <summary>Closes a payment that needed a decision: put on the bill after all, or sent back to the payer.</summary>
        public async Task DecideAsync(int id, bool book, string? reason)
        {
            await Booking.WaitAsync();
            try
            {
                var order = await OrderAsync(id);
                if (order.Status != PaymentOrder.Review) throw new ClinicalException("This payment does not need a decision.");
                var why = ClinicalStore.Required(reason, "Reason", 300);
                if (book)
                {
                    var bill = await _db.Bills.AsNoTracking().FirstAsync(b => b.Id == order.BillId);
                    if (bill.Status == "Cancelled" || order.ReceivedAmount > bill.PendingAmount) throw new ClinicalException("The bill has less open than was received. Refund the payment at the provider and record it here.");
                    if (!await _billing.ProcessPaymentAsync(new Payment { BillId = order.BillId, Amount = order.ReceivedAmount, PaymentMethod = "Online", TransactionId = order.TransactionId, PaymentGateway = order.Gateway, Status = "Completed", Notes = $"Online payment {order.Reference}: {why}", ProcessedBy = _store.User.Name })) throw new ClinicalException("The payment could not be recorded.");
                }
                else order.RefundedAmount = order.ReceivedAmount;
                Finish(order, PaymentOrder.Paid, (book ? "Recorded by hand: " : "Refunded at the provider: ") + why);
                order.ReviewedBy = _store.User.Name;
                await _db.SaveChangesAsync();
                await _store.AuditAsync(book ? "BOOK" : "REFUND", "OnlinePayment", id, $"{order.Reference}, {order.ReceivedAmount:0.00} {order.Currency}: {why}");
            }
            finally { Booking.Release(); }
        }

        /// <summary>Records a refund that was made in the account of the provider. This program never moves money itself.</summary>
        public async Task RecordRefundAsync(int id, decimal amount, string? providerReference, string? reason)
        {
            await Booking.WaitAsync();
            try
            {
                var order = await OrderAsync(id);
                if (order.Status != PaymentOrder.Paid) throw new ClinicalException("Only a payment that was received can be refunded.");
                var left = order.ReceivedAmount - order.RefundedAmount;
                if (amount <= 0 || amount > left) throw new ClinicalException($"Enter an amount from 0.01 to {left:0.00}.");
                var number = ClinicalStore.Required(providerReference, "Number of the refund at the provider", 100);
                var why = ClinicalStore.Required(reason, "Reason", 300);
                if (await _db.Payments.IgnoreQueryFilters().AnyAsync(p => p.TransactionId == number && p.PaymentGateway == order.Gateway)) throw new ClinicalException("This refund is recorded already.");
                if (!await _billing.ProcessPaymentAsync(new Payment { BillId = order.BillId, Amount = -amount, PaymentMethod = "Online", TransactionId = number, PaymentGateway = order.Gateway, Status = "Completed", Notes = $"Refund of {order.Reference}: {why}", ProcessedBy = _store.User.Name })) throw new ClinicalException("The refund could not be recorded.");
                order.RefundedAmount += amount;
                await _db.SaveChangesAsync();
                await _store.AuditAsync("REFUND", "OnlinePayment", id, $"{order.Reference}, {amount:0.00} {order.Currency}, {number}: {why}");
            }
            finally { Booking.Release(); }
        }

        /// <summary>Compares the statement of the provider (transaction;amount) with the payments of this hospital. Changes nothing.</summary>
        public async Task<List<StatementLine>> CompareAsync(string gateway, DateTime from, DateTime to, string text)
        {
            var rows = new List<(string Id, decimal Amount)>();
            foreach (var line in text.Split('\n').Select(l => l.Trim('\r', ' ', '\uFEFF')).Where(l => l.Length > 0))
            {
                var parts = line.Split(line.Contains(';') ? ';' : ',').Select(p => p.Trim().Trim('"')).ToArray();
                if (parts.Length < 2 || !decimal.TryParse(parts[1], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var amount)) { if (rows.Count == 0) continue; throw new ClinicalException($"This line cannot be read: {ClinicalStore.Cut(line, 60)}"); }
                rows.Add((parts[0], amount));
                if (rows.Count > 20000) throw new ClinicalException("The file has too many lines.");
            }
            if (rows.Count == 0) throw new ClinicalException("The file has no payments. Each line needs the transaction number and the amount.");
            var end = to.Date.AddDays(1);
            var ours = await _db.PaymentOrders.AsNoTracking().Where(o => o.Gateway == gateway && o.TransactionId != "" && o.FinishedAt >= from.Date && o.FinishedAt < end).ToListAsync();
            var byId = ours.GroupBy(o => o.TransactionId).ToDictionary(g => g.Key, g => g.First());
            var result = new List<StatementLine>();
            foreach (var group in rows.GroupBy(r => r.Id))
            {
                var order = byId.GetValueOrDefault(group.Key);
                var first = group.First();
                result.Add(new(group.Key, first.Amount, group.Count() > 1 ? "Twice in the statement" : order == null ? "Missing here" : order.ReceivedAmount != first.Amount ? $"Different amount: {order.ReceivedAmount:0.00} here" : order.Status == PaymentOrder.Review ? "Needs review" : "Matches", order?.Id));
            }
            var listed = rows.Select(r => r.Id).ToHashSet();
            result.AddRange(ours.Where(o => !listed.Contains(o.TransactionId)).Select(o => new StatementLine(o.TransactionId, o.ReceivedAmount, "Missing in the statement", o.Id)));
            await _store.AuditAsync("COMPARE", "OnlinePayment", gateway, $"{from:yyyy-MM-dd} to {to:yyyy-MM-dd}: {result.Count(r => r.Result == "Matches")} of {result.Count} match");
            return result.OrderBy(r => r.Result == "Matches").ThenBy(r => r.TransactionId).ToList();
        }
    }

    /// <summary>Asks providers about payments that were interrupted.</summary>
    public class OnlinePaymentWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<OnlinePaymentWorker> _logger;
        public OnlinePaymentWorker(IServiceScopeFactory scopes, ILogger<OnlinePaymentWorker> logger) => (_scopes, _logger) = (scopes, logger);

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            try
            {
                while (await timer.WaitForNextTickAsync(stop))
                {
                    try { using var scope = _scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<OnlinePaymentService>().CheckDueAsync(); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "The check of open payments failed; it is repeated in a minute."); }
                }
            }
            catch (OperationCanceledException) { }
        }
    }

    /// <summary>Tests only: sends every request for a payment provider to a simulator on this computer. Works in the development environment with a local address and nowhere else.</summary>
    public class PaymentSimulatorHandler : DelegatingHandler
    {
        private readonly Uri? _simulator;
        public PaymentSimulatorHandler(IConfiguration configuration, IHostEnvironment environment) =>
            _simulator = environment.IsDevelopment() && Uri.TryCreate(configuration["Payments:Simulator"], UriKind.Absolute, out var uri) && uri.IsLoopback ? uri : null;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_simulator != null && request.RequestUri is { } asked) request.RequestUri = new Uri(_simulator, $"/{asked.Host}{asked.PathAndQuery}");
            return base.SendAsync(request, cancellationToken);
        }
    }
}
