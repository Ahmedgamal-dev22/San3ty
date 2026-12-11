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
    public byte[] RowVersion { get; set; } = [];

    public ICollection<WithdrawalRequest> WithdrawalRequests { get; set; } = new List<WithdrawalRequest>();
    public ICollection<FinancialTransaction> Transactions { get; set; } = new List<FinancialTransaction>();

    public decimal GetReservedWithdrawalAmount()
    {
        return WithdrawalRequests
            .Where(w => w.Status == WithdrawalStatus.Pending
                     || w.Status == WithdrawalStatus.Approved
                     || w.Status == WithdrawalStatus.Processing)
            .Sum(w => w.Amount);
    }

    public decimal GetAvailableBalance()
    {
        return Math.Max(0m, Balance - GetReservedWithdrawalAmount());
    }

    public void Credit(decimal amount)
    {
        if (amount > 0)
        {
            Balance = Math.Round(Balance + amount, 2, MidpointRounding.AwayFromZero);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public bool Debit(decimal amount)
    {
        if (amount > 0 && Balance >= amount)
        {
            Balance = Math.Round(Balance - amount, 2, MidpointRounding.AwayFromZero);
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
    public string RequestReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PayoutMethod { get; set; } = "InstaPay";
    public string PayoutAccount { get; set; } = string.Empty;
    public WithdrawalStatus Status { get; set; } = WithdrawalStatus.Pending;
    public string? RejectionReason { get; set; }
    public string? PayoutReference { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public int? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? ProcessedByAdminId { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int? PaidByAdminId { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public bool CanTransitionTo(WithdrawalStatus targetStatus) => (Status, targetStatus) switch
    {
        (WithdrawalStatus.Pending, WithdrawalStatus.Approved) => true,
        (WithdrawalStatus.Pending, WithdrawalStatus.Rejected) => true,
        (WithdrawalStatus.Pending, WithdrawalStatus.Cancelled) => true,
        (WithdrawalStatus.Approved, WithdrawalStatus.Processing) => true,
        (WithdrawalStatus.Approved, WithdrawalStatus.Paid) => true,
        (WithdrawalStatus.Approved, WithdrawalStatus.Rejected) => true,
        (WithdrawalStatus.Processing, WithdrawalStatus.Paid) => true,
        (WithdrawalStatus.Processing, WithdrawalStatus.Rejected) => true,
        _ => false
    };

    public string GetMaskedPayoutAccount()
    {
        if (string.IsNullOrWhiteSpace(PayoutAccount))
            return "-";

        var trimmed = PayoutAccount.Trim();
        var atIdx = trimmed.IndexOf('@');
        if (atIdx > 0)
        {
            var prefix = trimmed[..atIdx];
            var domain = trimmed[atIdx..];
            var visible = prefix.Length >= 2 ? prefix[..2] : prefix[..1];
            return $"{visible}••••{domain}";
        }

        if (trimmed.Length >= 7)
        {
            return $"{trimmed[..3]}••••{trimmed[^4..]}";
        }

        return trimmed.Length > 2 ? $"{trimmed[..1]}•••{trimmed[^1..]}" : "•••";
    }
}

public class CommissionSetting
{
    public int Id { get; set; }
    public decimal Rate { get; set; } = 0.15m;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public int ChangedByAdminId { get; set; }
}
