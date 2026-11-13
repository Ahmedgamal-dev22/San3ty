using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

public abstract class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EmailVerifiedAt { get; set; }
    public string PreferredLanguage { get; set; } = "ar";

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<OtpVerification> OtpVerifications { get; set; } = new List<OtpVerification>();

    public bool IsActive() => AccountStatus == AccountStatus.Active;
}

public class Customer : User
{
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string AddressDetails { get; set; } = string.Empty;
    public DateTime? TermsAcceptedAt { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
}

public class Technician : User
{
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
    public int YearsOfExperience { get; set; }
    public string Bio { get; set; } = string.Empty;
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
    public decimal AverageRating { get; set; }

    public Wallet? Wallet { get; set; }
    public ICollection<TechnicianDocument> Documents { get; set; } = new List<TechnicianDocument>();
    public ICollection<ServiceArea> ServiceAreas { get; set; } = new List<ServiceArea>();
    public ICollection<AvailabilitySlot> AvailabilitySlots { get; set; } = new List<AvailabilitySlot>();
    public ICollection<Violation> Violations { get; set; } = new List<Violation>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    public bool IsEligibleForBooking() =>
        AccountStatus == AccountStatus.Active &&
        VerificationStatus == VerificationStatus.Verified;
}

public class Admin : User
{
    public DateTime? LastLoginAt { get; set; }
}
