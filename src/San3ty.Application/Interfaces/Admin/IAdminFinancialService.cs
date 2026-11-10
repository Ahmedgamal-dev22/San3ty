using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminFinancialService
{
    Task<AdminWithdrawalListVm> GetWithdrawalsListAsync(WithdrawalStatus? status);
    Task<bool> ReviewWithdrawalAsync(ReviewWithdrawalInputVm input, int adminId);
    Task<PlatformFinancialSummaryVm> GetFinancialSummaryAsync();
}

