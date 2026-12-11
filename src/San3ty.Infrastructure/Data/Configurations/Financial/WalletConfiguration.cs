using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Financial;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.Property(w => w.Balance).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(w => w.RowVersion).IsRowVersion();

        builder.HasMany(w => w.Transactions)
            .WithOne(t => t.Wallet)
            .HasForeignKey(t => t.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(w => w.WithdrawalRequests)
            .WithOne(wr => wr.Wallet)
            .HasForeignKey(wr => wr.WalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
