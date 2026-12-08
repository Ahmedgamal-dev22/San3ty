using San3ty.Application.ViewModels.Technician;

namespace San3ty.Application.Interfaces.Technicians;

// واجهة إدارة المحفظة المالية وسحب الأرباح للفني
public interface IWalletService
{
    // استعراض رصيد المحفظة وإجمالي الأرباح وسجل العمليات المالية
    Task<TechnicianWalletViewModel> GetWalletAsync(int technicianId);
    
    // تقديم طلب سحب أرباح نقداً (انستاباي أو محفظة إلكترونية)
    Task<bool> RequestWithdrawalAsync(int technicianId, decimal amount);
}

