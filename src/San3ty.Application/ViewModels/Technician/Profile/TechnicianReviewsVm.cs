namespace San3ty.Application.ViewModels.Technician;

public class TechnicianReviewsVm
{
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<ReviewItemVm> Reviews { get; set; } = [];
}
