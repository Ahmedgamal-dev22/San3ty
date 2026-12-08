using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Domain.Services;
using San3ty.Infrastructure.Data;

namespace San3ty.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of IBookingRepository.
/// Receives AppDbContext via constructor injection (PDF Section 3.2).
/// Implements Eager Loading with Include (PDF Section 3.4).
/// Enforces database-level Search and Sorting (PDF Section 2.1 Warning).
/// Replaces BookingBL and AvailabilitySlotBL responsibilities.
/// </summary>
// مستودع بيانات الحجوزات (Repository Pattern): مسؤول عن كافة استعلامات وعمليات جدول الحجوزات والربط والتحميل السريع (Eager Loading)
public class BookingRepository(AppDbContext context) : IBookingRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modifications on Change Tracker - PDF 3.3)
    // =========================================================================
    public void Add(Booking booking) => context.Bookings.Add(booking);
    public void Update(Booking booking) => context.Bookings.Update(booking);
    public void Delete(Booking booking) => context.Bookings.Remove(booking);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    public int Save() => context.SaveChanges();
    public async Task<int> SaveAsync() => await context.SaveChangesAsync();

    // =========================================================================
    // 3. Basic Queries & Eager Loading (PDF 3.1, 3.4)
    // =========================================================================
    public Booking? GetById(int id) => context.Bookings.Find(id);
    public async Task<Booking?> GetByIdAsync(int id) => await context.Bookings.FindAsync(id);

    public Booking? GetByIdWithLoading(int id) =>
        context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Technician)
                .ThenInclude(t => t != null ? t.Service : null)
            .Include(b => b.Invoice)
                .ThenInclude(i => i != null ? i.Items : null)
            .Include(b => b.Payments)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Review)
            .FirstOrDefault(b => b.Id == id);

    public async Task<Booking?> GetByIdWithLoadingAsync(int id) =>
        await context.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Technician)
                .ThenInclude(t => t != null ? t.Service : null)
            .Include(b => b.Invoice)
                .ThenInclude(i => i != null ? i.Items : null)
            .Include(b => b.Payments)
            .Include(b => b.ExtraCostRequests)
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<List<Booking>> GetCustomerBookingsAsync(int customerId) =>
        await context.Bookings
            .AsNoTracking()
            .Include(b => b.Technician)
                .ThenInclude(t => t != null ? t.Service : null)
            .Include(b => b.Invoice)
            .Where(b => b.CustomerId == customerId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<List<Booking>> GetTechnicianBookingsAsync(int technicianId) =>
        await context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Invoice)
            .Include(b => b.ExtraCostRequests)
            .Where(b => b.TechnicianId == technicianId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<List<Booking>> GetAllWithLoadingAsync(
        BookingStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false)
    {
        var query = context.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Technician)
                .ThenInclude(t => t != null ? t.Service : null)
            .Include(b => b.Invoice)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(b =>
                (b.Customer != null && (b.Customer.FullName.ToLower().Contains(term) || b.Customer.PhoneNumber.Contains(term))) ||
                (b.Technician != null && (b.Technician.FullName.ToLower().Contains(term) || b.Technician.PhoneNumber.Contains(term))) ||
                b.ProblemDescription.ToLower().Contains(term));
        }

        // Database-level sorting before ToListAsync
        query = (sortBy?.ToLower()) switch
        {
            "date" => isAscending ? query.OrderBy(b => b.CreatedAt) : query.OrderByDescending(b => b.CreatedAt),
            "status" => isAscending ? query.OrderBy(b => b.Status) : query.OrderByDescending(b => b.Status),
            "appointment" => isAscending ? query.OrderBy(b => b.PreferredDate) : query.OrderByDescending(b => b.PreferredDate),
            _ => isAscending ? query.OrderBy(b => b.CreatedAt) : query.OrderByDescending(b => b.CreatedAt)
        };

        return await query.ToListAsync();
    }

    // =========================================================================
    // 4. Domain Operations (Replaces BookingBL & AvailabilitySlotBL)
    // =========================================================================
    public bool CanTransitionTo(Booking booking, BookingStatus next) => (booking.Status, next) switch
    {
        (BookingStatus.Pending, BookingStatus.Accepted) => true,
        (BookingStatus.Pending, BookingStatus.Rejected) => true,
        (BookingStatus.Pending, BookingStatus.Rescheduled) => true,
        (BookingStatus.Accepted, BookingStatus.Confirmed) => true,
        (BookingStatus.Accepted, BookingStatus.InProgress) => true,
        (BookingStatus.Rescheduled, BookingStatus.Confirmed) => true,
        (BookingStatus.Confirmed, BookingStatus.InProgress) => true,
        (BookingStatus.InProgress, BookingStatus.Completed) => true,
        (_, BookingStatus.Cancelled) => booking.Status != BookingStatus.Completed && booking.Status != BookingStatus.Cancelled,
        _ => false
    };

    public bool IsWarrantyActive(Booking booking, DateTime now) =>
        booking.Status == BookingStatus.Completed &&
        booking.CompletedAt.HasValue &&
        now <= booking.CompletedAt.Value.AddDays(7);

    public CancellationCalculation CalculateCancellation(
        CancelledBy cancelledBy,
        decimal depositAmount,
        DateTime appointmentTime,
        DateTime cancellationTime)
    {
        var hoursRemaining = (appointmentTime - cancellationTime).TotalHours;
        var isLate = hoursRemaining < 24;

        if (cancelledBy == CancelledBy.Customer)
        {
            if (!isLate)
            {
                return new CancellationCalculation(
                    RefundAmount: depositAmount,
                    PenaltyAmount: 0m,
                    TechnicianShare: 0m,
                    PlatformShare: 0m,
                    IsLateCancellation: false);
            }

            var penalty = Math.Round(depositAmount * 0.50m, 2);
            var refund = depositAmount - penalty;
            var techShare = Math.Round(penalty * 0.50m, 2);
            var platformShare = penalty - techShare;

            return new CancellationCalculation(
                RefundAmount: refund,
                PenaltyAmount: penalty,
                TechnicianShare: techShare,
                PlatformShare: platformShare,
                IsLateCancellation: true);
        }
        else // Technician
        {
            return new CancellationCalculation(
                RefundAmount: depositAmount,
                PenaltyAmount: 0m,
                TechnicianShare: 0m,
                PlatformShare: 0m,
                IsLateCancellation: isLate);
        }
    }

    public bool IsSlotBookable(AvailabilitySlot slot) =>
        slot.SlotType == SlotType.Available &&
        (!slot.IsLocked || (slot.LockExpiresAt.HasValue && DateTime.UtcNow > slot.LockExpiresAt.Value));

    public void LockSlot(AvailabilitySlot slot, int customerId, int lockMinutes = 10)
    {
        slot.IsLocked = true;
        slot.LockedByCustomerId = customerId;
        slot.LockExpiresAt = DateTime.UtcNow.AddMinutes(lockMinutes);
    }

    public void ReleaseSlot(AvailabilitySlot slot)
    {
        slot.IsLocked = false;
        slot.LockedByCustomerId = null;
        slot.LockExpiresAt = null;
    }
}
