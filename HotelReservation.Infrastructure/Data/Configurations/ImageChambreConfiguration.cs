using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelReservation.Infrastructure.Data.Configurations;

public class ImageChambreConfiguration : IEntityTypeConfiguration<ImageChambre>
{
    public void Configure(EntityTypeBuilder<ImageChambre> builder)
    {
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Url).IsRequired().HasMaxLength(500);
        builder.HasOne(i => i.TypeChambre)
            .WithMany(t => t.Images)
            .HasForeignKey(i => i.TypeChambreId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}