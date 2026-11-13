using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface ITechnicianProfileService
{
    Task<TechnicianProfileViewModel> GetProfileAsync(int technicianId);
    Task<bool> UpdateProfileAsync(TechnicianProfileViewModel model, int technicianId);
    Task<bool> AddServiceAreaAsync(int technicianId, string governorate, string district);
    Task<bool> DeleteServiceAreaAsync(int areaId, int technicianId);
}

