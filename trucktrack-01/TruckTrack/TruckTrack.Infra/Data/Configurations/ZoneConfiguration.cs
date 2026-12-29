using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.Property(z => z.Name)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(z => z.Type)
               .HasConversion<string>();

        builder.HasOne(z => z.Customer)
               .WithMany(c => c.Zones)
               .HasForeignKey(z => z.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(z => !z.IsDeleted);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_Zone_CustomerId_By_Type",
                "(\"Type\" = 'Delivery' AND \"CustomerId\" IS NOT NULL) OR (\"Type\" <> 'Delivery' AND \"CustomerId\" IS NULL)"
            );

            t.HasCheckConstraint(
                "CK_Zone_Valid_Coordinates",
                "\"Latitude\" BETWEEN -90 AND 90 AND \"Longitude\" BETWEEN -180 AND 180 AND \"RadiusMeters\" > 0"
            );
        });
    }
}