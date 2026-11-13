namespace San3ty.Application.ViewModels.Technician;

public class TechnicianCalendarViewModel
{
    public int TechnicianId { get; set; }
    public List<AvailabilitySlotViewModel> Slots { get; set; } = [];
    public AddSlotInputViewModel NewSlot { get; set; } = new();
}
