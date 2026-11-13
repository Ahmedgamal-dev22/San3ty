using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Domain.Services;

namespace San3ty.Application.Interfaces.Repositories;

/// <summary>
/// Repository interface for Booking and Appointment data operations.
/// Follows the Repository Pattern defined in the technical reference (Sections 3.1, 3.3, 3.4).
/// Replaces BookingBL & AvailabilitySlotBL responsibilities.
/// </summary>
public interface IBookingRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modification on Change Tracker - PDF 3.3)
    // =========================================================================
    void Add(Booking booking);
    void Update(Booking booking);
    void Delete(Booking booking);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    int Save();
    Task<int> SaveAsync();

    // =========================================================================
    // 3. Basic Queries & Eager Loading (PDF 3.1, 3.4)
    // =========================================================================
    Booking? GetById(int id);
    Task<Booking?> GetByIdAsync(int id);
    Booking? GetByIdWithLoading(int id);
    Task<Booking?> GetByIdWithLoadingAsync(int id);
    Task<List<Booking>> GetCustomerBookingsAsync(int customerId);
    Task<List<Booking>> GetTechnicianBookingsAsync(int technicianId);
    Task<List<Booking>> GetAllWithLoadingAsync(
        BookingStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false);

    // =========================================================================
    // 4. Domain Operations (Replaces BookingBL & AvailabilitySlotBL)
    // =========================================================================
    bool CanTransitionTo(Booking booking, BookingStatus next);
    bool IsWarrantyActive(Booking booking, DateTime now);
    CancellationCalculation CalculateCancellation(
        CancelledBy cancelledBy,
        decimal depositAmount,
        DateTime appointmentTime,
        DateTime cancellationTime);

    bool IsSlotBookable(AvailabilitySlot slot);
    void LockSlot(AvailabilitySlot slot, int customerId, int lockMinutes = 10);
    void ReleaseSlot(AvailabilitySlot slot);
}
