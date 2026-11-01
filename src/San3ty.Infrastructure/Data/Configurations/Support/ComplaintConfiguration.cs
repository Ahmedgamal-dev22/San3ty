using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Support;

public class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.Property(c => c.ComplaintType).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Details).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.ContactPhone).HasMaxLength(20).IsRequired();
        builder.Property(c => c.AdminNotes).HasMaxLength(1000);

        builder.HasOne(c => c.Booking)
            .WithMany(b => b.Complaints)
            .HasForeignKey(c => c.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Avoid multiple cascade paths in SQL Server
        builder.HasOne(c => c.Customer)
            .WithMany(u => u.Complaints)
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Technician)
            .WithMany()
            .HasForeignKey(c => c.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
