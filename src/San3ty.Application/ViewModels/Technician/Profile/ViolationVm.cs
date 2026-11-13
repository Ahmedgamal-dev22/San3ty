using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class ViolationViewModel
{
    public int Id { get; set; }
    public ViolationType ViolationType { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
}
