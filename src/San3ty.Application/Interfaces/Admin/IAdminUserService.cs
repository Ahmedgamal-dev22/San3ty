using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminUserService
{
    Task<AdminUserListViewModel> GetUsersListAsync(
        string? search,
        string? role,
        AccountStatus? status,
        string? sortBy = null,
        bool isAscending = true);

    Task<bool> ChangeUserStatusAsync(UserStatusChangeInputViewModel input, int adminId);
}

