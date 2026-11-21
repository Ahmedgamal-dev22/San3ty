using San3ty.Application.ViewModels.Customer;

namespace San3ty.Application.Interfaces.Customer;

public interface ICustomerCatalogService
{
    Task<CustomerHomeViewModel> GetHomeCatalogAsync();
    Task<TechnicianSearchFilterViewModel> SearchTechniciansAsync(
        string? specialty,
        string? governorate,
        string? district,
        decimal? maxFee,
        decimal? minRating,
        bool availableTodayOnly,
        string? searchQuery,
        string? sortBy = null,
        int pageNumber = 1,
        int pageSize = 9);
    Task<CustomerPublicTechProfileViewModel?> GetPublicTechnicianProfileAsync(int technicianId);
}
