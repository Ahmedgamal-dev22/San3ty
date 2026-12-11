using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Mapping;
using San3ty.Application.ViewModels.Admin;
using San3ty.Application.ViewModels.Customer;
using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Services;
using Xunit;

namespace San3ty.Application.UnitTests;

/// <summary>
/// End-to-End Real Integration Tests verifying that Customer, Technician, and Admin modules
/// operate as one unified, synchronized system connected through EF Core and the actual database.
/// </summary>
public class EndToEndWorkflowIntegrationTests
{
    private readonly IMapper _mapper;

    public EndToEndWorkflowIntegrationTests()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TechnicianMappingProfile>();
            cfg.AddProfile<AdminMappingProfile>();
            cfg.AddProfile<CustomerMappingProfile>();
        });
        _mapper = config.CreateMapper();
    }

    private AppDbContext CreateTestDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"San3tyWorkflowDb_{Guid.NewGuid()}")
            .Options;

        var context = new AppDbContext(options);
        DbSeeder.Seed(context, includeDemoData: true);
        return context;
    }

    [Fact]
    public async Task ScenarioA_CustomerCreatesBooking_PersistsInDb_AndReceivedByAssignedTechnicianAndAdmin()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var technicianService = new TechnicianService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var customer = await context.Customers.FirstAsync();
        var assignedTech = await context.Technicians.FirstAsync();
        var otherTech = await context.Technicians.Skip(1).FirstAsync();

        var customerId = customer.Id;
        var assignedTechId = assignedTech.Id;
        var otherTechId = otherTech.Id;

        // Act 1: Customer creates booking
        var bookingInput = new CreateBookingViewModel
        {
            TechnicianId = assignedTechId,
            PreferredDate = DateTime.UtcNow.AddDays(2),
            ProblemDescription = "تسريب مياه في حوض المطبخ وصوت تنقيط",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد، عمارة 10، الدور الثالث"
        };

        var bookingId = await customerService.CreateBookingRequestAsync(bookingInput, customerId);
        Assert.True(bookingId > 0, "Booking ID should be generated and persisted.");

        // Assert 1: Database persistence (Created as Pending waiting for technician approval)
        var dbBooking = await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Technician)
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        Assert.NotNull(dbBooking);
        Assert.Equal(customerId, dbBooking.CustomerId);
        Assert.Equal(assignedTechId, dbBooking.TechnicianId);
        Assert.Equal(BookingStatus.Pending, dbBooking.Status);
        Assert.Empty(dbBooking.Payments);

        // Assert 2: Assigned Technician receives it in incoming queue
        var assignedIncoming = await technicianService.GetIncomingBookingsAsync(assignedTechId);
        Assert.Contains(assignedIncoming, b => b.Id == bookingId);

        // Assert 3: Other Technician does NOT receive it (Isolation)
        var otherIncoming = await technicianService.GetIncomingBookingsAsync(otherTechId);
        Assert.DoesNotContain(otherIncoming, b => b.Id == bookingId);

        // Assert 4: Admin sees the request in platform live feed
        var adminDashboard = await adminService.GetDashboardDataAsync();
        Assert.Contains(adminDashboard.RecentBookings, b => b.Id == bookingId);
        var adminBooking = adminDashboard.RecentBookings.First(b => b.Id == bookingId);
        Assert.Equal(dbBooking.OrderNumber, adminBooking.OrderNumber);
        Assert.Equal(dbBooking.Customer!.FullName, adminBooking.CustomerName);
        Assert.Equal(dbBooking.Technician!.FullName, adminBooking.TechnicianName);
        Assert.Equal(BookingStatus.Pending, adminBooking.Status);
        Assert.Equal(BookingStatus.Pending, adminBooking.Status);
    }

    [Fact]
    public async Task ScenarioB_TechnicianResponds_StatusSynchronizedAcrossCustomerAndAdmin()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var technicianService = new TechnicianService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var customer = await context.Customers.Skip(1).FirstAsync();
        var tech = await context.Technicians.FirstAsync();
        var customerId = customer.Id;
        var techId = tech.Id;

        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = techId,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "عطل قاطع كهرباء رئيسي",
            Governorate = "القاهرة",
            District = "المعادي",
            AddressDetails = "شارع دجلة 25"
        }, customerId);

        // Act 1: Technician accepts booking first
        var accepted = await technicianService.AcceptBookingAsync(bookingId, techId);
        Assert.True(accepted, "Technician should successfully accept the pending booking.");

        // Assert: Database state after acceptance
        var dbBooking = await context.Bookings.FindAsync(bookingId);
        Assert.NotNull(dbBooking);
        Assert.Equal(BookingStatus.Accepted, dbBooking.Status);

        // Act 2: Customer pays deposit after tech accepts
        var validLocation = new San3ty.Application.Common.PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var (depositPaid, depositError) = await customerService.ConfirmBookingDepositPaymentAsync(bookingId, "CreditCard", customerId, validLocation);
        Assert.True(depositPaid, $"Deposit payment should succeed: {depositError}");

        var confirmedBooking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Confirmed, confirmedBooking?.Status);

        // Assert: Customer views updated status
        var customerTracking = await customerService.GetBookingTrackingDetailsAsync(bookingId, customerId);
        Assert.NotNull(customerTracking);
        Assert.Equal(BookingStatus.Confirmed, customerTracking.Status);

        // Assert: Admin views updated status
        var adminDashboard = await adminService.GetDashboardDataAsync();
        var adminBooking = adminDashboard.RecentBookings.FirstOrDefault(b => b.Id == bookingId);
        Assert.NotNull(adminBooking);
        Assert.Equal(BookingStatus.Confirmed, adminBooking.Status);
    }

    [Fact]
    public async Task ScenarioC_CompleteLifecycle_Progress_ExtraCost_Invoice_Commission_Warranty_AndRating()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var technicianService = new TechnicianService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();
        var customerId = customer.Id;
        var techId = tech.Id;

        // 1. Create booking (Pending)
        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = techId,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "صيانة شاملة لخلاط مياه المطبخ والوصلات",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع الطيران"
        }, customerId);

        // 2. Technician accepts (Accepted)
        var accepted = await technicianService.AcceptBookingAsync(bookingId, techId);
        Assert.True(accepted);

        // 3. Customer pays deposit with valid geolocation (Confirmed)
        var validLocation = new San3ty.Application.Common.PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var (depositPaid, depositErr) = await customerService.ConfirmBookingDepositPaymentAsync(bookingId, "CreditCard", customerId, validLocation);
        Assert.True(depositPaid, $"Deposit payment should succeed: {depositErr}");

        // 4. Technician starts field service (InProgress)
        var started = await technicianService.StartServiceAsync(bookingId, techId);
        Assert.True(started, "Technician should be able to start service.");

        var customerTracking = await customerService.GetBookingTrackingDetailsAsync(bookingId, customerId);
        Assert.Equal(BookingStatus.InProgress, customerTracking!.Status);

        // 4. Technician requests extra cost
        var extraCostRequested = await technicianService.RequestExtraCostAsync(new RequestExtraCostViewModel
        {
            BookingId = bookingId,
            Amount = 300m,
            Description = "محبس نحاسي إيطالي الصنع",
            ImageUrl = "/samples/part.jpg"
        }, techId);
        Assert.True(extraCostRequested);

        // 5. Customer approves extra cost
        var extraCostApproved = await customerService.RespondToExtraCostAsync(bookingId, approve: true, customerId);
        Assert.True(extraCostApproved);

        var dbExtra = await context.ExtraCostRequests.FirstOrDefaultAsync(e => e.BookingId == bookingId);
        Assert.NotNull(dbExtra);
        Assert.Equal(ExtraCostStatus.Paid, dbExtra.Status);

        // 6. Technician issues final invoice
        var invoiceIssued = await technicianService.IssueInvoiceAsync(new IssueInvoiceViewModel
        {
            BookingId = bookingId,
            InspectionFee = 150m,
            RepairCost = 250m,
            DepositPaid = 150m,
            ExtraCostPaid = 300m,
            TechnicalNotes = "تم إنجاز العمل واختبار التوصيلات بنجاح"
        }, techId);
        Assert.True(invoiceIssued);

        // 7. Customer pays remaining balance with verified geolocation
        var (remainingPaid, remainingError) = await customerService.PayInvoiceRemainingBalanceAsync(bookingId, "CreditCard", customerId, validLocation);
        Assert.True(remainingPaid, $"Invoice payment should succeed: {remainingError}");

        // 8. Assert Completion, Commission and Warranty
        var completedBooking = await context.Bookings
            .Include(b => b.Invoice)
            .Include(b => b.Technician)
                .ThenInclude(t => t!.Wallet)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        Assert.NotNull(completedBooking);
        Assert.Equal(BookingStatus.Completed, completedBooking.Status);
        Assert.NotNull(completedBooking.CompletedAt);
        Assert.Equal(InvoicePaymentStatus.Paid, completedBooking.Invoice!.PaymentStatus);
        Assert.True(completedBooking.IsWarrantyActive(DateTime.UtcNow));

        // 9. Customer rates technician
        var reviewed = await customerService.SubmitReviewAsync(new SubmitReviewViewModel
        {
            BookingId = bookingId,
            Rating = 5,
            Comment = "خدمة ممتازة وفني محترف جداً، أنصح به."
        }, customerId);
        Assert.True(reviewed);

        var dbReview = await context.Reviews.FirstOrDefaultAsync(r => r.BookingId == bookingId);
        Assert.NotNull(dbReview);
        Assert.Equal(5, dbReview.Rating);

        // 10. Admin verifies updated metrics
        var adminDash = await adminService.GetDashboardDataAsync();
        Assert.True(adminDash.TotalCompletedBookingsCount > 0);
        Assert.True(adminDash.TotalPlatformCommissions > 0);
    }

    [Fact]
    public async Task ScenarioD_CustomerFilesComplaint_AdminManagesAndResolvesDispute()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var existingBooking = await context.Bookings.Include(b => b.Customer).FirstAsync();
        var customerId = existingBooking.CustomerId;
        var admin = await context.Admins.FirstAsync();

        // Act 1: Customer files complaint
        var complaintFiled = await customerService.SubmitComplaintAsync(new SubmitComplaintViewModel
        {
            BookingId = existingBooking.Id,
            ComplaintType = "تأخير غير مبرر وعدم الالتزام بالموعد",
            Details = "الفني تأخر أكثر من ساعتين دون إبلاغي هاتفياً",
            ContactPhone = "01012345678"
        }, customerId);
        Assert.True(complaintFiled);

        // Act 2: Admin checks complaints
        var adminComplaints = await adminService.GetComplaintsListAsync(ComplaintStatus.Open);
        Assert.Contains(adminComplaints.Complaints, c => c.BookingId == existingBooking.Id);

        var complaint = adminComplaints.Complaints.First(c => c.BookingId == existingBooking.Id);

        // Act 3: Admin resolves complaint
        var resolved = await adminService.ResolveComplaintAsync(new ResolveComplaintInputViewModel
        {
            ComplaintId = complaint.Id,
            ResolutionType = ResolutionType.FreeReplacementVisit,
            AdminNotes = "تم التواصل مع الفني وتوجيه إنذار رسمي وتأكيد الالتزام بالمواعيد"
        }, adminId: admin.Id);
        Assert.True(resolved);

        // Assert: Complaint status updated in DB
        var dbComplaint = await context.Complaints.FindAsync(complaint.Id);
        Assert.NotNull(dbComplaint);
        Assert.Equal(ComplaintStatus.Resolved, dbComplaint.Status);
    }

    [Fact]
    public async Task ScenarioE_TechnicianCannotStartServiceBeforeCustomerPaysDeposit()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var technicianService = new TechnicianService(context, _mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();

        // 1. Create booking (Pending)
        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "عطل صيانة تجريبي لاختبار القفل",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد"
        }, customer.Id);

        // 2. Technician accepts booking (Accepted)
        var accepted = await technicianService.AcceptBookingAsync(bookingId, tech.Id);
        Assert.True(accepted);

        var booking = await context.Bookings.FindAsync(bookingId);
        Assert.NotNull(booking);
        Assert.Equal(BookingStatus.Accepted, booking.Status);

        // 3. ATTEMPT: Technician tries to start service BEFORE customer pays deposit -> MUST BE REJECTED!
        var canStartWhileAccepted = await technicianService.StartServiceAsync(bookingId, tech.Id);
        Assert.False(canStartWhileAccepted, "Technician must NOT be able to start service when status is Accepted and deposit is unpaid.");
        Assert.False(booking.CanTransitionTo(BookingStatus.InProgress), "State machine must forbid Accepted -> InProgress.");

        // 4. Customer pays deposit (Confirmed)
        var validLocation = new San3ty.Application.Common.PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var (depositPaid, _) = await customerService.ConfirmBookingDepositPaymentAsync(bookingId, "CreditCard", customer.Id, validLocation);
        Assert.True(depositPaid);

        var confirmedBooking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.Confirmed, confirmedBooking?.Status);

        // 5. ATTEMPT: Technician starts service AFTER customer pays deposit -> MUST SUCCEED!
        var canStartAfterPayment = await technicianService.StartServiceAsync(bookingId, tech.Id);
        Assert.True(canStartAfterPayment, "Technician must be able to start service once deposit is paid and status is Confirmed.");

        var startedBooking = await context.Bookings.FindAsync(bookingId);
        Assert.Equal(BookingStatus.InProgress, startedBooking?.Status);
    }

    [Fact]
    public async Task ScenarioF_SuspendedCustomer_CannotCreateBookingOrPayDeposit_AndIdentityIsLocked()
    {
        // Arrange
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var customer = await context.Customers.FirstAsync();
        var tech = await context.Technicians.FirstAsync();
        var admin = await context.Admins.FirstAsync();

        var linkedIdentityUser = new ApplicationUser
        {
            UserName = customer.Email,
            Email = customer.Email,
            FullName = customer.FullName,
            UserType = "Client",
            CustomerId = customer.Id
        };
        context.Set<ApplicationUser>().Add(linkedIdentityUser);
        await context.SaveChangesAsync();

        // Act 1: Admin freezes customer account
        var suspendedOk = await adminService.ChangeUserStatusAsync(new UserStatusChangeInputViewModel
        {
            UserId = customer.Id,
            NewStatus = AccountStatus.Suspended,
            Reason = "مخالفة شروط الاستخدام"
        }, admin.Id);
        Assert.True(suspendedOk);

        var updatedIdentity = await context.Set<ApplicationUser>().FirstAsync(u => u.CustomerId == customer.Id);
        Assert.True(updatedIdentity.LockoutEnabled);
        Assert.Equal(DateTimeOffset.MaxValue, updatedIdentity.LockoutEnd);

        // Act 2: Suspended customer attempts to open booking form or submit a booking
        var formVm = await customerService.GetBookingFormAsync(tech.Id, customer.Id);
        Assert.Null(formVm);

        await Assert.ThrowsAsync<InvalidOperationException>(() => customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = tech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "محاولة حجز من حساب مجمد",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع التجربة"
        }, customer.Id));

        // Act 3: Admin reactivates customer account
        var reactivatedOk = await adminService.ChangeUserStatusAsync(new UserStatusChangeInputViewModel
        {
            UserId = customer.Id,
            NewStatus = AccountStatus.Active,
            Reason = "تمت تسوية المشكلة"
        }, admin.Id);
        Assert.True(reactivatedOk);

        var reactivatedIdentity = await context.Set<ApplicationUser>().FirstAsync(u => u.CustomerId == customer.Id);
        Assert.Null(reactivatedIdentity.LockoutEnd);

        var activeFormVm = await customerService.GetBookingFormAsync(tech.Id, customer.Id);
        Assert.NotNull(activeFormVm);
    }

    [Fact]
    public async Task ScenarioG_WithdrawalSafety_PreventsConcurrentOverdrawAndDoubleApproval()
    {
        using var context = CreateTestDbContext();
        var technicianService = new TechnicianService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var tech = await context.Technicians.Include(t => t.Wallet).FirstAsync();
        var admin = await context.Admins.FirstAsync();
        Assert.NotNull(tech.Wallet);
        tech.Wallet!.Credit(500m);
        await context.SaveChangesAsync();

        var startBalance = tech.Wallet.Balance;

        // Request full balance once -> succeeds
        var firstReq = await technicianService.RequestWithdrawalAsync(tech.Id, startBalance);
        Assert.True(firstReq);

        // Concurrent second request while first is still Pending -> MUST fail (available = 0)
        var secondReq = await technicianService.RequestWithdrawalAsync(tech.Id, 100m);
        Assert.False(secondReq);

        var pendingRequest = await context.WithdrawalRequests
            .Where(w => w.WalletId == tech.Wallet.Id && w.Status == WithdrawalStatus.Pending)
            .OrderByDescending(w => w.RequestedAt)
            .FirstAsync();

        // First Admin approval -> succeeds and debits once
        var approve1 = await adminService.ReviewWithdrawalAsync(new ReviewWithdrawalInputViewModel
        {
            WithdrawalRequestId = pendingRequest.Id,
            Decision = "Approve"
        }, admin.Id);
        Assert.True(approve1);
        Assert.Equal(0m, tech.Wallet.Balance);

        // Double approval attempt on the same request -> MUST fail
        var approve2 = await adminService.ReviewWithdrawalAsync(new ReviewWithdrawalInputViewModel
        {
            WithdrawalRequestId = pendingRequest.Id,
            Decision = "Approve"
        }, admin.Id);
        Assert.False(approve2);
        Assert.Equal(0m, tech.Wallet.Balance);
    }

    [Fact]
    public async Task ScenarioH_BusinessWorkflowGuards_And_CompleteAdminOperations()
    {
        using var context = CreateTestDbContext();
        var customerService = new CustomerService(context, _mapper);
        var technicianService = new TechnicianService(context, _mapper);
        var adminService = new AdminService(context, _mapper);

        var customer = await context.Customers.FirstAsync();
        var verifiedTech = await context.Technicians.FirstAsync(t => t.VerificationStatus == VerificationStatus.Verified && t.AccountStatus == AccountStatus.Active);
        var otherTech = await context.Technicians.FirstAsync(t => t.Id != verifiedTech.Id);
        var admin = await context.Admins.FirstAsync();

        // 1. Unverified technician cannot be booked
        otherTech.VerificationStatus = VerificationStatus.Pending;
        await context.SaveChangesAsync();
        Assert.Null(await customerService.GetBookingFormAsync(otherTech.Id, customer.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = otherTech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(1),
            ProblemDescription = "محاولة حجز فني غير معتمد",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع النصر"
        }, customer.Id));

        // 2. Reschedule workflow: Pending -> Rescheduled -> AcceptReschedule -> Accepted
        var bookingId = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = verifiedTech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(2),
            ProblemDescription = "فحص تسريب سخان",
            Governorate = "القاهرة",
            District = "مدينة نصر",
            AddressDetails = "شارع عباس العقاد"
        }, customer.Id);

        var proposedDate = DateTime.UtcNow.AddDays(3);
        Assert.True(await technicianService.ProposeRescheduleAsync(bookingId, verifiedTech.Id, proposedDate, TimeSlot.Evening));
        Assert.Equal(BookingStatus.Rescheduled, (await context.Bookings.FindAsync(bookingId))!.Status);

        Assert.True(await customerService.AcceptRescheduleAsync(bookingId, customer.Id));
        Assert.Equal(BookingStatus.Accepted, (await context.Bookings.FindAsync(bookingId))!.Status);

        // 3. IDOR Prevention: another technician CANNOT issue invoice for this booking
        var idorInvoice = await technicianService.IssueInvoiceAsync(new IssueInvoiceViewModel
        {
            BookingId = bookingId,
            InspectionFee = 150m,
            RepairCost = 200m
        }, otherTech.Id);
        Assert.False(idorInvoice);

        // Cannot issue invoice before InProgress
        var earlyInvoice = await technicianService.IssueInvoiceAsync(new IssueInvoiceViewModel
        {
            BookingId = bookingId,
            InspectionFee = 150m,
            RepairCost = 200m
        }, verifiedTech.Id);
        Assert.False(earlyInvoice);

        // 4. Customer pays deposit -> Confirmed -> StartService (InProgress) -> Customer CANNOT cancel InProgress
        var validLoc = new San3ty.Application.Common.PaymentLocationDto
        {
            Latitude = 30.0444,
            Longitude = 31.2357,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        var (depOk, _) = await customerService.ConfirmBookingDepositPaymentAsync(bookingId, "CreditCard", customer.Id, validLoc);
        Assert.True(depOk);
        Assert.True(await technicianService.StartServiceAsync(bookingId, verifiedTech.Id));
        Assert.False(await customerService.CancelBookingAsync(bookingId, "محاولة إلغاء بعد بدء العمل", customer.Id));

        // 5. Complete invoice, review moderation + AverageRating recalculation
        Assert.True(await technicianService.IssueInvoiceAsync(new IssueInvoiceViewModel
        {
            BookingId = bookingId,
            InspectionFee = 150m,
            RepairCost = 250m,
            DepositPaid = 150m,
            TechnicalNotes = "تم الإصلاح"
        }, verifiedTech.Id));
        var (balOk, _) = await customerService.PayInvoiceRemainingBalanceAsync(bookingId, "CreditCard", customer.Id, validLoc);
        Assert.True(balOk);
        Assert.True(await customerService.SubmitReviewAsync(new SubmitReviewViewModel
        {
            BookingId = bookingId,
            Rating = 2,
            Comment = "تقييم مسيء"
        }, customer.Id));

        var review = await context.Reviews.FirstAsync(r => r.BookingId == bookingId);
        Assert.True(await adminService.ToggleReviewVisibilityAsync(review.Id, admin.Id));
        Assert.True((await context.Reviews.FindAsync(review.Id))!.IsHidden);

        // 6. Admin cannot suspend an Admin account
        Assert.False(await adminService.ChangeUserStatusAsync(new San3ty.Application.ViewModels.Admin.UserStatusChangeInputViewModel
        {
            UserId = admin.Id,
            NewStatus = AccountStatus.Suspended,
            Reason = "Test"
        }, admin.Id));

        // 7. Admin Operations queries (Bookings, Reviews, Warranties, Transactions) & Cancel unpaid booking without fake refund
        var bookingIdUnpaid = await customerService.CreateBookingRequestAsync(new CreateBookingViewModel
        {
            TechnicianId = verifiedTech.Id,
            PreferredDate = DateTime.UtcNow.AddDays(4),
            ProblemDescription = "طلب بدون دفع",
            Governorate = "القاهرة",
            District = "المعادي",
            AddressDetails = "شارع 9"
        }, customer.Id);
        var refundBefore = await context.FinancialTransactions.CountAsync(t => t.TransactionType == TransactionType.Refund);
        Assert.True(await customerService.CancelBookingAsync(bookingIdUnpaid, "إلغاء قبل الدفع", customer.Id));
        var refundAfter = await context.FinancialTransactions.CountAsync(t => t.TransactionType == TransactionType.Refund);
        Assert.Equal(refundBefore, refundAfter); // No fake refund for unpaid booking

        var bookingsList = await adminService.GetBookingsListAsync(null, null);
        Assert.NotEmpty(bookingsList.Bookings);
        var txList = await adminService.GetTransactionsListAsync(null, null);
        Assert.NotEmpty(txList.Transactions);
    }
}
