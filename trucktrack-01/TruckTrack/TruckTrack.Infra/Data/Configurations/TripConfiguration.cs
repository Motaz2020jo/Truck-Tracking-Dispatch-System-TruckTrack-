using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.HasIndex(t => t.Reference).IsUnique();
        builder.HasIndex(t => t.TrackingToken).IsUnique();
        builder.Property(t => t.Status).HasConversion<string>();

        builder.HasOne(t => t.Customer)
               .WithMany(c => c.Trips)
               .HasForeignKey(t => t.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Truck)
               .WithMany(tr => tr.Trips)
               .HasForeignKey(t => t.TruckId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Driver)
               .WithMany(u => u.DrivenTrips)
               .HasForeignKey(t => t.DriverId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}