using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;

namespace San3ty.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of IUserRepository.
/// Receives AppDbContext via constructor injection (PDF Section 3.2).
/// Implements Eager Loading with Include (PDF Section 3.4).
/// Enforces database-level Search and Sorting (PDF Section 2.1 Warning).
/// Replaces UserBL responsibilities.
/// </summary>
public class UserRepository(AppDbContext context) : IUserRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modifications on Change Tracker - PDF 3.3)
    // =========================================================================
    public void Add(User user) => context.Users.Add(user);
    public void Update(User user) => context.Users.Update(user);
    public void Delete(User user) => context.Users.Remove(user);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    public int Save() => context.SaveChanges();
    public async Task<int> SaveAsync() => await context.SaveChangesAsync();

    // =========================================================================
    // 3. Basic Queries (PDF 3.4: Find checks Change Tracker cache first)
    // =========================================================================
    public User? GetById(int id) => context.Users.Find(id);
    public async Task<User?> GetByIdAsync(int id) => await context.Users.FindAsync(id);

    public List<User> GetAll() => context.Users.ToList();
    public async Task<List<User>> GetAllAsync() => await context.Users.ToListAsync();

    // =========================================================================
    // 4. Eager Loading & Querying (Explicit "WithLoading" methods - PDF 3.4)
    // =========================================================================
    public User? GetByIdWithLoading(int id) =>
        context.Users
            .FirstOrDefault(u => u.Id == id);

    public async Task<User?> GetByIdWithLoadingAsync(int id) =>
        await context.Users
            .FirstOrDefaultAsync(u => u.Id == id);

    public async Task<List<User>> GetAllWithLoadingAsync(
        string? role = null,
        AccountStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = true)
    {
        var query = context.Users.AsNoTracking().AsQueryable();

        // 1. Filter by Role at database level (Discriminator / TPH)
        if (!string.IsNullOrWhiteSpace(role) && !string.Equals(role, "All", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                query = query.OfType<Admin>();
            else if (string.Equals(role, "Technician", StringComparison.OrdinalIgnoreCase))
                query = query.OfType<Technician>();
            else if (string.Equals(role, "Customer", StringComparison.OrdinalIgnoreCase))
                query = query.OfType<Customer>();
        }

        // 2. Filter by AccountStatus
        if (status.HasValue)
        {
            query = query.Where(u => u.AccountStatus == status.Value);
        }

        // 3. Search on Database Level (PDF Section 2.1)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.PhoneNumber.Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        // 4. Sort on Database Level: OrderBy/OrderByDescending BEFORE ToListAsync (PDF Section 2.1 Warning)
        query = (sortBy?.ToLower(), isAscending) switch
        {
            ("name", true) => query.OrderBy(u => u.FullName),
            ("name", false) => query.OrderByDescending(u => u.FullName),
            ("email", true) => query.OrderBy(u => u.Email),
            ("email", false) => query.OrderByDescending(u => u.Email),
            ("phone", true) => query.OrderBy(u => u.PhoneNumber),
            ("phone", false) => query.OrderByDescending(u => u.PhoneNumber),
            ("status", true) => query.OrderBy(u => u.AccountStatus),
            ("status", false) => query.OrderByDescending(u => u.AccountStatus),
            ("date", true) => query.OrderBy(u => u.CreatedAt),
            ("date", false) => query.OrderByDescending(u => u.CreatedAt),
            _ => isAscending ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt)
        };

        return await query.ToListAsync();
    }

    // =========================================================================
    // 5. Aggregate & Domain Operations (Replaces UserBL)
    // =========================================================================
    public async Task<(int TotalCount, int ActiveCount, int SuspendedCount)> GetUserCountsAsync()
    {
        var total = await context.Users.CountAsync();
        var active = await context.Users.CountAsync(u => u.AccountStatus == AccountStatus.Active);
        var suspended = await context.Users.CountAsync(u => u.AccountStatus == AccountStatus.Suspended);
        return (total, active, suspended);
    }

    public bool IsAccountActive(User user) =>
        user.AccountStatus == AccountStatus.Active;

    public bool CanLogin(User user) =>
        user.AccountStatus == AccountStatus.Active;

    public async Task<bool> UpdateUserStatusAsync(int userId, AccountStatus newStatus)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;

        user.AccountStatus = newStatus;

        // Sync suspension state with ASP.NET Identity account lockout & security stamp
        var identityUsers = await context.Set<ApplicationUser>()
            .Where(au => au.CustomerId == userId ||
                         au.TechnicianId == userId ||
                         (!string.IsNullOrEmpty(user.Email) && au.Email == user.Email))
            .ToListAsync();

        foreach (var identityUser in identityUsers)
        {
            if (newStatus == AccountStatus.Suspended)
            {
                identityUser.LockoutEnabled = true;
                identityUser.LockoutEnd = DateTimeOffset.MaxValue;
            }
            else
            {
                identityUser.LockoutEnd = null;
            }
            identityUser.SecurityStamp = Guid.NewGuid().ToString("N");
        }

        await context.SaveChangesAsync();
        return true;
    }
}
