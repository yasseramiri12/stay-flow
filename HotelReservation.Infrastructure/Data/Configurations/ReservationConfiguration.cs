using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Reference).IsRequired().HasMaxLength(30);
        builder.HasIndex(r => r.Reference).IsUnique();
        builder.Property(r => r.JetonQr).HasMaxLength(500);

        builder.HasOne(r => r.Client)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Employe)
            .WithMany(e => e.Reservations)
            .HasForeignKey(r => r.EmployeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}