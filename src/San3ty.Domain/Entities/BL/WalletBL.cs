using San3ty.Domain.Entities.Models;

namespace San3ty.Domain.Entities.BL;

public static class WalletBL
{
    public static void Credit(Wallet wallet, decimal amount)
    {
        if (amount > 0)
        {
            wallet.Balance += amount;
            wallet.UpdatedAt = DateTime.UtcNow;
        }
    }

    public static bool Debit(Wallet wallet, decimal amount)
    {
        if (amount > 0 && wallet.Balance >= amount)
        {
            wallet.Balance -= amount;
            wallet.UpdatedAt = DateTime.UtcNow;
            return true;
        }
        return false;
    }

    public static bool CanWithdraw(Wallet wallet, decimal requestedAmount, decimal minimumWithdrawal = 100)
    {
        return requestedAmount >= minimumWithdrawal && wallet.Balance >= requestedAmount;
    }
}
