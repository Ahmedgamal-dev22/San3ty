using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class BookingDetailsViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string AddressDetails { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ProblemDescription { get; set; } = string.Empty;
    public DateTime? PreferredDate { get; set; }
    public TimeSlot PreferredTimeSlot { get; set; }
    public DateTime? ConfirmedDateTime { get; set; }
    public BookingStatus Status { get; set; }
    public decimal DepositAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CancellationReason { get; set; }
    public CancelledBy? CancelledBy { get; set; }

    public List<ExtraCostItemViewModel> ExtraCostRequests { get; set; } = [];
    public InvoiceSummaryViewModel? Invoice { get; set; }
    public ReviewItemViewModel? Review { get; set; }
}
