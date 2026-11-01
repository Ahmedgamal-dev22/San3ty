using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Bookings;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.InspectionFee).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.RepairCost).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.DepositPaid).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.ExtraCostPaid).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.RemainingAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.CommissionRate).HasColumnType("decimal(5,4)").IsRequired();
        builder.Property(i => i.CommissionAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.NetToTechnician).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(i => i.TechnicalNotes).HasMaxLength(1000);

        builder.HasMany(i => i.Items)
            .WithOne(item => item.Invoice)
            .HasForeignKey(item => item.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
