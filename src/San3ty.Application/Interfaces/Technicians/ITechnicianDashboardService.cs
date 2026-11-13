using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface ITechnicianDashboardService
{
    Task<TechnicianDashboardViewModel> GetDashboardAsync(int technicianId);
    Task<TechnicianAccountStatusViewModel> GetAccountStatusAsync(int technicianId);
}

