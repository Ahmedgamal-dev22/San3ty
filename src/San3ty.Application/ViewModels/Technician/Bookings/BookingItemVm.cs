using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class BookingItemViewModel
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string Governorate { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string AddressDetails { get; set; } = string.Empty;
    public string ProblemDescription { get; set; } = string.Empty;
    public DateTime? PreferredDate { get; set; }
    public TimeSlot PreferredTimeSlot { get; set; }
    public DateTime? ConfirmedDateTime { get; set; }
    public BookingStatus Status { get; set; }
    public decimal DepositAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasExtraCostPending { get; set; }
    public decimal? TotalInvoiceAmount { get; set; }
}
