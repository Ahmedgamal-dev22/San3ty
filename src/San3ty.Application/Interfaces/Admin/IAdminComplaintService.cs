using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminComplaintService
{
    Task<AdminComplaintListViewModel> GetComplaintsListAsync(ComplaintStatus? status);
    Task<bool> ResolveComplaintAsync(ResolveComplaintInputViewModel input, int adminId);
}

