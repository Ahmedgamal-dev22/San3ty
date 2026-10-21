using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class TechnicianDashboardVm
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public decimal AverageRating { get; set; }
    public decimal WalletBalance { get; set; }
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public int ActiveViolationsCount { get; set; }

    public List<BookingItemVm> IncomingBookings { get; set; } = [];
    public List<BookingItemVm> ActiveBookings { get; set; } = [];
    public List<BookingItemVm> RecentCompleted { get; set; } = [];
}
