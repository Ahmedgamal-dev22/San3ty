using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Services;

public class ServiceAreaConfiguration : IEntityTypeConfiguration<ServiceArea>
{
    public void Configure(EntityTypeBuilder<ServiceArea> builder)
    {
        builder.Property(sa => sa.Governorate).HasMaxLength(100).IsRequired();
        builder.Property(sa => sa.District).HasMaxLength(100).IsRequired();

        builder.HasOne(sa => sa.Technician)
            .WithMany(t => t.ServiceAreas)
            .HasForeignKey(sa => sa.TechnicianId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
