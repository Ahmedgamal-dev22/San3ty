using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminDashboardVm
{
    public int PendingTechniciansCount { get; set; }
    public int ActiveComplaintsCount { get; set; }
    public int PendingWithdrawalsCount { get; set; }
    public int ActiveTechniciansCount { get; set; }
    public int TotalCompletedBookingsCount { get; set; }
    public decimal TotalPlatformCommissions { get; set; }

    public List<CriticalActionVm> CriticalActions { get; set; } = [];
    public List<AuditItemVm> RecentAuditFeed { get; set; } = [];
}

public class CriticalActionVm
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty; // "Technician" | "Complaint" | "Withdrawal"
    public string Severity { get; set; } = "Normal"; // "Normal" | "High" | "Urgent"
    public string ActionUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AuditItemVm
{
    public string Icon { get; set; } = "info";
    public string ActionTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string BadgeColor { get; set; } = "blue";
}

