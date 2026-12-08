namespace San3ty.Application.Interfaces.Payments;

public class StripePaymentResult
{
    public bool Success { get; set; }
    public string PaymentIntentId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "egp";
}

public class StripeCheckoutSessionRequest
{
    public int BookingId { get; set; }
    public int CustomerId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public decimal AmountInEgp { get; set; }
    public string Description { get; set; } = string.Empty;
    public string PaymentType { get; set; } = "Deposit";
    public string SuccessUrl { get; set; } = string.Empty;
    public string CancelUrl { get; set; } = string.Empty;
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class StripeCheckoutSessionResult
{
    public bool Success { get; set; }
    public string SessionId { get; set; } = string.Empty;
    public string CheckoutUrl { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = "unpaid";
    public string Status { get; set; } = "open";
    public string ClientReferenceId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "egp";
    public string ErrorMessage { get; set; } = string.Empty;
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public interface IStripePaymentService
{
    Task<StripePaymentResult> CreatePaymentIntentAsync(decimal amountInEgp, string description, Dictionary<string, string>? metadata = null);
    Task<StripePaymentResult> ConfirmPaymentAsync(string paymentIntentId, string paymentMethodId = "pm_card_visa");
    string GetPublishableKey();

    Task<StripeCheckoutSessionResult> CreateCheckoutSessionAsync(StripeCheckoutSessionRequest request);
    Task<StripeCheckoutSessionResult> GetCheckoutSessionAsync(string sessionId);
    bool VerifyWebhookSignature(string jsonPayload, string signatureHeader, string webhookSecret, out string? errorMessage);
    void MarkSessionPaid(string sessionId);
}
