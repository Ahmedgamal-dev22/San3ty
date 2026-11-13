using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Domain.Entities.Models;
using San3ty.Infrastructure.Data;

namespace San3ty.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of IInvoiceRepository.
/// Receives AppDbContext via constructor injection (PDF Section 3.2).
/// Implements Eager Loading with Include (PDF Section 3.4).
/// Replaces InvoiceBL and WalletBL responsibilities.
/// </summary>
public class InvoiceRepository(AppDbContext context) : IInvoiceRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modifications on Change Tracker - PDF 3.3)
    // =========================================================================
    public void Add(Invoice invoice) => context.Invoices.Add(invoice);
    public void Update(Invoice invoice) => context.Invoices.Update(invoice);
    public void Delete(Invoice invoice) => context.Invoices.Remove(invoice);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    public int Save() => context.SaveChanges();
    public async Task<int> SaveAsync() => await context.SaveChangesAsync();

    // =========================================================================
    // 3. Basic Queries & Loading (PDF 3.1, 3.4)
    // =========================================================================
    public Invoice? GetById(int id) => context.Invoices.Find(id);
    public async Task<Invoice?> GetByIdAsync(int id) => await context.Invoices.FindAsync(id);

    public Invoice? GetByIdWithLoading(int id) =>
        context.Invoices
            .Include(i => i.Items)
            .Include(i => i.Booking)
            .FirstOrDefault(i => i.Id == id);

    public async Task<Invoice?> GetByIdWithLoadingAsync(int id) =>
        await context.Invoices
            .Include(i => i.Items)
            .Include(i => i.Booking)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<Invoice?> GetByBookingIdWithLoadingAsync(int bookingId) =>
        await context.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.BookingId == bookingId);

    public async Task<Wallet?> GetWalletByUserIdAsync(int userId) =>
        await context.Wallets
            .Include(w => w.Transactions)
            .FirstOrDefaultAsync(w => w.TechnicianId == userId);

    // =========================================================================
    // 4. Domain Operations (Replaces InvoiceBL & WalletBL)
    // =========================================================================
    public void Recalculate(Invoice invoice)
    {
        invoice.TotalAmount = invoice.Items.Sum(i => i.Amount);
        invoice.CommissionAmount = Math.Round(invoice.TotalAmount * invoice.CommissionRate, 2);
        invoice.NetToTechnician = invoice.TotalAmount - invoice.CommissionAmount;
        invoice.RemainingAmount = Math.Max(0, invoice.TotalAmount - invoice.DepositPaid - invoice.ExtraCostPaid);
    }

    public decimal CalculateCommission(decimal totalAmount, decimal commissionRate = 0.15m)
    {
        return Math.Round(totalAmount * commissionRate, 2);
    }

    public decimal CalculateNetToTechnician(decimal totalAmount, decimal commissionAmount)
    {
        return totalAmount - commissionAmount;
    }

    public decimal CalculateRemainingAmount(decimal totalAmount, decimal depositPaid, decimal extraCostPaid)
    {
        return Math.Max(0, totalAmount - depositPaid - extraCostPaid);
    }

    public void CreditWallet(Wallet wallet, decimal amount)
    {
        if (amount > 0)
        {
            wallet.Balance += amount;
            wallet.UpdatedAt = DateTime.UtcNow;
        }
    }

    public bool DebitWallet(Wallet wallet, decimal amount)
    {
        if (amount > 0 && wallet.Balance >= amount)
        {
            wallet.Balance -= amount;
            wallet.UpdatedAt = DateTime.UtcNow;
            return true;
        }
        return false;
    }

    public bool CanWithdraw(Wallet wallet, decimal requestedAmount, decimal minimumWithdrawal = 100)
    {
        return requestedAmount >= minimumWithdrawal && wallet.Balance >= requestedAmount;
    }
}
