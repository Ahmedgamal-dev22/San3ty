using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminDashboardService
{
    Task<AdminDashboardViewModel> GetDashboardDataAsync();
}

