using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Domain.Entities.Models;
using San3ty.Domain.Enums;
using San3ty.Infrastructure.Data;

namespace San3ty.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of ITechnicianRepository.
/// Receives AppDbContext via constructor injection (PDF Section 3.2).
/// Implements Eager Loading with Include (PDF Section 3.4).
/// Enforces database-level Search and Sorting (PDF Section 2.1 Warning).
/// </summary>
// مستودع بيانات الفنيين (Repository Pattern): مسؤول عن استعلامات الفنيين المعتمدين، مناطق التغطية، والتخصصات والتقييمات
public class TechnicianRepository(AppDbContext context) : ITechnicianRepository
{
    // =========================================================================
    // 1. Basic CRUD Operations (Local state modifications on Change Tracker - PDF 3.3)
    // =========================================================================
    public void Add(Technician technician) => context.Technicians.Add(technician);
    public void Update(Technician technician) => context.Technicians.Update(technician);
    public void Delete(Technician technician) => context.Technicians.Remove(technician);

    // =========================================================================
    // 2. Unit of Work / Save (Single commit per business operation - PDF 3.3)
    // =========================================================================
    public int Save() => context.SaveChanges();
    public async Task<int> SaveAsync() => await context.SaveChangesAsync();

    // =========================================================================
    // 3. Basic Queries (PDF 3.4: Find checks Change Tracker cache first)
    // =========================================================================
    public Technician? GetById(int id) => context.Technicians.Find(id);
    public async Task<Technician?> GetByIdAsync(int id) => await context.Technicians.FindAsync(id);

    public List<Technician> GetAll() => context.Technicians.ToList();
    public async Task<List<Technician>> GetAllAsync() => await context.Technicians.ToListAsync();

    // =========================================================================
    // 4. Eager Loading & Querying (Explicit "WithLoading" methods - PDF 3.4)
    // =========================================================================
    public Technician? GetByIdWithLoading(int id) =>
        context.Technicians
            .Include(t => t.Service)
            .Include(t => t.Documents)
            .Include(t => t.ServiceAreas)
            .Include(t => t.Violations)
            .Include(t => t.Reviews)
            .FirstOrDefault(t => t.Id == id);

    public async Task<Technician?> GetByIdWithLoadingAsync(int id) =>
        await context.Technicians
            .Include(t => t.Service)
            .Include(t => t.Documents)
            .Include(t => t.ServiceAreas)
            .Include(t => t.Violations)
            .Include(t => t.Reviews)
            .FirstOrDefaultAsync(t => t.Id == id);

    public List<Technician> GetAllWithLoading() =>
        context.Technicians
            .Include(t => t.Service)
            .Include(t => t.Documents)
            .ToList();

    public async Task<List<Technician>> GetAllWithLoadingAsync(
        VerificationStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false)
    {
        var query = context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.Documents)
            .Include(t => t.Reviews)
            .AsQueryable();

        // 1. Filter by Status
        if (status.HasValue)
        {
            query = query.Where(t => t.VerificationStatus == status.Value);
        }

        // 2. Search on Database Level (PDF Section 2.1)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(t =>
                t.FullName.ToLower().Contains(term) ||
                t.PhoneNumber.Contains(term) ||
                t.Email.ToLower().Contains(term) ||
                (t.Service != null && (t.Service.NameAr.Contains(term) || t.Service.NameEn.Contains(term))));
        }

        // 3. Sort on Database Level: OrderBy/OrderByDescending BEFORE ToListAsync (PDF Section 2.1 Warning)
        query = (sortBy?.ToLower()) switch
        {
            "name" => isAscending ? query.OrderBy(t => t.FullName) : query.OrderByDescending(t => t.FullName),
            "experience" => isAscending ? query.OrderBy(t => t.YearsOfExperience) : query.OrderByDescending(t => t.YearsOfExperience),
            "rating" => isAscending ? query.OrderBy(t => t.AverageRating) : query.OrderByDescending(t => t.AverageRating),
            "status" => isAscending ? query.OrderBy(t => t.VerificationStatus) : query.OrderByDescending(t => t.VerificationStatus),
            _ => isAscending ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        return await query.ToListAsync();
    }

    public async Task<(List<Technician> Items, int TotalCount)> GetPagedWithLoadingAsync(
        VerificationStatus? status = null,
        string? searchTerm = null,
        string? sortBy = null,
        bool isAscending = false,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var query = context.Technicians
            .AsNoTracking()
            .Include(t => t.Service)
            .Include(t => t.Documents)
            .Include(t => t.Reviews)
            .AsQueryable();

        // 1. Filter by Status
        if (status.HasValue)
        {
            query = query.Where(t => t.VerificationStatus == status.Value);
        }

        // 2. Search on Database Level (PDF Section 2.1)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(t =>
                t.FullName.ToLower().Contains(term) ||
                t.PhoneNumber.Contains(term) ||
                t.Email.ToLower().Contains(term) ||
                (t.Service != null && (t.Service.NameAr.Contains(term) || t.Service.NameEn.Contains(term))));
        }

        // 3. Count matching records on Database Level before pagination
        var totalCount = await query.CountAsync();

        // 4. Sort on Database Level: OrderBy/OrderByDescending BEFORE Skip & Take (PDF Section 2.1 & 10.5)
        query = (sortBy?.ToLower()) switch
        {
            "name" => isAscending ? query.OrderBy(t => t.FullName) : query.OrderByDescending(t => t.FullName),
            "experience" => isAscending ? query.OrderBy(t => t.YearsOfExperience) : query.OrderByDescending(t => t.YearsOfExperience),
            "rating" => isAscending ? query.OrderBy(t => t.AverageRating) : query.OrderByDescending(t => t.AverageRating),
            "status" => isAscending ? query.OrderBy(t => t.VerificationStatus) : query.OrderByDescending(t => t.VerificationStatus),
            _ => isAscending ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        // 5. Database-level pagination (Skip / Take)
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 10;

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<int> CountByStatusAsync(VerificationStatus status) =>
        await context.Technicians.CountAsync(t => t.VerificationStatus == status);

    // =========================================================================
    // 5. Aggregate & Domain Operations (Replaces TechnicianBL)
    // =========================================================================
    public bool IsSuspensionRequired(int recentViolationsCount, int maxAllowed = 3) =>
        recentViolationsCount >= maxAllowed;

    public decimal CalculateAverageRating(IEnumerable<int> ratings)
    {
        var list = ratings.ToList();
        return list.Count == 0 ? 0m : Math.Round((decimal)list.Average(), 2);
    }

    public bool IsEligibleForBooking(Technician technician) =>
        technician.AccountStatus == AccountStatus.Active &&
        technician.VerificationStatus == VerificationStatus.Verified;
}
