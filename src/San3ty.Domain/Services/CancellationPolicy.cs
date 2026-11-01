using San3ty.Domain.Entities.BL;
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
        return BookingBL.CalculateCancellation(cancelledBy, depositAmount, appointmentTime, cancellationTime);
    }
}
