using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Domain.Services;

namespace San3ty.Domain.Entities.BL;

public static class BookingBL
{
    public static bool CanTransitionTo(Booking booking, BookingStatus next) => (booking.Status, next) switch
    {
        (BookingStatus.Pending, BookingStatus.Accepted) => true,
        (BookingStatus.Pending, BookingStatus.Rejected) => true,
        (BookingStatus.Pending, BookingStatus.Rescheduled) => true,
        (BookingStatus.Accepted, BookingStatus.Confirmed) => true,
        (BookingStatus.Rescheduled, BookingStatus.Confirmed) => true,
        (BookingStatus.Confirmed, BookingStatus.InProgress) => true,
        (BookingStatus.InProgress, BookingStatus.Completed) => true,
        (_, BookingStatus.Cancelled) => booking.Status != BookingStatus.Completed && booking.Status != BookingStatus.Cancelled,
        _ => false
    };

    public static bool IsWarrantyActive(Booking booking, DateTime now) =>
        booking.Status == BookingStatus.Completed &&
        booking.CompletedAt.HasValue &&
        now <= booking.CompletedAt.Value.AddDays(7);

    public static CancellationCalculation CalculateCancellation(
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
