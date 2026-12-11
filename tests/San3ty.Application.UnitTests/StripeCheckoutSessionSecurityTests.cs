using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using San3ty.Application.Common;
using San3ty.Application.Mapping;
using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Services;
using Xunit;

namespace San3ty.Application.UnitTests;

public class TestConfiguration : IConfiguration
{
    private readonly System.Collections.Generic.Dictionary<string, string?> values;
    public TestConfiguration(System.Collections.Generic.Dictionary<string, string?> values) => this.values = values;

    public string? this[string key]
    {
        get => values.TryGetValue(key, out var v) ? v : null;
        set => values[key] = value;
    }

    public System.Collections.Generic.IEnumerable<IConfigurationSection> GetChildren() => System.Linq.Enumerable.Empty<IConfigurationSection>();
    public Microsoft.Extensions.Primitives.IChangeToken GetReloadToken() => throw new NotImplementedException();
    public IConfigurationSection GetSection(string key) => throw new NotImplementedException();
}

public class StripeCheckoutSessionSecurityTests
{
    private readonly IMapper mapper;
    private readonly IConfiguration configuration;

    public StripeCheckoutSessionSecurityTests()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TechnicianMappingProfile>();
            cfg.AddProfile<AdminMappingProfile>();
            cfg.AddProfile<CustomerMappingProfile>();
        });
        mapper = config.CreateMapper();

        var inMemorySettings = new System.Collections.Generic.Dictionary<string, string?>
        {
            {"Stripe:PublishableKey", "pk_test_mock"},
            {"Stripe:SecretKey", "sk_test_mock"},
            {"Stripe:WebhookSecret", "whsec_test_secret_for_unit_tests"}
        };
        configuration = new TestConfiguration(inMemorySettings);
    }

    private AppDbContext CreateTestDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"StripeCheckoutSecurityDb_{Guid.NewGuid()}")
            .Options;

        var context = new AppDbContext(options);
        DbSeeder.Seed(context, includeDemoData: true);
        return context;
    }

    private StripePaymentService CreateStripeService(bool allowMockSimulation = true)
    {
        var httpClient = new System.Net.Http.HttpClient();
        return new StripePaymentService(httpClient, configuration, NullLogger<StripePaymentService>.Instance, allowMockSimulation);
    }

    // 1. Normal Success Case: All checks pass, session created, webhook marks booking paid
    [Fact]
    public async Task Test1_NormalSuccess_StripeCheckoutSessionAndWebhook_MarksBookingConfirmed()
    {
        using var context = CreateTestDbContext();
        var stripeService = CreateStripeService();
        var customerService = new CustomerService(context, mapper, stripePaymentService: stripeService);
        var technicianService = new TechnicianService(context, mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();

        // Booking creation (Pending)
        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "صيانة مكيف سبليت",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع مصطفى النحاس"
        }, customer.Id);

        // Tech accepts (Accepted)
        await technicianService.AcceptBookingAsync(bookingId, tech.Id);

        // Valid location close to service
        var validLocation = new PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 15,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        // Create Checkout Session
        var (success, error, checkoutUrl, sessionId) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            validLocation,
            "https://san3ty.eg/Customer/CheckoutSuccess",
            "https://san3ty.eg/Customer/Checkout");

        Assert.True(success, $"Session creation should succeed: {error}");
        Assert.NotNull(sessionId);
        Assert.NotNull(checkoutUrl);
        Assert.Contains("cs_test_", sessionId);

        // Verify Pending payment recorded in DB with audit location
        var pendingPayment = await context.Payments.FirstOrDefaultAsync(p => p.GatewayReference == sessionId);
        Assert.NotNull(pendingPayment);
        Assert.Equal(PaymentStatus.Pending, pendingPayment.Status);
        Assert.Equal(150m, pendingPayment.Amount);
        Assert.True(pendingPayment.IsLocationVerified);

        // Booking remains Accepted until confirmed by Stripe
        var bookingBeforeWebhook = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Accepted, bookingBeforeWebhook?.Status);

        // Simulate Webhook / Verification confirmation (mark session as paid)
        var retrievedSession = await stripeService.GetCheckoutSessionAsync(sessionId);
        retrievedSession.PaymentStatus = "paid";

        var (webhookSuccess, webhookError) = await customerService.ProcessStripeCheckoutCompletedAsync(sessionId);
        Assert.True(webhookSuccess, $"Webhook processing should succeed: {webhookError}");

        // Assert booking is now Confirmed and payment Succeeded
        var confirmedBooking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Confirmed, confirmedBooking?.Status);

        var paidPayment = await context.Payments.FirstOrDefaultAsync(p => p.GatewayReference == sessionId);
        Assert.Equal(PaymentStatus.Succeeded, paidPayment?.Status);
        Assert.NotNull(paidPayment?.PaidAt);
    }

    // 2. Failed Check: No session must be created when location is invalid or status is Pending
    [Fact]
    public async Task Test2_FailedCheck_NoSessionCreated_WhenStatusPendingOrLocationInvalid()
    {
        using var context = CreateTestDbContext();
        var stripeService = CreateStripeService();
        var customerService = new CustomerService(context, mapper, stripePaymentService: stripeService);
        var tech = await context.Technicians.FirstAsync();
        var customer = await context.Customers.FirstAsync();

        // 1. Create booking (Status = Pending) with Cairo coordinates
        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "عطل صيانة",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "عباس العقاد",
            Latitude = 30.0444,
            Longitude = 31.2357
        }, customer.Id);

        var validLocation = new PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        // Attempt while still Pending -> MUST FAIL
        var (pendingAttemptSuccess, pendingErr, _, pendingSessionId) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            validLocation,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        Assert.False(pendingAttemptSuccess);
        Assert.Null(pendingSessionId);
        Assert.Contains("مراجعة الفني", pendingErr);

        // Now Tech accepts -> status = Accepted
        var technicianService = new TechnicianService(context, mapper);
        await technicianService.AcceptBookingAsync(bookingId, tech.Id);

        // Attempt with Far Location (> 25 km, e.g. Alexandria coordinates 31.2001, 29.9187 vs Cairo) -> MUST FAIL
        var farLocation = new PaymentLocationDto
        {
            Latitude = 31.2001,
            Longitude = 29.9187,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var (farAttemptSuccess, farErr, _, farSessionId) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            farLocation,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        Assert.False(farAttemptSuccess);
        Assert.Null(farSessionId);
        Assert.Contains("25 كم", farErr);

        // Ensure no payment was persisted in DB
        var paymentsCount = await context.Payments.CountAsync(p => p.BookingId == bookingId);
        Assert.Equal(0, paymentsCount);
    }

    // 3. Direct API Call without valid data (missing location, coordinates out of bounds, expired timestamp)
    [Theory]
    [InlineData(null, null, null, false)] // Missing location
    [InlineData(120.0, 31.0, 0L, false)] // Latitude > 90 (out of bounds)
    [InlineData(30.0, 200.0, 0L, false)] // Longitude > 180 (out of bounds)
    [InlineData(30.0444, 31.2357, -1000000000L, false)] // Expired timestamp (> 10 mins ago)
    public async Task Test3_DirectApiCall_WithoutValidData_IsRejected(double? lat, double? lng, long? tsOffsetMs, bool expectedSuccess)
    {
        using var context = CreateTestDbContext();
        var stripeService = CreateStripeService();
        var customerService = new CustomerService(context, mapper, stripePaymentService: stripeService);
        var technicianService = new TechnicianService(context, mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();

        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "عطل كهربائي",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "مكرم عبيد"
        }, customer.Id);

        await technicianService.AcceptBookingAsync(bookingId, tech.Id);

        PaymentLocationDto? location = null;
        if (lat.HasValue && lng.HasValue)
        {
            var baseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            location = new PaymentLocationDto
            {
                Latitude = lat.Value,
                Longitude = lng.Value,
                Accuracy = 10,
                Timestamp = baseTime + (tsOffsetMs ?? 0)
            };
        }

        var (success, _, _, sessionId) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            location,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        Assert.Equal(expectedSuccess, success);
        Assert.Null(sessionId);
    }

    // 4. Duplicate Click (Idempotency): Repeated clicks do not create duplicate sessions or duplicate charges
    [Fact]
    public async Task Test4_DuplicateClick_Idempotency_DoesNotCreateDuplicateSessionsOrCharges()
    {
        using var context = CreateTestDbContext();
        var stripeService = CreateStripeService();
        var customerService = new CustomerService(context, mapper, stripePaymentService: stripeService);
        var technicianService = new TechnicianService(context, mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();

        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "صيانة تسريب",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع النزهة"
        }, customer.Id);

        await technicianService.AcceptBookingAsync(bookingId, tech.Id);

        var validLocation = new PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        // First click
        var (success1, _, _, sessionId1) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            validLocation,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        Assert.True(success1);
        Assert.NotNull(sessionId1);

        // Immediate second click (duplicate click simulation)
        var (success2, _, _, sessionId2) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            validLocation,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        Assert.True(success2);
        // Must reuse open existing session without creating a duplicate pending charge
        Assert.Equal(sessionId1, sessionId2);

        var pendingPaymentsCount = await context.Payments.CountAsync(p => p.BookingId == bookingId && p.PaymentType == PaymentType.Deposit);
        Assert.Equal(1, pendingPaymentsCount);
    }

    // 5. Fake Success URL: Order must NOT become paid when someone visits success URL with fake/unpaid session
    [Fact]
    public async Task Test5_FakeSuccessUrl_OrderMustNotBecomePaid()
    {
        using var context = CreateTestDbContext();
        var stripeService = CreateStripeService();
        var customerService = new CustomerService(context, mapper, stripePaymentService: stripeService);
        var technicianService = new TechnicianService(context, mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();

        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "عطل اختبار الفيك يو ار ال",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد"
        }, customer.Id);

        await technicianService.AcceptBookingAsync(bookingId, tech.Id);

        // Attacker creates a fake session ID or visits success URL with fake param
        var fakeSessionId = $"cs_fake_session_{Guid.NewGuid():N}";

        var (success, error) = await customerService.ProcessStripeCheckoutCompletedAsync(fakeSessionId);

        // MUST FAIL
        Assert.False(success);
        Assert.NotNull(error);

        // Booking MUST NOT be paid / MUST remain Accepted
        var booking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Accepted, booking?.Status);

        // Even with a valid session that is still UNPAID, it must NOT mark paid
        var validLocation = new PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var (_, _, _, realSessionId) = await customerService.CreateDepositCheckoutSessionAsync(
            bookingId,
            customer.Id,
            validLocation,
            "https://san3ty.eg/success",
            "https://san3ty.eg/cancel");

        // The session exists but payment_status is "unpaid"
        var (unpaidSuccess, unpaidError) = await customerService.ProcessStripeCheckoutCompletedAsync(realSessionId!);
        Assert.False(unpaidSuccess);
        Assert.Contains("غير مكتملة", unpaidError);

        var stillUnpaidBooking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Accepted, stillUnpaidBooking?.Status);
    }

    // 6. Webhook HMAC-SHA256 Signature Security Test
    [Fact]
    public async Task Test6_Webhook_SignatureValidation_Security()
    {
        var stripeService = CreateStripeService();
        var secret = "whsec_test_secret_for_unit_tests";
        var payload = "{\"id\":\"evt_test_123\",\"type\":\"checkout.session.completed\"}";
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Valid signature computation
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        var validSignatureHeader = $"t={timestamp},v1={Convert.ToHexString(hash).ToLowerInvariant()}";

        // Test with valid signature
        var isValid = stripeService.VerifyWebhookSignature(payload, validSignatureHeader, secret, out var validErr);
        Assert.True(isValid);
        Assert.Null(validErr);

        // Test with tampered/fake signature
        var fakeSignatureHeader = $"t={timestamp},v1=deadbeef1234567890abcdefdeadbeef1234567890abcdefdeadbeef1234567890";
        var isFakeValid = stripeService.VerifyWebhookSignature(payload, fakeSignatureHeader, secret, out var fakeErr);
        Assert.False(isFakeValid);
        Assert.NotNull(fakeErr);

        // Test with tampered payload
        var tamperedPayload = "{\"id\":\"evt_test_TAMPERED\",\"type\":\"checkout.session.completed\"}";
        var isTamperedValid = stripeService.VerifyWebhookSignature(tamperedPayload, validSignatureHeader, secret, out var tamperedErr);
        Assert.False(isTamperedValid);
        Assert.NotNull(tamperedErr);

        // Test with expired timestamp (> 5 minutes replay attack)
        var oldTimestamp = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeSeconds();
        var oldSignedPayload = $"{oldTimestamp}.{payload}";
        var oldHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(oldSignedPayload));
        var expiredSignatureHeader = $"t={oldTimestamp},v1={Convert.ToHexString(oldHash).ToLowerInvariant()}";
        var isExpiredValid = stripeService.VerifyWebhookSignature(payload, expiredSignatureHeader, secret, out var expiredErr);
        Assert.False(isExpiredValid);
        Assert.NotNull(expiredErr);
    }

    // 7. Production Runtime Safety: StripePaymentService (default allowMockSimulation=false) refuses mock keys
    [Fact]
    public async Task Test7_ProductionStripeService_RefusesMockKeysAndDoesNotFakeSuccess()
    {
        var prodStripeService = CreateStripeService(allowMockSimulation: false);

        var sessionRes = await prodStripeService.CreateCheckoutSessionAsync(new San3ty.Application.Interfaces.Payments.StripeCheckoutSessionRequest
        {
            BookingId = 1,
            CustomerId = 1,
            OrderNumber = "ORD-PROD-TEST",
            AmountInEgp = 150m,
            Description = "Test",
            SuccessUrl = "https://san3ty.eg/success",
            CancelUrl = "https://san3ty.eg/cancel"
        });
        Assert.False(sessionRes.Success);

        var intentRes = await prodStripeService.CreatePaymentIntentAsync(150m, "Test");
        Assert.False(intentRes.Success);

        var confirmRes = await prodStripeService.ConfirmPaymentAsync("pi_fake_123");
        Assert.False(confirmRes.Success);
    }
}
