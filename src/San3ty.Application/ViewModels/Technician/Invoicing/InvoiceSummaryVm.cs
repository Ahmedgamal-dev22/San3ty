using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class InvoiceSummaryViewModel
{
    public int Id { get; set; }
    public decimal InspectionFee { get; set; }
    public decimal RepairCost { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositPaid { get; set; }
    public decimal ExtraCostPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetToTechnician { get; set; }
    public string? TechnicalNotes { get; set; }
    public InvoicePaymentStatus PaymentStatus { get; set; }
    public DateTime IssuedAt { get; set; }
    public List<InvoiceItemDetailViewModel> Items { get; set; } = [];
}
