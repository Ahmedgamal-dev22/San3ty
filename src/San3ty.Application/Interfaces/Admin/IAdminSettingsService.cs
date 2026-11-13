using San3ty.Application.ViewModels.Admin;

namespace San3ty.Application.Interfaces.Admin;

public interface IAdminSettingsService
{
    Task<PlatformSettingsViewModel> GetPlatformSettingsAsync();
    Task<bool> UpdateServiceFeeAsync(UpdateServiceFeeInputViewModel input);
    Task<bool> CreateServiceAsync(CreateServiceInputViewModel input);
    Task<bool> UpdateCommissionRateAsync(UpdateCommissionInputViewModel input, int adminId);
}

