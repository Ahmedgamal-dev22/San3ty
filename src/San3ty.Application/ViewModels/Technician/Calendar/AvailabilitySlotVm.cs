using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class AvailabilitySlotViewModel
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public SlotType SlotType { get; set; }
    public string? Reason { get; set; }
    public bool IsLocked { get; set; }
}
