using System.ComponentModel.DataAnnotations;
using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Admin;

public class AdminTechnicianListViewModel
{
    public VerificationStatus? SelectedStatus { get; set; }
    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; }
    public bool IsAscending { get; set; }
    public List<AdminTechnicianItemViewModel> Technicians { get; set; } = [];
    public int PendingCount { get; set; }
    public int VerifiedCount { get; set; }
    public int RejectedCount { get; set; }

    // Pagination properties
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class AdminTechnicianItemViewModel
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

public class TechnicianVerificationDetailsViewModel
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
    public List<TechnicianDocItemViewModel> Documents { get; set; } = [];
    public List<string> ServiceAreas { get; set; } = [];
    public int ViolationsCount { get; set; }
}

public class TechnicianDocItemViewModel
{
    public int Id { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public DocReviewStatus ReviewStatus { get; set; }
    public string? ReviewNote { get; set; }
}

public class VerifyTechnicianInputViewModel
{
    [Required]
    public int TechnicianId { get; set; }

    [Required]
    public string Decision { get; set; } = "Approve"; // "Approve" | "Reject"

    public string? ReviewNote { get; set; }
}

