namespace San3ty.Application.ViewModels.Technician;

public class TechnicianCalendarVm
{
    public int TechnicianId { get; set; }
    public List<AvailabilitySlotVm> Slots { get; set; } = [];
    public AddSlotInputVm NewSlot { get; set; } = new();
}
