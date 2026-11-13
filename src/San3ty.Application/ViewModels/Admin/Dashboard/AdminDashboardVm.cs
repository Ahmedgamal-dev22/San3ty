using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int PendingTechniciansCount { get; set; }
    public int ActiveComplaintsCount { get; set; }
    public int PendingWithdrawalsCount { get; set; }
    public int ActiveTechniciansCount { get; set; }
    public int TotalCompletedBookingsCount { get; set; }
    public decimal TotalPlatformCommissions { get; set; }

    public List<CriticalActionViewModel> CriticalActions { get; set; } = [];
    public List<AuditItemViewModel> RecentAuditFeed { get; set; } = [];
    public List<AdminBookingFeedItemViewModel> RecentBookings { get; set; } = [];
}

public class AdminBookingFeedItemViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime? ScheduledDateTime { get; set; }
    public BookingStatus Status { get; set; }
    public decimal DepositAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CriticalActionViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty; // "Technician" | "Complaint" | "Withdrawal"
    public string Severity { get; set; } = "Normal"; // "Normal" | "High" | "Urgent"
    public string ActionUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AuditItemViewModel
{
    public string Icon { get; set; } = "info";
    public string ActionTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string BadgeColor { get; set; } = "blue";
}

