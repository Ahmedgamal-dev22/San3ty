using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class InvoiceItemDetailViewModel
{
    public int Id { get; set; }
    public ItemType ItemType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
