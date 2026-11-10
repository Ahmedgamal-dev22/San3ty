using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminTechnicianService
{
    Task<AdminTechnicianListVm> GetTechniciansListAsync(VerificationStatus? status);
    Task<TechnicianVerificationDetailsVm?> GetTechnicianDetailsAsync(int technicianId);
    Task<bool> VerifyTechnicianAsync(VerifyTechnicianInputVm input, int adminId);
}

