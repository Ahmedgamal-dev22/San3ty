using San3ty.Domain.Entities.BL;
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

    public bool CanTransitionTo(BookingStatus next) => BookingBL.CanTransitionTo(this, next);
    public bool IsWarrantyActive(DateTime now) => BookingBL.IsWarrantyActive(this, now);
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

    public void Recalculate() => InvoiceBL.Recalculate(this);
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
