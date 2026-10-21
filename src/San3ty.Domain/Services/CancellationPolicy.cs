using San3ty.Domain.Enums;

namespace San3ty.Domain.Services;

public record CancellationCalculation(
    decimal RefundAmount,
    decimal PenaltyAmount,
    decimal TechnicianShare,
    decimal PlatformShare,
    bool IsLateCancellation);

public static class CancellationPolicy
{
    public static CancellationCalculation Calculate(
        CancelledBy cancelledBy,
        decimal depositAmount,
        DateTime appointmentTime,
        DateTime cancellationTime)
    {
        var hoursRemaining = (appointmentTime - cancellationTime).TotalHours;
        var isLate = hoursRemaining < 24;

        if (cancelledBy == CancelledBy.Customer)
        {
            if (!isLate)
            {
                return new CancellationCalculation(
                    RefundAmount: depositAmount,
                    PenaltyAmount: 0m,
                    TechnicianShare: 0m,
                    PlatformShare: 0m,
                    IsLateCancellation: false);
            }

            var penalty = Math.Round(depositAmount * 0.50m, 2);
            var refund = depositAmount - penalty;
            var techShare = Math.Round(penalty * 0.50m, 2);
            var platformShare = penalty - techShare;

            return new CancellationCalculation(
                RefundAmount: refund,
                PenaltyAmount: penalty,
                TechnicianShare: techShare,
                PlatformShare: platformShare,
                IsLateCancellation: true);
        }
        else // Technician
        {
            return new CancellationCalculation(
                RefundAmount: depositAmount,
                PenaltyAmount: 0m,
                TechnicianShare: 0m,
                PlatformShare: 0m,
                IsLateCancellation: isLate);
        }
    }
}
