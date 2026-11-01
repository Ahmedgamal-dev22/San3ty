using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.BL;

public static class TechnicianBL
{
    public static bool IsSuspensionRequired(int recentViolationsCount, int maxAllowed = 3) =>
        recentViolationsCount >= maxAllowed;

    public static decimal CalculateAverageRating(IEnumerable<int> ratings)
    {
        var list = ratings.ToList();
        return list.Count == 0 ? 0m : Math.Round((decimal)list.Average(), 2);
    }

    public static bool IsEligibleForBooking(Technician technician) =>
        technician.AccountStatus == AccountStatus.Active &&
        technician.VerificationStatus == VerificationStatus.Verified;
}
