using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminTechnicianService
{
    Task<AdminTechnicianListViewModel> GetTechniciansListAsync(
        VerificationStatus? status,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false,
        int pageNumber = 1,
        int pageSize = 10);
    Task<TechnicianVerificationDetailsViewModel?> GetTechnicianDetailsAsync(int technicianId);
    Task<bool> VerifyTechnicianAsync(VerifyTechnicianInputViewModel input, int adminId);
    Task<bool> ReviewDocumentAsync(ReviewTechnicianDocumentInputViewModel input, int adminId);
}

