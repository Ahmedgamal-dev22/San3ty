using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Customer;

// =============================================================================
// Invoicing & Extra Cost ViewModels
// =============================================================================
public class CustomerInvoiceViewModel
{
    public int InvoiceId { get; set; }
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public InvoicePaymentStatus PaymentStatus { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositPaid { get; set; }
    public decimal ExtraCostPaid { get; set; }
    public decimal RemainingBalance { get; set; }
    public List<CustomerInvoiceItemViewModel> Items { get; set; } = [];
    public bool IsWarrantyEligible { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class CustomerInvoiceItemViewModel
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public ItemType ItemType { get; set; }
}

public class ReviewExtraCostViewModel
{
    public int ExtraCostId { get; set; }
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public ExtraCostStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
}

// =============================================================================
// Support, Warranty & Complaint ViewModels
// =============================================================================
public class SubmitReviewViewModel
{
    [Required]
    public int BookingId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;

    [Required(ErrorMessage = "يرجى تحديد التقييم بالنجوم")]
    [Range(1, 5, ErrorMessage = "التقييم يجب أن يكون بين 1 و 5 نجوم")]
    public int Rating { get; set; } = 5;

    public string? Comment { get; set; }
}

public class SubmitWarrantyClaimViewModel
{
    [Required]
    public int InvoiceItemId { get; set; }
    public int BookingId { get; set; }
    public string ItemDescription { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public int RemainingDaysOfWarranty { get; set; } = 7;

    [Required(ErrorMessage = "يرجى وصف المشكلة التي تكررت خلال فترة الضمان")]
    public string Description { get; set; } = string.Empty;

    public string? PhotoProofUrl { get; set; }
}

public class SubmitComplaintViewModel
{
    [Required]
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;

    [Required(ErrorMessage = "يرجى تحديد نوع الشكوى")]
    public string ComplaintType { get; set; } = "تأخير غير مبرر";

    [Required(ErrorMessage = "تفاصيل الشكوى مطلوبة")]
    public string Details { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم هاتف المتابعة مطلوب")]
    public string ContactPhone { get; set; } = string.Empty;

    public string? AttachmentUrls { get; set; }
}

// =============================================================================
// Profile & Address ViewModels
// =============================================================================
public class CustomerProfileViewModel
{
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "الاسم بالكامل مطلوب")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
    [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "المحافظة الرئيسية مطلوبة")]
    public string Governorate { get; set; } = "القاهرة";

    [Required(ErrorMessage = "المنطقة / الحي مطلوب")]
    public string District { get; set; } = "مدينة نصر";

    public string AddressDetails { get; set; } = string.Empty;

    public List<CustomerAddressViewModel> SavedAddresses { get; set; } = [];
}

public class CustomerAddressViewModel
{
    [Required(ErrorMessage = "تسمية العنوان مطلوبة")]
    public string Title { get; set; } = "المنزل";

    [Required(ErrorMessage = "المحافظة مطلوبة")]
    public string Governorate { get; set; } = "القاهرة";

    [Required(ErrorMessage = "المنطقة مطلوبة")]
    public string District { get; set; } = "مدينة نصر";

    [Required(ErrorMessage = "تفاصيل العنوان مطلوبة")]
    public string StreetDetails { get; set; } = string.Empty;

    public bool IsDefault { get; set; }
}

// =============================================================================
// AI Assistant Diagnosis ViewModel
// =============================================================================
public class AiDiagnosisViewModel
{
    public string UploadedImageUrl { get; set; } = string.Empty;
    public string DetectedProblemTitle { get; set; } = string.Empty;
    public string ProblemDescription { get; set; } = string.Empty;
    public string RecommendedSpecialty { get; set; } = string.Empty;
    public int RecommendedServiceId { get; set; }
    public decimal EstimatedMinCost { get; set; }
    public decimal EstimatedMaxCost { get; set; }
    public List<string> SafetyTips { get; set; } = [];
}
