using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface ICalendarService
{
    Task<TechnicianCalendarVm> GetCalendarAsync(int technicianId);
    Task<bool> AddSlotAsync(int technicianId, AddSlotInputVm model);
    Task<bool> DeleteSlotAsync(int slotId, int technicianId);
}

