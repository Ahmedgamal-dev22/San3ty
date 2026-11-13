using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;

namespace San3ty.Application.Interfaces.Repositories;

/// <summary>
/// Repository interface for User and Account data operations.
/// Follows the Repository Pattern defined in the technical reference (Sections 3.1, 3.3, 3.4).
/// Replaces UserBL responsibilities and centralizes user querying, eager loading, search, and sorting.
/// </summary>
public interface IUserRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modification on Change Tracker - PDF 3.3)
    // =========================================================================
    void Add(User user);
    void Update(User user);
    void Delete(User user);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    int Save();
    Task<int> SaveAsync();

    // =========================================================================
    // 3. Basic Queries (PDF 3.1, 3.4)
    // =========================================================================
    User? GetById(int id);
    Task<User?> GetByIdAsync(int id);
    List<User> GetAll();
    Task<List<User>> GetAllAsync();

    // =========================================================================
    // 4. Eager Loading & Querying (Explicit "WithLoading" methods - PDF 3.4)
    // Enforces database-level Search and Sorting before ToListAsync
    // =========================================================================
    User? GetByIdWithLoading(int id);
    Task<User?> GetByIdWithLoadingAsync(int id);
    Task<List<User>> GetAllWithLoadingAsync(
        string? role = null,
        AccountStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = true);

    // =========================================================================
    // 5. Aggregate & Domain Operations (Replaces UserBL)
    // =========================================================================
    Task<(int TotalCount, int ActiveCount, int SuspendedCount)> GetUserCountsAsync();
    bool IsAccountActive(User user);
    bool CanLogin(User user);
    Task<bool> UpdateUserStatusAsync(int userId, AccountStatus newStatus);
}
