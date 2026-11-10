using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminWithdrawalListVm
{
    public WithdrawalStatus? SelectedStatus { get; set; }
    public List<AdminWithdrawalItemVm> Withdrawals { get; set; } = [];
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public PlatformFinancialSummaryVm FinancialSummary { get; set; } = new();
}

public class AdminWithdrawalItemVm
{
    public int Id { get; set; }
    public int WalletId { get; set; }
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string TechnicianPhone { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal CurrentWalletBalance { get; set; }
    public WithdrawalStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class PlatformFinancialSummaryVm
{
    public decimal TotalPlatformCommissions { get; set; }
    public decimal CurrentCommissionRate { get; set; }
    public int TotalCompletedInvoicesCount { get; set; }
    public decimal TotalInvoicesValue { get; set; }
    public decimal TotalWithdrawalsApproved { get; set; }
}

public class ReviewWithdrawalInputVm
{
    [Required]
    public int WithdrawalRequestId { get; set; }

    [Required]
    public string Decision { get; set; } = "Approve"; // "Approve" | "Reject"

    public string? RejectionReason { get; set; }
}

