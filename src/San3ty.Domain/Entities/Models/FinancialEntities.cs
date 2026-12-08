using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

public class Payment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public int? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public int? ExtraCostRequestId { get; set; }
    public ExtraCostRequest? ExtraCostRequest { get; set; }
    public PaymentType PaymentType { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? GatewayReference { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }

    // Geolocation Audit & Verification Fields
    public double? ClientLatitude { get; set; }
    public double? ClientLongitude { get; set; }
    public double? LocationAccuracy { get; set; }
    public DateTime? LocationTimestamp { get; set; }
    public bool IsLocationVerified { get; set; } = false;
    public double? DistanceFromServiceKm { get; set; }

    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}

public class Refund
{
    public int Id { get; set; }
    public int PaymentId { get; set; }
    public Payment? Payment { get; set; }
    public decimal Amount { get; set; }
    public RefundReason Reason { get; set; }
    public RefundStatus Status { get; set; } = RefundStatus.Pending;
    public string? GatewayReference { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

public class Wallet
{
    public int Id { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public decimal Balance { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WithdrawalRequest> WithdrawalRequests { get; set; } = new List<WithdrawalRequest>();
    public ICollection<FinancialTransaction> Transactions { get; set; } = new List<FinancialTransaction>();

    public void Credit(decimal amount)
    {
        if (amount > 0)
        {
            Balance += amount;
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public bool Debit(decimal amount)
    {
        if (amount > 0 && Balance >= amount)
        {
            Balance -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }
        return false;
    }
}

public class FinancialTransaction
{
    public int Id { get; set; }
    public TransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public int? BookingId { get; set; }
    public int? PaymentId { get; set; }
    public int? WalletId { get; set; }
    public Wallet? Wallet { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class WithdrawalRequest
{
    public int Id { get; set; }
    public int WalletId { get; set; }
    public Wallet? Wallet { get; set; }
    public decimal Amount { get; set; }
    public WithdrawalStatus Status { get; set; } = WithdrawalStatus.Pending;
    public string? RejectionReason { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public int? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class CommissionSetting
{
    public int Id { get; set; }
    public decimal Rate { get; set; } = 0.15m;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public int ChangedByAdminId { get; set; }
}
