using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data.Configurations.Bookings;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(b => b.OrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(b => b.ProblemDescription).HasMaxLength(2000).IsRequired();
        builder.Property(b => b.Governorate).HasMaxLength(100).IsRequired();
        builder.Property(b => b.District).HasMaxLength(100).IsRequired();
        builder.Property(b => b.AddressDetails).HasMaxLength(500).IsRequired();
        builder.Property(b => b.DepositAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(b => b.CancellationReason).HasMaxLength(500);

        // Foreign keys with Restrict
        builder.HasOne(b => b.Customer)
            .WithMany(c => c.Bookings)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Technician)
            .WithMany(t => t.Bookings)
            .HasForeignKey(b => b.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Service)
            .WithMany(s => s.Bookings)
            .HasForeignKey(b => b.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // 1:1 with Invoice
        builder.HasOne(b => b.Invoice)
            .WithOne(i => i.Booking)
            .HasForeignKey<Invoice>(i => i.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // 1:1 with Review
        builder.HasOne(b => b.Review)
            .WithOne(r => r.Booking)
            .HasForeignKey<Review>(r => r.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Compositions (Cascade)
        builder.HasMany(b => b.ExtraCostRequests)
            .WithOne(e => e.Booking)
            .HasForeignKey(e => e.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Media)
            .WithOne(m => m.Booking)
            .HasForeignKey(m => m.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes according to Class Specs Section 8
        builder.HasIndex(b => b.OrderNumber).IsUnique();
        builder.HasIndex(b => b.Status);
        builder.HasIndex(b => b.PreferredDate);
    }
}
