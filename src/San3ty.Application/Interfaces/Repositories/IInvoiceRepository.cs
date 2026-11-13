using San3ty.Domain.Entities.Models;

namespace San3ty.Application.Interfaces.Repositories;

/// <summary>
/// Repository interface for Invoice and Financial data operations.
/// Follows the Repository Pattern defined in the technical reference (Sections 3.1, 3.3, 3.4).
/// Replaces InvoiceBL & WalletBL responsibilities.
/// </summary>
public interface IInvoiceRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modification on Change Tracker - PDF 3.3)
    // =========================================================================
    void Add(Invoice invoice);
    void Update(Invoice invoice);
    void Delete(Invoice invoice);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    int Save();
    Task<int> SaveAsync();

    // =========================================================================
    // 3. Basic Queries & Loading (PDF 3.1, 3.4)
    // =========================================================================
    Invoice? GetById(int id);
    Task<Invoice?> GetByIdAsync(int id);
    Invoice? GetByIdWithLoading(int id);
    Task<Invoice?> GetByIdWithLoadingAsync(int id);
    Task<Invoice?> GetByBookingIdWithLoadingAsync(int bookingId);
    Task<Wallet?> GetWalletByUserIdAsync(int userId);

    // =========================================================================
    // 4. Domain Operations (Replaces InvoiceBL & WalletBL)
    // =========================================================================
    void Recalculate(Invoice invoice);
    decimal CalculateCommission(decimal totalAmount, decimal commissionRate = 0.15m);
    decimal CalculateNetToTechnician(decimal totalAmount, decimal commissionAmount);
    decimal CalculateRemainingAmount(decimal totalAmount, decimal depositPaid, decimal extraCostPaid);

    void CreditWallet(Wallet wallet, decimal amount);
    bool DebitWallet(Wallet wallet, decimal amount);
    bool CanWithdraw(Wallet wallet, decimal requestedAmount, decimal minimumWithdrawal = 100);
}
