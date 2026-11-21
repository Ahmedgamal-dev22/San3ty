using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.Models;

public class Booking
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public string ProblemDescription { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string AddressDetails { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PreferredDate { get; set; }
    public TimeSlot PreferredTimeSlot { get; set; } = TimeSlot.Morning;
    public DateTime? ConfirmedDateTime { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public decimal DepositAmount { get; set; }
    public CancelledBy? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Invoice? Invoice { get; set; }
    public Review? Review { get; set; }
    public ICollection<BookingMedia> Media { get; set; } = new List<BookingMedia>();
    public ICollection<ExtraCostRequest> ExtraCostRequests { get; set; } = new List<ExtraCostRequest>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
    public ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();

    public bool CanTransitionTo(BookingStatus next) => (Status, next) switch
    {
        (BookingStatus.Pending, BookingStatus.Accepted) => true,
        (BookingStatus.Pending, BookingStatus.Rejected) => true,
        (BookingStatus.Pending, BookingStatus.Rescheduled) => true,
        (BookingStatus.Accepted, BookingStatus.Confirmed) => true,
        (BookingStatus.Accepted, BookingStatus.InProgress) => true,
        (BookingStatus.Rescheduled, BookingStatus.Confirmed) => true,
        (BookingStatus.Confirmed, BookingStatus.InProgress) => true,
        (BookingStatus.InProgress, BookingStatus.Completed) => true,
        (_, BookingStatus.Cancelled) => Status != BookingStatus.Completed && Status != BookingStatus.Cancelled,
        _ => false
    };

    public bool IsWarrantyActive(DateTime now) =>
        Status == BookingStatus.Completed &&
        CompletedAt.HasValue &&
        now <= CompletedAt.Value.AddDays(7);
}

public class BookingMedia
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public MediaType MediaType { get; set; } = MediaType.Image;
    public int? AiSuggestedServiceId { get; set; }
}

public class ExtraCostRequest
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? ImageUrl { get; set; }
    public ExtraCostStatus Status { get; set; } = ExtraCostStatus.Pending;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}

public class Invoice
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }
    public decimal InspectionFee { get; set; }
    public decimal RepairCost { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositPaid { get; set; }
    public decimal ExtraCostPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    public decimal CommissionRate { get; set; } = 0.15m;
    public decimal CommissionAmount { get; set; }
    public decimal NetToTechnician { get; set; }
    public string? TechnicalNotes { get; set; }
    public InvoicePaymentStatus PaymentStatus { get; set; } = InvoicePaymentStatus.Unpaid;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public void Recalculate()
    {
        TotalAmount = Items.Sum(i => i.Amount);
        CommissionAmount = Math.Round(TotalAmount * CommissionRate, 2);
        NetToTechnician = TotalAmount - CommissionAmount;
        RemainingAmount = Math.Max(0, TotalAmount - DepositPaid - ExtraCostPaid);
    }
}

public class InvoiceItem
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public ItemType ItemType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
}
