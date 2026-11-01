using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

public class Review
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class WarrantyRequest
{
    public int Id { get; set; }
    public int InvoiceItemId { get; set; }
    public InvoiceItem? InvoiceItem { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Description { get; set; } = string.Empty;
    public WarrantyStatus Status { get; set; } = WarrantyStatus.Pending;
    public string? DecisionNote { get; set; }
    public int? FollowUpBookingId { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
}

public class Complaint
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public string ComplaintType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string AttachmentUrls { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public ResolutionType? AdminResolution { get; set; }
    public Severity Severity { get; set; } = Severity.Normal;
    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;
    public string? AdminNotes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

public class Violation
{
    public int Id { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public ViolationType ViolationType { get; set; } = ViolationType.LateCancellation;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public class OtpVerification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Email { get; set; } = string.Empty;
    public OtpPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public int FailedAttempts { get; set; }
    public bool IsUsed { get; set; }
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string NotificationType { get; set; } = "General";
    public int? RelatedBookingId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
