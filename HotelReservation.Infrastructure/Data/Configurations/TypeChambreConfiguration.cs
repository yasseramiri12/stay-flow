using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class TypeChambreConfiguration : IEntityTypeConfiguration<TypeChambre>
{
    public void Configure(EntityTypeBuilder<TypeChambre> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Nom).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Description).HasMaxLength(1000);
        builder.Property(t => t.Equipements).HasMaxLength(1000);
    }
}