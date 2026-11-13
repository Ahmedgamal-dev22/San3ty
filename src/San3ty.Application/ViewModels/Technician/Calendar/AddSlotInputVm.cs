using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class AddSlotInputViewModel
{
    [Required(ErrorMessage = "يرجى تحديد وقت البداية")]
    public DateTime StartTime { get; set; } = DateTime.UtcNow.Date.AddDays(1).AddHours(10);

    [Required(ErrorMessage = "يرجى تحديد وقت النهاية")]
    public DateTime EndTime { get; set; } = DateTime.UtcNow.Date.AddDays(1).AddHours(13);

    public SlotType SlotType { get; set; } = SlotType.Available;
    public string? Reason { get; set; }
}
