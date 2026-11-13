using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface IWalletService
{
    Task<TechnicianWalletViewModel> GetWalletAsync(int technicianId);
    Task<bool> RequestWithdrawalAsync(int technicianId, decimal amount);
}

