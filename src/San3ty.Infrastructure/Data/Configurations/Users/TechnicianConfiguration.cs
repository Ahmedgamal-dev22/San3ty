using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Users;

public class TechnicianConfiguration : IEntityTypeConfiguration<Technician>
{
    public void Configure(EntityTypeBuilder<Technician> builder)
    {
        builder.Property(t => t.Bio).HasMaxLength(1000);
        builder.Property(t => t.ProfilePhotoUrl).HasMaxLength(500);
        builder.Property(t => t.AverageRating).HasColumnType("decimal(3,2)").HasDefaultValue(0);

        // Foreign Key to Service
        builder.HasOne(t => t.Service)
            .WithMany(s => s.Technicians)
            .HasForeignKey(t => t.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // 1:1 with Wallet (Composition)
        builder.HasOne(t => t.Wallet)
            .WithOne(w => w.Technician)
            .HasForeignKey<Wallet>(w => w.TechnicianId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for searching technicians by specialization
        builder.HasIndex(t => t.ServiceId);
    }
}
