using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class NuitChambreConfiguration : IEntityTypeConfiguration<NuitChambre>
{
    public void Configure(EntityTypeBuilder<NuitChambre> builder)
    {
        builder.HasKey(n => n.Id);

        // Empêche la double réservation
        builder.HasIndex(n => new { n.ChambreId, n.Date }).IsUnique();

        builder.HasOne(n => n.Chambre)
            .WithMany(c => c.NuitsChambre)
            .HasForeignKey(n => n.ChambreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(n => n.Reservation)
            .WithMany(r => r.NuitsChambres)
            .HasForeignKey(n => n.ReservationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}