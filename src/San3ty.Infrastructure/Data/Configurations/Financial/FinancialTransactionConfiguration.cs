using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Financial;

public class FinancialTransactionConfiguration : IEntityTypeConfiguration<FinancialTransaction>
{
    public void Configure(EntityTypeBuilder<FinancialTransaction> builder)
    {
        builder.Property(ft => ft.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(ft => ft.Description).HasMaxLength(500).IsRequired();

        builder.HasIndex(ft => ft.TransactionType);
        builder.HasIndex(ft => ft.CreatedAt);
        builder.HasIndex(ft => ft.BookingId);
    }
}
