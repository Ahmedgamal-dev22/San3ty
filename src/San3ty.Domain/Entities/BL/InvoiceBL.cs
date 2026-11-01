using San3ty.Domain.Entities.Models;

namespace San3ty.Domain.Entities.BL;

public static class InvoiceBL
{
    public static void Recalculate(Invoice invoice)
    {
        invoice.TotalAmount = invoice.Items.Sum(i => i.Amount);
        invoice.CommissionAmount = Math.Round(invoice.TotalAmount * invoice.CommissionRate, 2);
        invoice.NetToTechnician = invoice.TotalAmount - invoice.CommissionAmount;
        invoice.RemainingAmount = Math.Max(0, invoice.TotalAmount - invoice.DepositPaid - invoice.ExtraCostPaid);
    }

    public static decimal CalculateCommission(decimal totalAmount, decimal commissionRate = 0.15m)
    {
        return Math.Round(totalAmount * commissionRate, 2);
    }

    public static decimal CalculateNetToTechnician(decimal totalAmount, decimal commissionAmount)
    {
        return totalAmount - commissionAmount;
    }

    public static decimal CalculateRemainingAmount(decimal totalAmount, decimal depositPaid, decimal extraCostPaid)
    {
        return Math.Max(0, totalAmount - depositPaid - extraCostPaid);
    }
}
