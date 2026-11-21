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

public interface IStripePaymentService
{
    Task<StripePaymentResult> CreatePaymentIntentAsync(decimal amountInEgp, string description, Dictionary<string, string>? metadata = null);
    Task<StripePaymentResult> ConfirmPaymentAsync(string paymentIntentId, string paymentMethodId = "pm_card_visa");
    string GetPublishableKey();
}
