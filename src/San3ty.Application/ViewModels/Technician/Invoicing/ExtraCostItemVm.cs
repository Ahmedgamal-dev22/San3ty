using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class ExtraCostItemViewModel
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? ImageUrl { get; set; }
    public ExtraCostStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}
