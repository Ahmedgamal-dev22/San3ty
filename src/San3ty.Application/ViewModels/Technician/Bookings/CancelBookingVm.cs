using System.ComponentModel.DataAnnotations;

namespace San3ty.Application.ViewModels.Technician;

public class CancelBookingViewModel
{
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime? ConfirmedDateTime { get; set; }
    public bool IsLateCancellation { get; set; }

    [Required(ErrorMessage = "يرجى تحديد سبب الإلغاء")]
    [Display(Name = "سبب الإلغاء")]
    public string Reason { get; set; } = string.Empty;
}
