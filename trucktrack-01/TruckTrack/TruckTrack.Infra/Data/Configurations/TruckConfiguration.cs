using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class TruckConfiguration : IEntityTypeConfiguration<Truck>
{
    public void Configure(EntityTypeBuilder<Truck> builder)
    {
        builder.HasKey(t => t.Id);

        builder.HasIndex(t => t.PlateNumber).IsUnique();

        builder.Property(t => t.PlateNumber)
               .IsRequired()
               .HasMaxLength(30);

        builder.Property(t => t.Model)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(t => t.CapacityTons)
               .IsRequired();

        builder.Property(t => t.Status)
               .HasConversion<string>()
               .IsRequired();

        builder.Property(t => t.PhotoUrl)
               .HasMaxLength(500);

        
    }
}