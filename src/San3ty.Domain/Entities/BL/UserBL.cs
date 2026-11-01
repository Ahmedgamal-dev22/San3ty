using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.BL;

public static class UserBL
{
    public static bool IsAccountActive(User user) =>
        user.AccountStatus == AccountStatus.Active;

    public static bool CanLogin(User user) =>
        user.AccountStatus == AccountStatus.Active;
}
