using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class TransactionViewModel
{
    public int Id { get; set; }
    public TransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
