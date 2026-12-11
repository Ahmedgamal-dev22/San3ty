using AutoMapper;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Admin;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Repositories;

namespace San3ty.Infrastructure.Services;

/// <summary>
/// Infrastructure implementation of the Admin Module services.
/// Adheres strictly to Clean Architecture, ISP, Repository Pattern, and robust transaction safety.
/// </summary>
public class AdminService :
    IAdminDashboardService,
    IAdminTechnicianService,
    IAdminComplaintService,
    IAdminFinancialService,
    IAdminUserService,
    IAdminSettingsService,
    IAdminOperationsService
{
    private readonly AppDbContext context;
    private readonly IMapper mapper;
    private readonly ITechnicianRepository technicianRepository;
    private readonly IUserRepository userRepository;

    public AdminService(AppDbContext context, IMapper mapper)
        : this(context, mapper, null, null)
    {
    }

    public AdminService(
        AppDbContext context,
        IMapper mapper,
        ITechnicianRepository? technicianRepository = null,
        IUserRepository? userRepository = null)
    {
        this.context = context;
        this.mapper = mapper;
        this.technicianRepository = technicianRepository ?? new TechnicianRepository(context);
        this.userRepository = userRepository ?? new UserRepository(context);
    }
    // =========================================================================
    // 1. Dashboard Service
    // =========================================================================
    public async Task<AdminDashboardViewModel> GetDashboardDataAsync()
    {
        var vm = new AdminDashboardViewModel
        {
            PendingTechniciansCount = await context.Technicians.CountAsync(t => t.VerificationStatus == VerificationStatus.Pending),
            ActiveComplaintsCount = await context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderReview),
            PendingWithdrawalsCount = await context.WithdrawalRequests.CountAsync(w => w.Status == WithdrawalStatus.Pending),
            ActiveTechniciansCount = await context.Technicians.CountAsync(t => t.AccountStatus == AccountStatus.Active && t.VerificationStatus == VerificationStatus.Verified),
            TotalCompletedBookingsCount = await context.Bookings.CountAsync(b => b.Status == BookingStatus.Completed),
            TotalPlatformCommissions = await context.FinancialTransactions
                .Where(t => t.TransactionType == TransactionType.PlatformCommission)
                .SumAsync(t => (decimal?)t.Amount) ?? 0m
        };

        // Critical actions queue
        var pendingTechs = await context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Where(t => t.VerificationStatus == VerificationStatus.Pending)
            .OrderByDescending(t => t.CreatedAt)
            .Take(3)
            .ToListAsync();

        foreach (var t in pendingTechs)
        {
            vm.CriticalActions.Add(new CriticalActionViewModel
            {
                Id = $"TECH-{t.Id}",
                Title = $"طلب توثيق فني جديد: {t.FullName}",
                Description = $"تخصص {t.Service?.NameAr ?? "عام"} - {t.YearsOfExperience} سنوات خبرة",
                ActionType = "Technician",
                Severity = "Normal",
                ActionUrl = $"/Admin/Technicians?status=Pending",
                CreatedAt = t.CreatedAt
            });
        }

        var severeComplaints = await context.Complaints
            .AsNoTracking()
            .Where(c => (c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderReview) && c.Severity == Severity.Severe)
            .OrderByDescending(c => c.CreatedAt)
            .Take(3)
            .ToListAsync();

        foreach (var c in severeComplaints)
        {
            vm.CriticalActions.Add(new CriticalActionViewModel
            {
                Id = $"CMP-{c.Id}",
                Title = $"شكوى طارئة (عاجلة): {c.ComplaintType}",
                Description = c.Details.Length > 60 ? c.Details[..60] + "..." : c.Details,
                ActionType = "Complaint",
                Severity = "Urgent",
                ActionUrl = $"/Admin/Complaints?status=Open",
                CreatedAt = c.CreatedAt
            });
        }

        var pendingWithdrawals = await context.WithdrawalRequests
            .AsNoTracking()
            .Include(w => w.Wallet)
            .ThenInclude(wl => wl!.Technician)
            .Where(w => w.Status == WithdrawalStatus.Pending)
            .OrderByDescending(w => w.RequestedAt)
            .Take(3)
            .ToListAsync();

        foreach (var w in pendingWithdrawals)
        {
            vm.CriticalActions.Add(new CriticalActionViewModel
            {
                Id = $"WTH-{w.Id}",
                Title = $"طلب سحب أرباح: {w.Amount:N0} ج.م",
                Description = $"الفني: {w.Wallet?.Technician?.FullName ?? "غير معروف"}",
                ActionType = "Withdrawal",
                Severity = "High",
                ActionUrl = $"/Admin/Withdrawals?status=Pending",
                CreatedAt = w.RequestedAt
            });
        }

        // Recent Bookings across entire platform
        var recentBookings = await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Technician)
            .Include(b => b.Service)
            .OrderByDescending(b => b.CreatedAt)
            .Take(6)
            .ToListAsync();

        foreach (var b in recentBookings)
        {
            vm.RecentBookings.Add(new AdminBookingFeedItemViewModel
            {
                Id = b.Id,
                OrderNumber = b.OrderNumber,
                CustomerName = b.Customer?.FullName ?? "عميل",
                TechnicianName = b.Technician?.FullName ?? "فني",
                ServiceName = b.Service?.NameAr ?? "خدمة صيانة",
                ScheduledDateTime = b.ConfirmedDateTime ?? b.PreferredDate,
                Status = b.Status,
                DepositAmount = b.DepositAmount,
                CreatedAt = b.CreatedAt
            });
        }

        // Recent Audit Feed
        var recentTransactions = await context.FinancialTransactions
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .ToListAsync();

        foreach (var tx in recentTransactions)
        {
            vm.RecentAuditFeed.Add(new AuditItemViewModel
            {
                Icon = tx.TransactionType == TransactionType.PlatformCommission ? "account_balance" : "payments",
                ActionTitle = tx.Description,
                Description = $"قيمة المعاملة: {tx.Amount:N2} ج.م",
                PerformedBy = "النظام المالي",
                Timestamp = tx.CreatedAt,
                BadgeColor = tx.TransactionType == TransactionType.PlatformCommission ? "emerald" : "blue"
            });
        }

        return vm;
    }

    // =========================================================================
    // 2. Technician Verification Service (via ITechnicianRepository - PDF Section 3.1)
    // =========================================================================
    public async Task<AdminTechnicianListViewModel> GetTechniciansListAsync(
        VerificationStatus? status,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var (items, totalCount) = await technicianRepository.GetPagedWithLoadingAsync(
            status, searchTerm, sortBy, isAscending, pageNumber, pageSize);

        var vm = new AdminTechnicianListViewModel
        {
            SelectedStatus = status,
            SearchTerm = searchTerm,
            SortBy = sortBy,
            IsAscending = isAscending,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
            PendingCount = await technicianRepository.CountByStatusAsync(VerificationStatus.Pending),
            VerifiedCount = await technicianRepository.CountByStatusAsync(VerificationStatus.Verified),
            RejectedCount = await technicianRepository.CountByStatusAsync(VerificationStatus.Rejected),
            Technicians = mapper.Map<List<AdminTechnicianItemViewModel>>(items)
        };

        return vm;
    }

    public async Task<TechnicianVerificationDetailsViewModel?> GetTechnicianDetailsAsync(int technicianId)
    {
        var tech = await technicianRepository.GetByIdWithLoadingAsync(technicianId);
        if (tech == null) return null;

        return mapper.Map<TechnicianVerificationDetailsViewModel>(tech);
    }

    public async Task<bool> VerifyTechnicianAsync(VerifyTechnicianInputViewModel input, int adminId)
    {
        var tech = await technicianRepository.GetByIdWithLoadingAsync(input.TechnicianId);
        if (tech == null) return false;

        if (string.Equals(input.Decision, "Approve", StringComparison.OrdinalIgnoreCase))
        {
            tech.VerificationStatus = VerificationStatus.Verified;
            foreach (var doc in tech.Documents)
            {
                doc.ReviewStatus = DocReviewStatus.Accepted;
                doc.ReviewNote = input.ReviewNote;
            }
        }
        else
        {
            tech.VerificationStatus = VerificationStatus.Rejected;
            foreach (var doc in tech.Documents)
            {
                doc.ReviewStatus = DocReviewStatus.NeedsReupload;
                doc.ReviewNote = input.ReviewNote;
            }
        }

        await technicianRepository.SaveAsync();
        return true;
    }

    public async Task<bool> ReviewDocumentAsync(ReviewTechnicianDocumentInputViewModel input, int adminId)
    {
        var doc = await context.TechnicianDocuments
            .Include(d => d.Technician)
            .FirstOrDefaultAsync(d => d.Id == input.DocumentId && d.TechnicianId == input.TechnicianId);
        if (doc == null) return false;

        doc.ReviewStatus = input.ReviewStatus;
        doc.ReviewNote = string.IsNullOrWhiteSpace(input.ReviewNote) ? null : input.ReviewNote.Trim();

        if (doc.Technician != null && input.ReviewStatus == DocReviewStatus.NeedsReupload)
        {
            doc.Technician.VerificationStatus = VerificationStatus.Pending;
        }

        await context.SaveChangesAsync();
        return true;
    }

    // =========================================================================
    // 3. Complaint & Dispute Management Service
    // =========================================================================
    public async Task<AdminComplaintListViewModel> GetComplaintsListAsync(ComplaintStatus? status)
    {
        var vm = new AdminComplaintListViewModel
        {
            SelectedStatus = status,
            OpenCount = await context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Open),
            UnderReviewCount = await context.Complaints.CountAsync(c => c.Status == ComplaintStatus.UnderReview),
            ResolvedCount = await context.Complaints.CountAsync(c => c.Status == ComplaintStatus.Resolved)
        };

        var query = context.Complaints
            .AsNoTracking()
            .Include(c => c.Booking)
            .Include(c => c.Customer)
            .Include(c => c.Technician)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var list = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        vm.Complaints = mapper.Map<List<AdminComplaintItemViewModel>>(list);

        return vm;
    }

    public async Task<bool> ResolveComplaintAsync(ResolveComplaintInputViewModel input, int adminId)
    {
        var complaint = await context.Complaints.FirstOrDefaultAsync(c => c.Id == input.ComplaintId);
        if (complaint == null || complaint.Status == ComplaintStatus.Resolved) return false;

        complaint.Status = ComplaintStatus.Resolved;
        complaint.AdminResolution = input.ResolutionType;
        complaint.AdminNotes = input.AdminNotes;
        complaint.ResolvedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        if (input.SuspendTechnician && complaint.TechnicianId > 0)
        {
            await userRepository.UpdateUserStatusAsync(complaint.TechnicianId, AccountStatus.Suspended);
        }

        return true;
    }

    // =========================================================================
    // 4. Financial & Withdrawal Management Service
    // =========================================================================
    public async Task<AdminWithdrawalListViewModel> GetWithdrawalsListAsync(WithdrawalStatus? status)
    {
        var vm = new AdminWithdrawalListViewModel
        {
            SelectedStatus = status,
            PendingCount = await context.WithdrawalRequests.CountAsync(w => w.Status == WithdrawalStatus.Pending),
            ApprovedCount = await context.WithdrawalRequests.CountAsync(w => w.Status == WithdrawalStatus.Approved),
            RejectedCount = await context.WithdrawalRequests.CountAsync(w => w.Status == WithdrawalStatus.Rejected),
            FinancialSummary = await GetFinancialSummaryAsync()
        };

        var query = context.WithdrawalRequests
            .AsNoTracking()
            .Include(w => w.Wallet)
            .ThenInclude(wl => wl!.Technician)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(w => w.Status == status.Value);
        }

        var list = await query.OrderByDescending(w => w.RequestedAt).ToListAsync();
        vm.Withdrawals = mapper.Map<List<AdminWithdrawalItemViewModel>>(list);

        return vm;
    }

    public async Task<bool> ReviewWithdrawalAsync(ReviewWithdrawalInputViewModel input, int adminId)
    {
        var withdrawal = await context.WithdrawalRequests
            .Include(w => w.Wallet)
            .FirstOrDefaultAsync(w => w.Id == input.WithdrawalRequestId);

        if (withdrawal == null || withdrawal.Status != WithdrawalStatus.Pending) return false;

        if (string.Equals(input.Decision, "Approve", StringComparison.OrdinalIgnoreCase))
        {
            if (withdrawal.Wallet == null || withdrawal.Wallet.Balance < withdrawal.Amount)
            {
                return false; // رصيد المحفظة غير كافٍ للصرف
            }

            withdrawal.Status = WithdrawalStatus.Approved;
            withdrawal.ReviewedByAdminId = adminId;
            withdrawal.ReviewedAt = DateTime.UtcNow;

            withdrawal.Wallet.Debit(withdrawal.Amount);

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.Withdrawal,
                Amount = withdrawal.Amount,
                WalletId = withdrawal.WalletId,
                Description = $"صرف طلب سحب أرباح رقم #{withdrawal.Id} معتمد من الإدارة",
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            withdrawal.Status = WithdrawalStatus.Rejected;
            withdrawal.RejectionReason = input.RejectionReason ?? "تم رفض الطلب من قبل الإدارة";
            withdrawal.ReviewedByAdminId = adminId;
            withdrawal.ReviewedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<PlatformFinancialSummaryViewModel> GetFinancialSummaryAsync()
    {
        var latestCommission = await context.CommissionSettings
            .AsNoTracking()
            .OrderByDescending(c => c.EffectiveFrom)
            .FirstOrDefaultAsync();

        var totalCommissions = await context.FinancialTransactions
            .Where(t => t.TransactionType == TransactionType.PlatformCommission)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        var totalWithdrawals = await context.WithdrawalRequests
            .Where(w => w.Status == WithdrawalStatus.Approved)
            .SumAsync(w => (decimal?)w.Amount) ?? 0m;

        var completedInvoices = await context.Invoices
            .Where(i => i.PaymentStatus == InvoicePaymentStatus.Paid)
            .ToListAsync();

        return new PlatformFinancialSummaryViewModel
        {
            TotalPlatformCommissions = totalCommissions,
            CurrentCommissionRate = latestCommission?.Rate ?? 0.15m,
            TotalCompletedInvoicesCount = completedInvoices.Count,
            TotalInvoicesValue = completedInvoices.Sum(i => i.TotalAmount),
            TotalWithdrawalsApproved = totalWithdrawals
        };
    }

    // =========================================================================
    // 5. User & Suspension Management Service
    // =========================================================================
    public async Task<AdminUserListViewModel> GetUsersListAsync(
        string? search,
        string? role,
        AccountStatus? status,
        string? sortBy = null,
        bool isAscending = true)
    {
        var counts = await userRepository.GetUserCountsAsync();

        var users = await userRepository.GetAllWithLoadingAsync(
            role: role,
            status: status,
            searchTerm: search,
            sortBy: sortBy,
            isAscending: isAscending);

        return new AdminUserListViewModel
        {
            SearchQuery = search,
            SelectedRole = role,
            SelectedStatus = status,
            SortBy = sortBy,
            IsAscending = isAscending,
            TotalCount = counts.TotalCount,
            ActiveCount = counts.ActiveCount,
            SuspendedCount = counts.SuspendedCount,
            Users = mapper.Map<List<AdminUserItemViewModel>>(users)
        };
    }

    public async Task<bool> ChangeUserStatusAsync(UserStatusChangeInputViewModel input, int adminId)
    {
        if (input.UserId == adminId && input.NewStatus == AccountStatus.Suspended)
        {
            return false;
        }

        var targetUser = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == input.UserId);
        if (targetUser == null || (targetUser is Admin && input.NewStatus == AccountStatus.Suspended))
        {
            return false;
        }

        return await userRepository.UpdateUserStatusAsync(input.UserId, input.NewStatus);
    }

    // =========================================================================
    // 6. Settings & Service Catalog Service
    // =========================================================================
    public async Task<PlatformSettingsViewModel> GetPlatformSettingsAsync()
    {
        var latestCommission = await context.CommissionSettings
            .AsNoTracking()
            .OrderByDescending(c => c.EffectiveFrom)
            .FirstOrDefaultAsync();

        var services = await context.Services
            .AsNoTracking()
            .Include(s => s.Technicians)
            .OrderBy(s => s.Id)
            .ToListAsync();

        return new PlatformSettingsViewModel
        {
            CurrentCommissionRate = latestCommission?.Rate ?? 0.15m,
            CommissionEffectiveFrom = latestCommission?.EffectiveFrom ?? DateTime.UtcNow,
            Services = mapper.Map<List<AdminServiceItemViewModel>>(services)
        };
    }

    public async Task<bool> UpdateServiceFeeAsync(UpdateServiceFeeInputViewModel input)
    {
        var service = await context.Services.FirstOrDefaultAsync(s => s.Id == input.ServiceId);
        if (service == null) return false;

        service.InspectionFee = input.InspectionFee;
        service.IsActive = input.IsActive;

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CreateServiceAsync(CreateServiceInputViewModel input)
    {
        var exists = await context.Services.AnyAsync(s => s.NameAr == input.NameAr || s.NameEn == input.NameEn);
        if (exists) return false;

        context.Services.Add(new Service
        {
            NameAr = input.NameAr,
            NameEn = input.NameEn,
            IconName = input.IconName,
            InspectionFee = input.InspectionFee,
            IsActive = true
        });

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateCommissionRateAsync(UpdateCommissionInputViewModel input, int adminId)
    {
        var rate = input.NewCommissionPercentage / 100m;

        context.CommissionSettings.Add(new CommissionSetting
        {
            Rate = rate,
            EffectiveFrom = DateTime.UtcNow,
            ChangedByAdminId = adminId
        });

        await context.SaveChangesAsync();
        return true;
    }

    // =========================================================================
    // 7. Complete Operations Control (Bookings, Reviews, Warranties, Transactions)
    // =========================================================================
    public async Task<AdminBookingListViewModel> GetBookingsListAsync(BookingStatus? status, string? search, int pageNumber = 1, int pageSize = 15)
    {
        var totalCountAll = await context.Bookings.CountAsync();
        var activeCount = await context.Bookings.CountAsync(b =>
            b.Status == BookingStatus.Pending ||
            b.Status == BookingStatus.Accepted ||
            b.Status == BookingStatus.Rescheduled ||
            b.Status == BookingStatus.Confirmed ||
            b.Status == BookingStatus.InProgress);
        var completedCount = await context.Bookings.CountAsync(b => b.Status == BookingStatus.Completed);
        var cancelledCount = await context.Bookings.CountAsync(b => b.Status == BookingStatus.Cancelled || b.Status == BookingStatus.Rejected);

        var query = context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Technician)
            .Include(b => b.Service)
            .Include(b => b.Invoice)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(b =>
                b.OrderNumber.ToLower().Contains(term) ||
                (b.Customer != null && (b.Customer.FullName.ToLower().Contains(term) || b.Customer.PhoneNumber.Contains(term))) ||
                (b.Technician != null && b.Technician.FullName.ToLower().Contains(term)));
        }

        var filteredTotal = await query.CountAsync();
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 15;

        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new AdminBookingListItemViewModel
            {
                Id = b.Id,
                OrderNumber = b.OrderNumber,
                CustomerName = b.Customer != null ? b.Customer.FullName : "-",
                CustomerPhone = b.Customer != null ? b.Customer.PhoneNumber : "-",
                TechnicianName = b.Technician != null ? b.Technician.FullName : "-",
                ServiceName = b.Service != null ? b.Service.NameAr : "-",
                Governorate = b.Governorate,
                District = b.District,
                Status = b.Status,
                DepositAmount = b.DepositAmount,
                InvoiceTotal = b.Invoice != null ? b.Invoice.TotalAmount : null,
                ScheduledDateTime = b.ConfirmedDateTime ?? b.PreferredDate,
                CreatedAt = b.CreatedAt
            })
            .ToListAsync();

        return new AdminBookingListViewModel
        {
            SelectedStatus = status,
            SearchQuery = search,
            TotalCount = filteredTotal,
            ActiveCount = activeCount,
            CompletedCount = completedCount,
            CancelledCount = cancelledCount,
            PageNumber = pageNumber,
            PageSize = pageSize,
            Bookings = items
        };
    }

    public async Task<AdminBookingDetailsViewModel?> GetBookingDetailsAsync(int bookingId)
    {
        var b = await context.Bookings
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Technician)
            .Include(x => x.Service)
            .Include(x => x.Invoice)
            .Include(x => x.Payments)
            .Include(x => x.Complaints)
            .Include(x => x.WarrantyRequests)
            .FirstOrDefaultAsync(x => x.Id == bookingId);

        if (b == null) return null;

        return new AdminBookingDetailsViewModel
        {
            Id = b.Id,
            OrderNumber = b.OrderNumber,
            Status = b.Status,
            CustomerName = b.Customer?.FullName ?? "-",
            CustomerPhone = b.Customer?.PhoneNumber ?? "-",
            CustomerEmail = b.Customer?.Email ?? "-",
            TechnicianId = b.TechnicianId,
            TechnicianName = b.Technician?.FullName ?? "-",
            TechnicianPhone = b.Technician?.PhoneNumber ?? "-",
            ServiceName = b.Service?.NameAr ?? "-",
            ProblemDescription = b.ProblemDescription,
            Governorate = b.Governorate,
            District = b.District,
            AddressDetails = b.AddressDetails,
            DepositAmount = b.DepositAmount,
            PreferredDate = b.PreferredDate,
            ConfirmedDateTime = b.ConfirmedDateTime,
            CreatedAt = b.CreatedAt,
            CompletedAt = b.CompletedAt,
            CancelledBy = b.CancelledBy,
            CancellationReason = b.CancellationReason,
            InvoiceTotalAmount = b.Invoice?.TotalAmount,
            InvoicePaymentStatus = b.Invoice?.PaymentStatus,
            Payments = b.Payments.OrderByDescending(p => p.CreatedAt).Select(p => new AdminBookingPaymentItemViewModel
            {
                Id = p.Id,
                PaymentType = p.PaymentType,
                Amount = p.Amount,
                Status = p.Status,
                GatewayReference = p.GatewayReference,
                CreatedAt = p.CreatedAt,
                PaidAt = p.PaidAt
            }).ToList(),
            ComplaintsCount = b.Complaints.Count,
            WarrantyRequestsCount = b.WarrantyRequests.Count
        };
    }

    public async Task<bool> AdminCancelBookingAsync(AdminCancelBookingInputViewModel input, int adminId)
    {
        var booking = await context.Bookings
            .Include(b => b.Payments)
            .Include(b => b.Technician)
                .ThenInclude(t => t!.AvailabilitySlots)
            .FirstOrDefaultAsync(b => b.Id == input.BookingId);

        if (booking == null || booking.Status == BookingStatus.Completed || booking.Status == BookingStatus.Cancelled)
        {
            return false;
        }

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledBy = CancelledBy.Admin;
        booking.CancellationReason = $"إلغاء إداري: {input.Reason.Trim()}";

        if (booking.Technician != null)
        {
            var slot = booking.Technician.AvailabilitySlots.FirstOrDefault(s => s.LockedByCustomerId == booking.CustomerId);
            if (slot != null)
            {
                slot.IsLocked = false;
                slot.LockedByCustomerId = null;
                slot.LockExpiresAt = null;
            }
        }

        var depositPayment = booking.Payments.FirstOrDefault(p => p.PaymentType == PaymentType.Deposit && p.Status == PaymentStatus.Succeeded);
        if (depositPayment != null)
        {
            context.Refunds.Add(new Refund
            {
                PaymentId = depositPayment.Id,
                Amount = depositPayment.Amount,
                Reason = RefundReason.TechnicianCancel,
                Status = RefundStatus.Completed,
                ProcessedAt = DateTime.UtcNow,
                GatewayReference = $"REF-ADM-{Random.Shared.Next(100000, 999999)}"
            });

            context.FinancialTransactions.Add(new FinancialTransaction
            {
                TransactionType = TransactionType.Refund,
                Amount = depositPayment.Amount,
                BookingId = booking.Id,
                PaymentId = depositPayment.Id,
                Description = $"استرداد إداري لعربون الحجز #{booking.OrderNumber} بواسطة الإدارة: {input.Reason.Trim()}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<AdminReviewListViewModel> GetReviewsListAsync(bool? isHidden, string? search)
    {
        var total = await context.Reviews.CountAsync();
        var hidden = await context.Reviews.CountAsync(r => r.IsHidden);
        var visible = total - hidden;

        var query = context.Reviews
            .AsNoTracking()
            .Include(r => r.Booking)
            .Include(r => r.Customer)
            .Include(r => r.Technician)
            .AsQueryable();

        if (isHidden.HasValue)
        {
            query = query.Where(r => r.IsHidden == isHidden.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(r =>
                (r.Comment != null && r.Comment.ToLower().Contains(term)) ||
                (r.Customer != null && r.Customer.FullName.ToLower().Contains(term)) ||
                (r.Technician != null && r.Technician.FullName.ToLower().Contains(term)) ||
                (r.Booking != null && r.Booking.OrderNumber.ToLower().Contains(term)));
        }

        var list = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new AdminReviewItemViewModel
            {
                Id = r.Id,
                BookingId = r.BookingId,
                OrderNumber = r.Booking != null ? r.Booking.OrderNumber : "-",
                CustomerName = r.Customer != null ? r.Customer.FullName : "-",
                TechnicianId = r.TechnicianId,
                TechnicianName = r.Technician != null ? r.Technician.FullName : "-",
                Rating = r.Rating,
                Comment = r.Comment,
                IsHidden = r.IsHidden,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return new AdminReviewListViewModel
        {
            IsHiddenFilter = isHidden,
            SearchQuery = search,
            TotalCount = total,
            VisibleCount = visible,
            HiddenCount = hidden,
            Reviews = list
        };
    }

    public async Task<bool> ToggleReviewVisibilityAsync(int reviewId, int adminId)
    {
        var review = await context.Reviews
            .Include(r => r.Technician)
                .ThenInclude(t => t!.Reviews)
            .FirstOrDefaultAsync(r => r.Id == reviewId);

        if (review == null) return false;

        review.IsHidden = !review.IsHidden;

        if (review.Technician != null)
        {
            var visibleRatings = review.Technician.Reviews
                .Where(r => !r.IsHidden)
                .Select(r => r.Rating)
                .ToList();
            review.Technician.AverageRating = visibleRatings.Count > 0
                ? Math.Round((decimal)visibleRatings.Average(), 1)
                : 0m;
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<AdminWarrantyListViewModel> GetWarrantyClaimsListAsync(WarrantyStatus? status)
    {
        var pendingCount = await context.WarrantyRequests.CountAsync(w => w.Status == WarrantyStatus.Pending);
        var approvedCount = await context.WarrantyRequests.CountAsync(w => w.Status == WarrantyStatus.Approved);
        var completedCount = await context.WarrantyRequests.CountAsync(w => w.Status == WarrantyStatus.Completed);
        var rejectedCount = await context.WarrantyRequests.CountAsync(w => w.Status == WarrantyStatus.Rejected);

        var query = context.WarrantyRequests
            .AsNoTracking()
            .Include(w => w.Customer)
            .Include(w => w.InvoiceItem)
                .ThenInclude(ii => ii!.Invoice)
                    .ThenInclude(inv => inv!.Booking)
                        .ThenInclude(b => b!.Technician)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(w => w.Status == status.Value);
        }

        var claims = await query
            .OrderByDescending(w => w.RequestedAt)
            .Select(w => new AdminWarrantyItemViewModel
            {
                Id = w.Id,
                BookingId = w.InvoiceItem != null && w.InvoiceItem.Invoice != null ? w.InvoiceItem.Invoice.BookingId : 0,
                OrderNumber = w.InvoiceItem != null && w.InvoiceItem.Invoice != null && w.InvoiceItem.Invoice.Booking != null ? w.InvoiceItem.Invoice.Booking.OrderNumber : "-",
                CustomerName = w.Customer != null ? w.Customer.FullName : "-",
                CustomerPhone = w.Customer != null ? w.Customer.PhoneNumber : "-",
                TechnicianName = w.InvoiceItem != null && w.InvoiceItem.Invoice != null && w.InvoiceItem.Invoice.Booking != null && w.InvoiceItem.Invoice.Booking.Technician != null
                    ? w.InvoiceItem.Invoice.Booking.Technician.FullName
                    : "-",
                InvoiceItemDescription = w.InvoiceItem != null ? w.InvoiceItem.Description : "-",
                Description = w.Description,
                Status = w.Status,
                RequestedAt = w.RequestedAt
            })
            .ToListAsync();

        return new AdminWarrantyListViewModel
        {
            SelectedStatus = status,
            PendingCount = pendingCount,
            ApprovedCount = approvedCount,
            CompletedCount = completedCount,
            RejectedCount = rejectedCount,
            Claims = claims
        };
    }

    public async Task<bool> UpdateWarrantyStatusAsync(UpdateWarrantyStatusInputViewModel input, int adminId)
    {
        var claim = await context.WarrantyRequests.FirstOrDefaultAsync(w => w.Id == input.WarrantyRequestId);
        if (claim == null) return false;

        claim.Status = input.NewStatus;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<AdminTransactionListViewModel> GetTransactionsListAsync(TransactionType? type, string? search)
    {
        var totalDeposits = await context.FinancialTransactions
            .Where(t => t.TransactionType == TransactionType.DepositPayment || t.TransactionType == TransactionType.ExtraCostPayment || t.TransactionType == TransactionType.BalancePayment)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;
        var totalCommissions = await context.FinancialTransactions
            .Where(t => t.TransactionType == TransactionType.PlatformCommission)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;
        var totalRefunds = await context.FinancialTransactions
            .Where(t => t.TransactionType == TransactionType.Refund)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;
        var totalWithdrawals = await context.FinancialTransactions
            .Where(t => t.TransactionType == TransactionType.Withdrawal)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        var query = context.FinancialTransactions.AsNoTracking().AsQueryable();

        if (type.HasValue)
        {
            query = query.Where(t => t.TransactionType == type.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t => t.Description.ToLower().Contains(term));
        }

        var list = await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(100)
            .Select(t => new AdminTransactionItemViewModel
            {
                Id = t.Id,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                BookingId = t.BookingId,
                PaymentId = t.PaymentId,
                WalletId = t.WalletId,
                Description = t.Description,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return new AdminTransactionListViewModel
        {
            SelectedType = type,
            SearchQuery = search,
            TotalDeposits = totalDeposits,
            TotalCommissions = totalCommissions,
            TotalRefunds = totalRefunds,
            TotalWithdrawals = totalWithdrawals,
            Transactions = list
        };
    }
}

