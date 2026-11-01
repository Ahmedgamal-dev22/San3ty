using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Support;

public class WarrantyRequestConfiguration : IEntityTypeConfiguration<WarrantyRequest>
{
    public void Configure(EntityTypeBuilder<WarrantyRequest> builder)
    {
        builder.Property(w => w.Description).HasMaxLength(2000).IsRequired();
        builder.Property(w => w.DecisionNote).HasMaxLength(1000);

        builder.HasOne(w => w.InvoiceItem)
            .WithMany(i => i.WarrantyRequests)
            .HasForeignKey(w => w.InvoiceItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // Avoid multiple cascade paths
        builder.HasOne(w => w.Customer)
            .WithMany(c => c.WarrantyRequests)
            .HasForeignKey(w => w.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
