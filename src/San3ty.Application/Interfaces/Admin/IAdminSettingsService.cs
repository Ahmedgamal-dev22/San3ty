using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminSettingsService
{
    Task<PlatformSettingsVm> GetPlatformSettingsAsync();
    Task<bool> UpdateServiceFeeAsync(UpdateServiceFeeInputVm input);
    Task<bool> CreateServiceAsync(CreateServiceInputVm input);
    Task<bool> UpdateCommissionRateAsync(UpdateCommissionInputVm input, int adminId);
}

