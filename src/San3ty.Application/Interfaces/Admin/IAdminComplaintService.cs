using San3ty.Application.ViewModels.Admin;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Admin;

// واجهة فض الشكاوى والنزاعات والقرارات الإدارية للمنصة
public interface IAdminComplaintService
{
    // استعراض قائمة الشكاوى المفتوحة والنزاعات مع الفلترة حسب الحالة
    Task<AdminComplaintListViewModel> GetComplaintsListAsync(ComplaintStatus? status);
    
    // إصدار قرار إداري لفض الشكوى (تعويض بزيارة بديلة، استرداد أموال، فحص إشرافي)
    Task<bool> ResolveComplaintAsync(ResolveComplaintInputViewModel input, int adminId);
}

