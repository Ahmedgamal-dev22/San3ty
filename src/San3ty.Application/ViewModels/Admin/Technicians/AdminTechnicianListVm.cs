using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminTechnicianListVm
{
    public VerificationStatus? SelectedStatus { get; set; }
    public List<AdminTechnicianItemVm> Technicians { get; set; } = [];
    public int PendingCount { get; set; }
    public int VerifiedCount { get; set; }
    public int RejectedCount { get; set; }
}

public class AdminTechnicianItemVm
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public decimal AverageRating { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DocumentsCount { get; set; }
}

public class TechnicianVerificationDetailsVm
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public string Bio { get; set; } = string.Empty;
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public VerificationStatus VerificationStatus { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public decimal AverageRating { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TechnicianDocItemVm> Documents { get; set; } = [];
    public List<string> ServiceAreas { get; set; } = [];
    public int ViolationsCount { get; set; }
}

public class TechnicianDocItemVm
{
    public int Id { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public DocReviewStatus ReviewStatus { get; set; }
    public string? ReviewNote { get; set; }
}

public class VerifyTechnicianInputVm
{
    [Required]
    public int TechnicianId { get; set; }

    [Required]
    public string Decision { get; set; } = "Approve"; // "Approve" | "Reject"

    public string? ReviewNote { get; set; }
}

