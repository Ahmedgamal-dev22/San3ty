using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class InvoiceItemInputViewModel
{
    public ItemType ItemType { get; set; } = ItemType.SparePart;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
