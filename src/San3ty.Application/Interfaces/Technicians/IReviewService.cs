using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

public interface IReviewService
{
    Task<TechnicianReviewsViewModel> GetReviewsAsync(int technicianId);
}

