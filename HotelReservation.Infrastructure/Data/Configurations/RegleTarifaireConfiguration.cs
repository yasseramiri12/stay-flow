using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class RegleTarifaireConfiguration : IEntityTypeConfiguration<RegleTarifaire>
{
    public void Configure(EntityTypeBuilder<RegleTarifaire> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Nom).IsRequired().HasMaxLength(100);
        builder.Property(r => r.Coefficient).HasPrecision(8, 4);
        builder.HasOne(r => r.TypeChambre)
            .WithMany(t => t.ReglesTarifaires)
            .HasForeignKey(r => r.TypeChambreId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}