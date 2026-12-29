using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class LocationPingConfiguration : IEntityTypeConfiguration<LocationPing>
{
    public void Configure(EntityTypeBuilder<LocationPing> builder)
    {
        builder.HasIndex(lp => new { lp.TripId, lp.RecordedAt });

        builder.HasOne(lp => lp.Trip)
               .WithMany(t => t.LocationPings)
               .HasForeignKey(lp => lp.TripId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}