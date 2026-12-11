using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.Interfaces.Payments;

namespace San3ty.Web.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsWebhookController : ControllerBase
{
    private readonly IStripePaymentService stripePaymentService;
    private readonly ICustomerBookingService bookingService;
    private readonly IConfiguration configuration;
    private readonly ILogger<PaymentsWebhookController> logger;

    public PaymentsWebhookController(
        IStripePaymentService stripePaymentService,
        ICustomerBookingService bookingService,
        IConfiguration configuration,
        ILogger<PaymentsWebhookController> logger)
    {
        this.stripePaymentService = stripePaymentService;
        this.bookingService = bookingService;
        this.configuration = configuration;
        this.logger = logger;
    }

    /// <summary>
    /// Stripe Webhook Endpoint receiving asynchronous payment notifications from Stripe.
    /// Strictly verifies HMAC signature before accepting or processing events.
    /// </summary>
    [HttpPost("stripe-webhook")]
    public async Task<IActionResult> HandleStripeWebhook()
    {
        string json;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            json = await reader.ReadToEndAsync();
        }

        var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
        var webhookSecret = configuration["Stripe:WebhookSecret"];

        if (string.IsNullOrWhiteSpace(webhookSecret) || webhookSecret.Contains("mock", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogError("Rejected Stripe webhook: Stripe:WebhookSecret is not configured.");
            return StatusCode(503, new { error = "Stripe webhook secret is not configured on the server." });
        }

        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            logger.LogWarning("Rejected Stripe webhook: Missing Stripe-Signature header.");
            return BadRequest(new { error = "Missing Stripe-Signature header." });
        }

        var isValidSignature = stripePaymentService.VerifyWebhookSignature(
            json,
            signatureHeader,
            webhookSecret,
            out var sigError);

        if (!isValidSignature)
        {
            logger.LogWarning("Rejected Stripe webhook: Invalid signature ({Error}).", sigError);
            return BadRequest(new { error = "Invalid signature.", details = sigError });
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var eventType = root.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : null;

            logger.LogInformation("Processing verified Stripe webhook event: {EventType}", eventType);

            if (eventType == "checkout.session.completed")
            {
                if (root.TryGetProperty("data", out var dataProp) &&
                    dataProp.TryGetProperty("object", out var objProp) &&
                    objProp.TryGetProperty("id", out var idProp))
                {
                    var sessionId = idProp.GetString();
                    if (!string.IsNullOrEmpty(sessionId))
                    {
                        var (success, error) = await bookingService.ProcessStripeCheckoutCompletedAsync(sessionId);
                        if (!success)
                        {
                            logger.LogWarning("Stripe session {SessionId} completion processing returned warning: {Error}", sessionId, error);
                        }
                        else
                        {
                            logger.LogInformation("Successfully confirmed and marked booking paid via Stripe webhook for session {SessionId}.", sessionId);
                        }
                    }
                }
            }

            return Ok(new { received = true });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing Stripe webhook payload.");
            return StatusCode(500, new { error = "Internal error processing webhook payload." });
        }
    }
}
