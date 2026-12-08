using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Customer;

public class CreateBookingViewModel
{
    [Required]
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public decimal InspectionDepositAmount { get; set; }

    [Required(ErrorMessage = "يرجى اختيار الموعد المناسب")]
    [Display(Name = "موعد الزيارة")]
    public DateTime PreferredDate { get; set; } = DateTime.UtcNow.AddDays(1);

    [Required(ErrorMessage = "وصف المشكلة مطلوب لمساعدة الفني")]
    [Display(Name = "وصف المشكلة")]
    public string ProblemDescription { get; set; } = string.Empty;

    [Required(ErrorMessage = "المحافظة مطلوبة")]
    public string Governorate { get; set; } = "القاهرة";

    [Required(ErrorMessage = "المنطقة / الحي مطلوب")]
    public string District { get; set; } = "مدينة نصر";

    [Required(ErrorMessage = "تفاصيل العنوان ورقم العمارة والشقة مطلوبة")]
    public string AddressDetails { get; set; } = string.Empty;

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public string? AttachmentUrl { get; set; }

    public List<DateTime> AvailableSlots { get; set; } = [];
}

public class BookingCheckoutViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime ScheduledDateTime { get; set; }
    public decimal DepositAmount { get; set; }
    public DateTime? LockExpiresAt { get; set; }
    public int SecondsRemaining { get; set; }
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public BookingStatus Status { get; set; }
}

public class BookingTrackingViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string TechnicianPhone { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime? ScheduledDateTime { get; set; }
    public string AddressDetails { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ProblemDescription { get; set; } = string.Empty;
    public decimal DepositPaid { get; set; }

    public bool HasPendingExtraCost { get; set; }
    public decimal? PendingExtraCostAmount { get; set; }
    public bool HasInvoiceIssued { get; set; }
    public decimal? InvoiceTotalAmount { get; set; }
    public bool CanCancel { get; set; }
}

public class CustomerBookingsListViewModel
{
    public BookingStatus? SelectedFilter { get; set; }
    public string? FilterGroup { get; set; }
    public string? SearchQuery { get; set; }
    public List<CustomerBookingItemViewModel> Bookings { get; set; } = [];
    public int ActiveCount { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledCount { get; set; }
}

public class CustomerBookingItemViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime? ScheduledDateTime { get; set; }
    public BookingStatus Status { get; set; }
    public decimal TotalPaid { get; set; }
    public bool HasInvoice { get; set; }
    public int? InvoiceId { get; set; }
    public bool CanRequestWarranty { get; set; }
    public bool CanReview { get; set; }
}

public class CustomerCancelBookingInputViewModel
{
    [Required]
    public int BookingId { get; set; }

    [Required(ErrorMessage = "يرجى كتابة سبب الإلغاء")]
    public string Reason { get; set; } = string.Empty;
}
