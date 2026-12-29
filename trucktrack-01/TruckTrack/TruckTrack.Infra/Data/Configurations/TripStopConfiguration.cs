using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class TripStopConfiguration : IEntityTypeConfiguration<TripStop>
{
    public void Configure(EntityTypeBuilder<TripStop> builder)
    {
        builder.HasOne(ts => ts.Trip)
               .WithMany(t => t.Stops)
               .HasForeignKey(ts => ts.TripId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ts => ts.Zone)
               .WithMany(z => z.TripStops)
               .HasForeignKey(ts => ts.ZoneId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.PodVerificationStatus)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.PodVerificationNotes)
            .HasMaxLength(2000);
    }
}