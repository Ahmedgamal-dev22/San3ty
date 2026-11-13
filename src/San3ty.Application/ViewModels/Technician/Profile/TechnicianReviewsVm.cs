namespace San3ty.Application.ViewModels.Technician;

public class TechnicianReviewsViewModel
{
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public List<ReviewItemViewModel> Reviews { get; set; } = [];
}
