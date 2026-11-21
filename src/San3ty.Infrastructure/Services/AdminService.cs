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
    IAdminSettingsService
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
        if (complaint == null) return false;

        complaint.Status = ComplaintStatus.Resolved;
        complaint.AdminResolution = input.ResolutionType;
        complaint.AdminNotes = input.AdminNotes;
        complaint.ResolvedAt = DateTime.UtcNow;

        if (input.SuspendTechnician && complaint.TechnicianId > 0)
        {
            var tech = await context.Technicians.FirstOrDefaultAsync(t => t.Id == complaint.TechnicianId);
            if (tech != null)
            {
                tech.AccountStatus = AccountStatus.Suspended;
            }
        }

        await context.SaveChangesAsync();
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

        if (withdrawal == null) return false;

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
}

