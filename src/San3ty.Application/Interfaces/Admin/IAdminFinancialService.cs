using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminFinancialService
{
    Task<AdminWithdrawalListViewModel> GetWithdrawalsListAsync(WithdrawalStatus? status);
    Task<bool> ReviewWithdrawalAsync(ReviewWithdrawalInputViewModel input, int adminId);
    Task<PlatformFinancialSummaryViewModel> GetFinancialSummaryAsync();
}

