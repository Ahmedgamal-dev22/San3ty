using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Financial;

public class WithdrawalRequestConfiguration : IEntityTypeConfiguration<WithdrawalRequest>
{
    public void Configure(EntityTypeBuilder<WithdrawalRequest> builder)
    {
        builder.Property(wr => wr.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(wr => wr.RejectionReason).HasMaxLength(500);
    }
}
