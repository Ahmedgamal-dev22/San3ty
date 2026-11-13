using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class TechnicianDashboardViewModel
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public decimal AverageRating { get; set; }
    public decimal WalletBalance { get; set; }
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public int ActiveViolationsCount { get; set; }

    public List<BookingItemViewModel> IncomingBookings { get; set; } = [];
    public List<BookingItemViewModel> ActiveBookings { get; set; } = [];
    public List<BookingItemViewModel> RecentCompleted { get; set; } = [];
}
