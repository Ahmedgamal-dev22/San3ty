using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Repositories;

/// <summary>
/// Repository interface for Technician data operations.
/// Follows the Repository Pattern defined in the technical reference (Sections 3.1, 3.3, 3.4).
/// Separates data access from controllers and services, providing explicit CRUD and eager-loading methods.
/// </summary>
public interface ITechnicianRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modification on Change Tracker - PDF 3.3)
    // =========================================================================
    void Add(Technician technician);
    void Update(Technician technician);
    void Delete(Technician technician);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    int Save();
    Task<int> SaveAsync();

    // =========================================================================
    // 3. Basic Queries (PDF 3.1, 3.4)
    // =========================================================================
    Technician? GetById(int id);
    Task<Technician?> GetByIdAsync(int id);
    List<Technician> GetAll();
    Task<List<Technician>> GetAllAsync();

    // =========================================================================
    // 4. Eager Loading & Querying (Explicit "WithLoading" methods - PDF 3.4)
    // =========================================================================
    Technician? GetByIdWithLoading(int id);
    Task<Technician?> GetByIdWithLoadingAsync(int id);
    List<Technician> GetAllWithLoading();
    Task<List<Technician>> GetAllWithLoadingAsync(
        VerificationStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false);
    Task<(List<Technician> Items, int TotalCount)> GetPagedWithLoadingAsync(
        VerificationStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false,
        int pageNumber = 1,
        int pageSize = 10);

    // =========================================================================
    // 5. Aggregate & Domain Operations (Replaces TechnicianBL)
    // =========================================================================
    Task<int> CountByStatusAsync(VerificationStatus status);
    bool IsSuspensionRequired(int recentViolationsCount, int maxAllowed = 3);
    decimal CalculateAverageRating(IEnumerable<int> ratings);
    bool IsEligibleForBooking(Technician technician);
}
