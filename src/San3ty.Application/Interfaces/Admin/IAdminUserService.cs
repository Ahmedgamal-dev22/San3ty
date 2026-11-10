using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminUserService
{
    Task<AdminUserListVm> GetUsersListAsync(string? search, string? role, AccountStatus? status);
    Task<bool> ChangeUserStatusAsync(UserStatusChangeInputVm input, int adminId);
}

