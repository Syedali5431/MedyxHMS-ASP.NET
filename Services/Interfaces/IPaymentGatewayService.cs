using MedyxHMS.Models;

namespace MedyxHMS.Services.Interfaces
{
    public interface IPaymentGatewayService
    {
        /// <summary>
        /// Initiates a checkout session and returns the redirect URL (or form HTML for POST-based gateways).
        /// </summary>
        Task<PaymentGatewayResult> InitiateAsync(PaymentGatewayRequest request);

        /// <summary>
        /// Checks a confirmation that carries the provider's own signature. For all other providers use <see cref="LookupAsync"/>.
        /// </summary>
        Task<PaymentGatewayCallbackResult> HandleCallbackAsync(string gateway, IQueryCollection query, IFormCollection form);

        /// <summary>Asks the provider itself what became of a payment. Nothing that a browser sent is used.</summary>
        Task<PaymentGatewayCallbackResult> LookupAsync(string gateway, string reference, string providerId);

        /// <summary>The payment a server message is about. Not valid when its signature is wrong or cannot be checked.</summary>
        Task<PaymentNotification> ReadNotificationAsync(string gateway, IHeaderDictionary headers, IQueryCollection query, string body);

        /// <summary>True when the keys of a provider are saved.</summary>
        Task<bool> IsSetUpAsync(string gateway);
    }

    public record PaymentNotification(bool Valid, string Reference = "", string ProviderId = "");

    public class PaymentGatewayRequest
    {
        /// <summary>Our number of this attempt, for example BILL12-20260304101530.</summary>
        public string Reference { get; set; } = string.Empty;
        public int BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "PKR";
        public string PatientName { get; set; } = string.Empty;
        public string PatientEmail { get; set; } = string.Empty;
        public string PatientPhone { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string CallbackUrl { get; set; } = string.Empty;
        public string ReturnUrl { get; set; } = string.Empty;
        public string CancelUrl { get; set; } = string.Empty;
    }

    public class PaymentGatewayResult
    {
        public bool Success { get; set; }
        public string? RedirectUrl { get; set; }
        /// <summary>For providers that are opened with a posted form.</summary>
        public string? PostUrl { get; set; }
        public Dictionary<string, string> PostFields { get; set; } = new();
        /// <summary>The provider's own number of the payment.</summary>
        public string ProviderId { get; set; } = string.Empty;
        public string? Error { get; set; }
    }

    public class PaymentGatewayCallbackResult
    {
        public bool Success { get; set; }
        public int BillId { get; set; }
        /// <summary>The provider has not received the money yet; ask again later.</summary>
        public bool Open { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string TransactionId { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string? Error { get; set; }
    }
}
