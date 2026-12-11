using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Financial;

public class WithdrawalRequestConfiguration : IEntityTypeConfiguration<WithdrawalRequest>
{
    public void Configure(EntityTypeBuilder<WithdrawalRequest> builder)
    {
        builder.Property(wr => wr.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(wr => wr.RequestReference).HasMaxLength(50).IsRequired().HasDefaultValue("");
        builder.Property(wr => wr.PayoutMethod).HasMaxLength(30).IsRequired().HasDefaultValue("InstaPay");
        builder.Property(wr => wr.PayoutAccount).HasMaxLength(150).IsRequired().HasDefaultValue("");
        builder.Property(wr => wr.PayoutReference).HasMaxLength(150);
        builder.Property(wr => wr.RejectionReason).HasMaxLength(500);
        builder.Property(wr => wr.AdminNotes).HasMaxLength(500);
        builder.Property(wr => wr.RowVersion).IsRowVersion();

        builder.HasIndex(wr => wr.Status);
        builder.HasIndex(wr => wr.RequestedAt);
    }
}
