using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    // Identity & Users
    public new DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<TechnicianDocument> TechnicianDocuments => Set<TechnicianDocument>();
    public DbSet<OtpVerification> OtpVerifications => Set<OtpVerification>();

    // Services & Availability
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceArea> ServiceAreas => Set<ServiceArea>();
    public DbSet<AvailabilitySlot> AvailabilitySlots => Set<AvailabilitySlot>();

    // Bookings & Operations
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingMedia> BookingMedia => Set<BookingMedia>();
    public DbSet<ExtraCostRequest> ExtraCostRequests => Set<ExtraCostRequest>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    // Financial & Wallet
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();
    public DbSet<WithdrawalRequest> WithdrawalRequests => Set<WithdrawalRequest>();
    public DbSet<CommissionSetting> CommissionSettings => Set<CommissionSetting>();

    // Quality, Complaints & Notifications
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WarrantyRequest> WarrantyRequests => Set<WarrantyRequest>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Violation> Violations => Set<Violation>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Auto-discover and apply all IEntityTypeConfiguration classes in this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
