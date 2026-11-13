using San3ty.Application.ViewModels.Customer;
using San3ty.Domain.Entities.Models;

namespace San3ty.Application.Interfaces.Customer;

public interface ICustomerProfileService
{
    Task<CustomerProfileViewModel> GetCustomerProfileAsync(int customerId);
    Task<bool> UpdateProfileAsync(CustomerProfileViewModel input, int customerId);
    Task<bool> AddSavedAddressAsync(CustomerAddressViewModel input, int customerId);
    Task<bool> DeleteSavedAddressAsync(int customerId, string addressTitle);
    Task<AiDiagnosisViewModel> DiagnoseProblemAsync(string imageUrl, string userDescription);
}

public interface ICustomerMockService
{
    Task<List<San3ty.Domain.Entities.Models.Customer>> GetAllMockCustomersAsync();
    Task<San3ty.Domain.Entities.Models.Customer?> GetCurrentMockCustomerAsync(int customerId);
}
