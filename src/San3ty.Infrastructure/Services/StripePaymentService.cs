using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using San3ty.Application.Interfaces.Payments;

namespace San3ty.Infrastructure.Services;

public class StripePaymentService : IStripePaymentService
{
    private readonly HttpClient httpClient;
    private readonly IConfiguration configuration;
    private readonly ILogger<StripePaymentService> logger;
    private readonly string secretKey;
    private readonly string publishableKey;
    private readonly string webhookSecret;
    private readonly bool allowUnitTestMockSimulation;

    // In-memory store strictly for isolated unit tests when explicitly opted in
    private static readonly ConcurrentDictionary<string, StripeCheckoutSessionResult> mockSessions = new();

    public StripePaymentService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<StripePaymentService> logger,
        bool allowUnitTestMockSimulation = false)
    {
        this.httpClient = httpClient;
        this.configuration = configuration;
        this.logger = logger;
        this.secretKey = configuration["Stripe:SecretKey"] ?? string.Empty;
        this.publishableKey = configuration["Stripe:PublishableKey"] ?? string.Empty;
        this.webhookSecret = configuration["Stripe:WebhookSecret"] ?? string.Empty;
        this.allowUnitTestMockSimulation = allowUnitTestMockSimulation;
    }

    private bool HasRealSecretKey() =>
        !string.IsNullOrWhiteSpace(secretKey) &&
        !secretKey.Contains("mock", StringComparison.OrdinalIgnoreCase);

    public string GetPublishableKey() => publishableKey;

    public async Task<StripeCheckoutSessionResult> CreateCheckoutSessionAsync(StripeCheckoutSessionRequest request)
    {
        var amountInSmallestUnit = (long)Math.Round(request.AmountInEgp * 100);

        if (HasRealSecretKey())
        {
            try
            {
                using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions");
                httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

                var formFields = new List<KeyValuePair<string, string>>
                {
                    new("payment_method_types[0]", "card"),
                    new("mode", "payment"),
                    new("line_items[0][price_data][currency]", "egp"),
                    new("line_items[0][price_data][unit_amount]", amountInSmallestUnit.ToString()),
                    new("line_items[0][price_data][product_data][name]", request.Description),
                    new("line_items[0][quantity]", "1"),
                    new("client_reference_id", request.BookingId.ToString()),
                    new("success_url", request.SuccessUrl),
                    new("cancel_url", request.CancelUrl),
                    new("metadata[BookingId]", request.BookingId.ToString()),
                    new("metadata[CustomerId]", request.CustomerId.ToString()),
                    new("metadata[OrderNumber]", request.OrderNumber),
                    new("metadata[PaymentType]", request.PaymentType)
                };

                foreach (var kvp in request.Metadata)
                {
                    formFields.Add(new($"metadata[{kvp.Key}]", kvp.Value));
                }

                httpRequest.Content = new FormUrlEncodedContent(formFields);
                var response = await httpClient.SendAsync(httpRequest);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    var id = root.GetProperty("id").GetString() ?? string.Empty;
                    var url = root.TryGetProperty("url", out var uProp) ? uProp.GetString() ?? string.Empty : string.Empty;
                    var paymentStatus = root.TryGetProperty("payment_status", out var psProp) ? psProp.GetString() ?? "unpaid" : "unpaid";
                    var status = root.TryGetProperty("status", out var sProp) ? sProp.GetString() ?? "open" : "open";

                    var result = new StripeCheckoutSessionResult
                    {
                        Success = true,
                        SessionId = id,
                        CheckoutUrl = url,
                        PaymentStatus = paymentStatus,
                        Status = status,
                        ClientReferenceId = request.BookingId.ToString(),
                        Amount = request.AmountInEgp,
                        Currency = "egp",
                        Metadata = new Dictionary<string, string>(request.Metadata)
                    };

                    if (allowUnitTestMockSimulation)
                    {
                        mockSessions[id] = result;
                    }
                    return result;
                }

                logger.LogWarning("Stripe Checkout Session API non-success: {StatusCode}", response.StatusCode);
                if (!allowUnitTestMockSimulation)
                {
                    return new StripeCheckoutSessionResult
                    {
                        Success = false,
                        ErrorMessage = "تعذر إنشاء جلسة الدفع الآمنة عبر Stripe. يرجى التحقق من إعدادات حساب Stripe."
                    };
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Stripe Checkout Session API call failed.");
                if (!allowUnitTestMockSimulation)
                {
                    return new StripeCheckoutSessionResult
                    {
                        Success = false,
                        ErrorMessage = "تعذر الاتصال بخوادم Stripe في الوقت الحالي. يرجى المحاولة لاحقاً."
                    };
                }
            }
        }
        else if (!allowUnitTestMockSimulation)
        {
            logger.LogWarning("Stripe SecretKey is not configured or is using a placeholder.");
            return new StripeCheckoutSessionResult
            {
                Success = false,
                ErrorMessage = "بوابة الدفع Stripe غير مهيأة حالياً (مفتاح Stripe SecretKey الحقيقي غير مضبوط)."
            };
        }

        // Unit-test isolated fallback (only when hostEnvironment == null)
        var mockSessionId = $"cs_test_3M{Random.Shared.Next(10000000, 99999999)}_{Guid.NewGuid().ToString("N")[..12]}";
        var mockUrl = request.SuccessUrl.Replace("{CHECKOUT_SESSION_ID}", mockSessionId);
        if (!mockUrl.Contains("session_id"))
        {
            mockUrl = mockUrl.Contains("?")
                ? $"{mockUrl}&session_id={mockSessionId}"
                : $"{mockUrl}?session_id={mockSessionId}";
        }

        var combinedMeta = new Dictionary<string, string>(request.Metadata);
        combinedMeta["BookingId"] = request.BookingId.ToString();
        combinedMeta["CustomerId"] = request.CustomerId.ToString();
        combinedMeta["OrderNumber"] = request.OrderNumber;
        combinedMeta["PaymentType"] = request.PaymentType;

        var mockResult = new StripeCheckoutSessionResult
        {
            Success = true,
            SessionId = mockSessionId,
            CheckoutUrl = mockUrl,
            PaymentStatus = "unpaid",
            Status = "open",
            ClientReferenceId = request.BookingId.ToString(),
            Amount = request.AmountInEgp,
            Currency = "egp",
            Metadata = combinedMeta
        };

        mockSessions[mockSessionId] = mockResult;
        return await Task.FromResult(mockResult);
    }

    public async Task<StripeCheckoutSessionResult> GetCheckoutSessionAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return new StripeCheckoutSessionResult { Success = false, ErrorMessage = "Session ID is required." };
        }

        if (HasRealSecretKey())
        {
            try
            {
                using var httpRequest = new HttpRequestMessage(HttpMethod.Get, $"https://api.stripe.com/v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}");
                httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

                var response = await httpClient.SendAsync(httpRequest);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    var id = root.GetProperty("id").GetString() ?? sessionId;
                    var paymentStatus = root.TryGetProperty("payment_status", out var psProp) ? psProp.GetString() ?? "unpaid" : "unpaid";
                    var status = root.TryGetProperty("status", out var sProp) ? sProp.GetString() ?? "open" : "open";
                    var clientRef = root.TryGetProperty("client_reference_id", out var crProp) ? crProp.GetString() ?? string.Empty : string.Empty;
                    var amountTotal = root.TryGetProperty("amount_total", out var amProp) ? (decimal)amProp.GetInt64() / 100m : 0m;

                    var meta = new Dictionary<string, string>();
                    if (root.TryGetProperty("metadata", out var metaProp) && metaProp.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in metaProp.EnumerateObject())
                        {
                            meta[prop.Name] = prop.Value.GetString() ?? string.Empty;
                        }
                    }

                    return new StripeCheckoutSessionResult
                    {
                        Success = true,
                        SessionId = id,
                        PaymentStatus = paymentStatus,
                        Status = status,
                        ClientReferenceId = clientRef,
                        Amount = amountTotal,
                        Currency = "egp",
                        Metadata = meta
                    };
                }

                logger.LogWarning("Stripe GetCheckoutSession returned non-success {StatusCode} for {SessionId}", response.StatusCode, sessionId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to retrieve Stripe session {SessionId} from API.", sessionId);
            }

            if (!allowUnitTestMockSimulation)
            {
                return new StripeCheckoutSessionResult
                {
                    Success = false,
                    SessionId = sessionId,
                    ErrorMessage = "تعذر التحقق من حالة جلسة الدفع عبر خوادم Stripe."
                };
            }
        }
        else if (!allowUnitTestMockSimulation)
        {
            return new StripeCheckoutSessionResult
            {
                Success = false,
                SessionId = sessionId,
                ErrorMessage = "بوابة الدفع Stripe غير مهيأة حالياً للتحقق من الجلسة."
            };
        }

        if (allowUnitTestMockSimulation && mockSessions.TryGetValue(sessionId, out var localSession))
        {
            return await Task.FromResult(localSession);
        }

        return await Task.FromResult(new StripeCheckoutSessionResult
        {
            Success = false,
            SessionId = sessionId,
            ErrorMessage = "Session not found."
        });
    }

    public void MarkSessionPaid(string sessionId)
    {
        if (!allowUnitTestMockSimulation)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(sessionId) && mockSessions.TryGetValue(sessionId, out var session))
        {
            session.PaymentStatus = "paid";
            session.Status = "complete";
        }
    }

    public bool VerifyWebhookSignature(string jsonPayload, string signatureHeader, string webhookSecret, out string? errorMessage)
    {
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            errorMessage = "Missing Stripe-Signature header.";
            return false;
        }

        var effectiveSecret = !string.IsNullOrWhiteSpace(webhookSecret) ? webhookSecret : this.webhookSecret;
        if (string.IsNullOrWhiteSpace(effectiveSecret) ||
            (!allowUnitTestMockSimulation && effectiveSecret.Contains("mock", StringComparison.OrdinalIgnoreCase)))
        {
            errorMessage = "Stripe WebhookSecret is not configured.";
            return false;
        }

        // Extract t (timestamp) and v1 (signature)
        long timestamp = 0;
        string? expectedSignature = null;

        var items = signatureHeader.Split(',');
        foreach (var item in items)
        {
            var parts = item.Trim().Split('=', 2);
            if (parts.Length == 2)
            {
                if (parts[0] == "t" && long.TryParse(parts[1], out var tVal))
                {
                    timestamp = tVal;
                }
                else if (parts[0] == "v1")
                {
                    expectedSignature = parts[1];
                }
            }
        }

        if (timestamp == 0 || string.IsNullOrEmpty(expectedSignature))
        {
            errorMessage = "Invalid Stripe-Signature format.";
            return false;
        }

        // Replay-attack tolerance window: reject events older/newer than 5 minutes
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Math.Abs(nowUnix - timestamp) > 300)
        {
            errorMessage = "Stripe-Signature timestamp is outside tolerance window.";
            return false;
        }

        // Construct signed payload: {timestamp}.{jsonPayload}
        var signedPayload = $"{timestamp}.{jsonPayload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(effectiveSecret));
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        var computedSignature = Convert.ToHexString(computedHash).ToLowerInvariant();

        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedSignature),
            Encoding.UTF8.GetBytes(expectedSignature.ToLowerInvariant())))
        {
            errorMessage = "Stripe-Signature does not match expected HMAC signature.";
            return false;
        }

        return true;
    }

    public async Task<StripePaymentResult> CreatePaymentIntentAsync(
        decimal amountInEgp,
        string description,
        Dictionary<string, string>? metadata = null)
    {
        var amountInSmallestUnit = (long)Math.Round(amountInEgp * 100);

        if (HasRealSecretKey())
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/payment_intents");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

                var formFields = new List<KeyValuePair<string, string>>
                {
                    new("amount", amountInSmallestUnit.ToString()),
                    new("currency", "egp"),
                    new("description", description),
                    new("payment_method_types[]", "card")
                };

                if (metadata != null)
                {
                    foreach (var kvp in metadata)
                    {
                        formFields.Add(new($"metadata[{kvp.Key}]", kvp.Value));
                    }
                }

                request.Content = new FormUrlEncodedContent(formFields);
                var response = await httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var id = doc.RootElement.GetProperty("id").GetString() ?? string.Empty;
                    var clientSecret = doc.RootElement.TryGetProperty("client_secret", out var csProp) ? csProp.GetString() ?? string.Empty : string.Empty;
                    var status = doc.RootElement.TryGetProperty("status", out var stProp) ? stProp.GetString() ?? "requires_payment_method" : "requires_payment_method";

                    return new StripePaymentResult
                    {
                        Success = true,
                        PaymentIntentId = id,
                        ClientSecret = clientSecret,
                        Status = status,
                        Amount = amountInEgp,
                        Currency = "egp"
                    };
                }

                logger.LogWarning("Stripe PaymentIntent API returned non-success: {StatusCode}", response.StatusCode);
                if (!allowUnitTestMockSimulation)
                {
                    return new StripePaymentResult
                    {
                        Success = false,
                        ErrorMessage = "تعذر إنشاء معاملة الدفع عبر Stripe."
                    };
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Stripe PaymentIntent API call failed.");
                if (!allowUnitTestMockSimulation)
                {
                    return new StripePaymentResult
                    {
                        Success = false,
                        ErrorMessage = "فشل الاتصال بخدمة مدفوعات Stripe."
                    };
                }
            }
        }
        else if (!allowUnitTestMockSimulation)
        {
            return new StripePaymentResult
            {
                Success = false,
                ErrorMessage = "مفتاح Stripe SecretKey غير مضبوط على الخادم لإتمام الدفع بالبطاقة."
            };
        }

        var mockId = $"pi_3M{Random.Shared.Next(10000000, 99999999)}{Guid.NewGuid().ToString("N")[..6]}";
        return await Task.FromResult(new StripePaymentResult
        {
            Success = true,
            PaymentIntentId = mockId,
            ClientSecret = $"{mockId}_secret_{Guid.NewGuid().ToString("N")[..16]}",
            Status = "succeeded",
            Amount = amountInEgp,
            Currency = "egp"
        });
    }

    public async Task<StripePaymentResult> ConfirmPaymentAsync(string paymentIntentId, string paymentMethodId = "pm_card_visa")
    {
        if (HasRealSecretKey() && !string.IsNullOrWhiteSpace(paymentIntentId))
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.stripe.com/v1/payment_intents/{Uri.EscapeDataString(paymentIntentId)}/confirm");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
                request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["payment_method"] = paymentMethodId
                });

                var response = await httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    var status = doc.RootElement.TryGetProperty("status", out var stProp) ? stProp.GetString() ?? "unknown" : "unknown";
                    return new StripePaymentResult
                    {
                        Success = string.Equals(status, "succeeded", StringComparison.OrdinalIgnoreCase),
                        PaymentIntentId = paymentIntentId,
                        Status = status
                    };
                }

                return new StripePaymentResult
                {
                    Success = false,
                    PaymentIntentId = paymentIntentId,
                    ErrorMessage = "تعذر تأكيد عملية الدفع عبر Stripe."
                };
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Stripe ConfirmPayment failed for {PaymentIntentId}", paymentIntentId);
                return new StripePaymentResult
                {
                    Success = false,
                    PaymentIntentId = paymentIntentId,
                    ErrorMessage = "حدث خطأ أثناء تأكيد الدفع مع Stripe."
                };
            }
        }

        if (!allowUnitTestMockSimulation)
        {
            return new StripePaymentResult
            {
                Success = false,
                PaymentIntentId = paymentIntentId,
                ErrorMessage = "مفتاح Stripe غير مهيأ لتأكيد المعاملة."
            };
        }

        return await Task.FromResult(new StripePaymentResult
        {
            Success = true,
            PaymentIntentId = paymentIntentId,
            Status = "succeeded"
        });
    }
}
