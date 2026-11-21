using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");
        builder.Property(c => c.Nom).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Prenom).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Telephone).HasMaxLength(30);
        builder.Property(c => c.Pays).HasMaxLength(100);
    }
}