using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class ReviewTechnicianDocumentInputViewModel
{
    [Required]
    public int DocumentId { get; set; }

    [Required]
    public int TechnicianId { get; set; }

    [Required]
    public DocReviewStatus ReviewStatus { get; set; }

    [StringLength(300)]
    public string? ReviewNote { get; set; }
}

public class AdminBookingListViewModel
{
    public BookingStatus? SelectedStatus { get; set; }
    public string? SearchQuery { get; set; }
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public List<AdminBookingListItemViewModel> Bookings { get; set; } = [];
}

public class AdminBookingListItemViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal? InvoiceTotal { get; set; }
    public DateTime? ScheduledDateTime { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminBookingDetailsViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string TechnicianPhone { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ProblemDescription { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string AddressDetails { get; set; } = string.Empty;
    public decimal DepositAmount { get; set; }
    public DateTime? PreferredDate { get; set; }
    public DateTime? ConfirmedDateTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public CancelledBy? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }
    public decimal? InvoiceTotalAmount { get; set; }
    public InvoicePaymentStatus? InvoicePaymentStatus { get; set; }
    public List<AdminBookingPaymentItemViewModel> Payments { get; set; } = [];
    public int ComplaintsCount { get; set; }
    public int WarrantyRequestsCount { get; set; }
    public bool CanAdminCancel => Status != BookingStatus.Completed && Status != BookingStatus.Cancelled;
}

public class AdminBookingPaymentItemViewModel
{
    public int Id { get; set; }
    public PaymentType PaymentType { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? GatewayReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}

public class AdminCancelBookingInputViewModel
{
    [Required]
    public int BookingId { get; set; }

    [Required(ErrorMessage = "سبب الإلغاء الإداري مطلوب")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "يرجى كتابة سبب واضح لا يقل عن 5 أحرف")]
    public string Reason { get; set; } = string.Empty;
}

public class AdminReviewListViewModel
{
    public bool? IsHiddenFilter { get; set; }
    public string? SearchQuery { get; set; }
    public int TotalCount { get; set; }
    public int VisibleCount { get; set; }
    public int HiddenCount { get; set; }
    public List<AdminReviewItemViewModel> Reviews { get; set; } = [];
}

public class AdminReviewItemViewModel
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminWarrantyListViewModel
{
    public WarrantyStatus? SelectedStatus { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }
    public int RejectedCount { get; set; }
    public List<AdminWarrantyItemViewModel> Claims { get; set; } = [];
}

public class AdminWarrantyItemViewModel
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public string InvoiceItemDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public WarrantyStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
}

public class UpdateWarrantyStatusInputViewModel
{
    [Required]
    public int WarrantyRequestId { get; set; }

    [Required]
    public WarrantyStatus NewStatus { get; set; }
}

public class AdminTransactionListViewModel
{
    public TransactionType? SelectedType { get; set; }
    public string? SearchQuery { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal TotalCommissions { get; set; }
    public decimal TotalRefunds { get; set; }
    public decimal TotalWithdrawals { get; set; }
    public List<AdminTransactionItemViewModel> Transactions { get; set; } = [];
}

public class AdminTransactionItemViewModel
{
    public int Id { get; set; }
    public TransactionType TransactionType { get; set; }
    public decimal Amount { get; set; }
    public int? BookingId { get; set; }
    public int? PaymentId { get; set; }
    public int? WalletId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
