using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class WithdrawalRequestViewModel
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public WithdrawalStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime RequestedAt { get; set; }
}
