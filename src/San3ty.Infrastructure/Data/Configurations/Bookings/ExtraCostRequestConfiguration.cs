using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Bookings;

public class ExtraCostRequestConfiguration : IEntityTypeConfiguration<ExtraCostRequest>
{
    public void Configure(EntityTypeBuilder<ExtraCostRequest> builder)
    {
        builder.Property(e => e.Description).HasMaxLength(1000).IsRequired();
        builder.Property(e => e.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(e => e.ImageUrl).HasMaxLength(500);
    }
}
