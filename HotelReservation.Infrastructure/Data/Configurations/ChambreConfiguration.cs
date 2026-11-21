using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class ChambreConfiguration : IEntityTypeConfiguration<Chambre>
{
    public void Configure(EntityTypeBuilder<Chambre> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Numero).IsRequired().HasMaxLength(10);
        builder.HasIndex(c => c.Numero).IsUnique();
        builder.HasOne(c => c.TypeChambre)
            .WithMany(t => t.Chambres)
            .HasForeignKey(c => c.TypeChambreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}