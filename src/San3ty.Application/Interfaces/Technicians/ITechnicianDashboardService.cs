using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface ITechnicianDashboardService
{
    Task<TechnicianDashboardVm> GetDashboardAsync(int technicianId);
    Task<TechnicianAccountStatusVm> GetAccountStatusAsync(int technicianId);
}

