using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Technician;

public class TechnicianWalletViewModel
{
    public decimal Balance { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal PendingWithdrawals { get; set; }
    public List<TransactionViewModel> Transactions { get; set; } = [];
    public List<WithdrawalRequestViewModel> Withdrawals { get; set; } = [];

    [Range(100, 100000, ErrorMessage = "الحد الأدنى للسحب هو 100 ج.م")]
    public decimal NewWithdrawalAmount { get; set; } = 500;
}
