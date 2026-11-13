using San3ty.Application.ViewModels.Technician;
using San3ty.Domain.Entities.Models;

namespace San3ty.Application.Interfaces.Technicians;

public interface ITechnicianRegistrationService
{
    Task<int> CreateTechnicianAsync(CreateTechnicianViewModel model);
    Task<List<Service>> GetAllServicesAsync();
}

