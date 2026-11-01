using San3ty.Domain.Entities.Models;

namespace San3ty.Application.Interfaces.Technicians;

public interface ITechnicianMockService
{
    Task<List<Technician>> GetAllMockTechniciansAsync();
}

