using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Support;

public class ViolationConfiguration : IEntityTypeConfiguration<Violation>
{
    public void Configure(EntityTypeBuilder<Violation> builder)
    {
        builder.HasOne(v => v.Technician)
            .WithMany(t => t.Violations)
            .HasForeignKey(v => v.TechnicianId)
            .OnDelete(DeleteBehavior.Cascade);

        // Avoid cycle with Booking
        builder.HasOne(v => v.Booking)
            .WithMany()
            .HasForeignKey(v => v.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
