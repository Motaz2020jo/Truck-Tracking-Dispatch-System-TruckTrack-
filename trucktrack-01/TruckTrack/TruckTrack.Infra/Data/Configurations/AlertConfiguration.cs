using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations;

public class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.Property(a => a.Type).HasConversion<string>();
        builder.Property(a => a.Status).HasConversion<string>();

        builder.Property(a => a.ResolutionNote).HasMaxLength(500).IsRequired(false);

        builder.HasOne(a => a.Trip)
               .WithMany(t => t.Alerts)
               .HasForeignKey(a => a.TripId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.HandledBy)
               .WithMany(u => u.HandledAlerts)
               .HasForeignKey(a => a.HandledById)
               .OnDelete(DeleteBehavior.Restrict);
    }
}