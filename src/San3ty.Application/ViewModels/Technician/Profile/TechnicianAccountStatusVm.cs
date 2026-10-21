using San3ty.Domain.Enums;

namespace San3ty.Application.ViewModels.Technician;

public class TechnicianAccountStatusVm
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public AccountStatus AccountStatus { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public int LateCancellationsCount { get; set; }
    public int MaxAllowedViolations => 3;
    public List<ViolationVm> Violations { get; set; } = [];
}
