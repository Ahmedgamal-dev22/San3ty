using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Customer;

public class CustomerHomeViewModel
{
    public List<ServiceCardViewModel> Categories { get; set; } = [];
    public List<FeaturedTechnicianViewModel> TopRatedTechnicians { get; set; } = [];
    public int ActiveTechniciansCount { get; set; }
    public int CompletedServicesCount { get; set; }
    public decimal WarrantyDaysGuaranteed { get; set; } = 7m;
}

public class ServiceCardViewModel
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string IconName { get; set; } = string.Empty;
    public decimal InspectionFee { get; set; }
    public int AvailableTechniciansCount { get; set; }
}

public class FeaturedTechnicianViewModel
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public int YearsOfExperience { get; set; }
    public decimal InspectionFee { get; set; }
    public string PrimaryGovernorate { get; set; } = string.Empty;
    public string PrimaryDistrict { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
}

public class TechnicianSearchFilterViewModel
{
    public string? SelectedSpecialty { get; set; }
    public string? SelectedGovernorate { get; set; }
    public string? SelectedDistrict { get; set; }
    public decimal? MaxInspectionFee { get; set; }
    public decimal? MinRating { get; set; }
    public bool AvailableTodayOnly { get; set; }
    public string? SearchQuery { get; set; }
    public string? SortBy { get; set; } = "rating_desc";

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 9;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / (PageSize > 0 ? PageSize : 9));
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    public List<string> AvailableGovernorates { get; set; } = [];
    public List<ServiceCardViewModel> AvailableServices { get; set; } = [];
    public List<TechnicianSearchResultViewModel> Results { get; set; } = [];
    public int TotalResultsCount => TotalCount > 0 ? TotalCount : Results.Count;
}

public class TechnicianSearchResultViewModel
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public int YearsOfExperience { get; set; }
    public decimal InspectionFee { get; set; }
    public List<string> CoverageAreas { get; set; } = [];
    public bool IsAvailableToday { get; set; }
    public bool IsVerified { get; set; }
}

public class CustomerPublicTechProfileViewModel
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ProfilePhotoUrl { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public int YearsOfExperience { get; set; }
    public decimal InspectionFee { get; set; }
    public bool IsVerified { get; set; }
    public List<string> CoverageAreas { get; set; } = [];
    public List<CustomerTechReviewItemViewModel> VerifiedReviews { get; set; } = [];
    public List<string> PortfolioPhotos { get; set; } = [];
}

public class CustomerTechReviewItemViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
