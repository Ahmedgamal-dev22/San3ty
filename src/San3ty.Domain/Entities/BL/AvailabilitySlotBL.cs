using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Domain.Entities.BL;

public static class AvailabilitySlotBL
{
    public static bool IsLockExpired(AvailabilitySlot slot, DateTime now) =>
        slot.IsLocked && slot.LockExpiresAt.HasValue && now > slot.LockExpiresAt.Value;

    public static bool IsBookable(AvailabilitySlot slot) =>
        slot.SlotType == SlotType.Available && (!slot.IsLocked || IsLockExpired(slot, DateTime.UtcNow));

    public static void Lock(AvailabilitySlot slot, int customerId, int lockMinutes = 10)
    {
        slot.IsLocked = true;
        slot.LockedByCustomerId = customerId;
        slot.LockExpiresAt = DateTime.UtcNow.AddMinutes(lockMinutes);
    }

    public static void ReleaseLock(AvailabilitySlot slot)
    {
        slot.IsLocked = false;
        slot.LockedByCustomerId = null;
        slot.LockExpiresAt = null;
    }
}
