using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminComplaintListViewModel
{
    public ComplaintStatus? SelectedStatus { get; set; }
    public List<AdminComplaintItemViewModel> Complaints { get; set; } = [];
    public int OpenCount { get; set; }
    public int UnderReviewCount { get; set; }
    public int ResolvedCount { get; set; }
}

public class AdminComplaintItemViewModel
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string TechnicianPhone { get; set; } = string.Empty;
    public string ComplaintType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string AttachmentUrls { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public Severity Severity { get; set; }
    public ComplaintStatus Status { get; set; }
    public ResolutionType? AdminResolution { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class ResolveComplaintInputViewModel
{
    [Required]
    public int ComplaintId { get; set; }

    [Required(ErrorMessage = "يرجى اختيار نوع الحل المعتمد")]
    public ResolutionType ResolutionType { get; set; }

    [Required(ErrorMessage = "ملاحظات وتفاصيل القرار الإداري مطلوبة")]
    public string AdminNotes { get; set; } = string.Empty;

    public bool SuspendTechnician { get; set; }
}

