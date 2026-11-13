using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminWithdrawalListViewModel
{
    public WithdrawalStatus? SelectedStatus { get; set; }
    public List<AdminWithdrawalItemViewModel> Withdrawals { get; set; } = [];
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public PlatformFinancialSummaryViewModel FinancialSummary { get; set; } = new();
}

public class AdminWithdrawalItemViewModel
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

public class PlatformFinancialSummaryViewModel
{
    public decimal TotalPlatformCommissions { get; set; }
    public decimal CurrentCommissionRate { get; set; }
    public int TotalCompletedInvoicesCount { get; set; }
    public decimal TotalInvoicesValue { get; set; }
    public decimal TotalWithdrawalsApproved { get; set; }
}

public class ReviewWithdrawalInputViewModel
{
    [Required]
    public int WithdrawalRequestId { get; set; }

    [Required]
    public string Decision { get; set; } = "Approve"; // "Approve" | "Reject"

    public string? RejectionReason { get; set; }
}

