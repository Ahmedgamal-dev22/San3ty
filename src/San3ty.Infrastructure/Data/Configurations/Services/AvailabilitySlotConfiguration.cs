using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Services;

public class AvailabilitySlotConfiguration : IEntityTypeConfiguration<AvailabilitySlot>
{
    public void Configure(EntityTypeBuilder<AvailabilitySlot> builder)
    {
        builder.Property(a => a.Reason).HasMaxLength(250);

        builder.HasOne(a => a.Technician)
            .WithMany(t => t.AvailabilitySlots)
            .HasForeignKey(a => a.TechnicianId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
