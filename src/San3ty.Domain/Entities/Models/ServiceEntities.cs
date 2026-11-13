using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

public class Service
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Technician> Technicians { get; set; } = new List<Technician>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

public class ServiceArea
{
    public int Id { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;

    public bool Covers(string governorate, string district) =>
        Governorate.Equals(governorate, StringComparison.OrdinalIgnoreCase) &&
        District.Equals(district, StringComparison.OrdinalIgnoreCase);
}

public class AvailabilitySlot
{
    public int Id { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public SlotType SlotType { get; set; } = SlotType.Available;
    public string? Reason { get; set; }
    public bool IsLocked { get; set; }
    public int? LockedByCustomerId { get; set; }
    public DateTime? LockExpiresAt { get; set; }

    public bool IsLockExpired(DateTime now) =>
        IsLocked && LockExpiresAt.HasValue && now > LockExpiresAt.Value;

    public bool IsBookable() =>
        SlotType == SlotType.Available && (!IsLocked || IsLockExpired(DateTime.UtcNow));
}

public class TechnicianDocument
{
    public int Id { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DocReviewStatus ReviewStatus { get; set; } = DocReviewStatus.Pending;
    public string? ReviewNote { get; set; }
}
