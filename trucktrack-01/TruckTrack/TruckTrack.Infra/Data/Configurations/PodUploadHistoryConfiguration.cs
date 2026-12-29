using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Configurations;

public class PodUploadHistoryConfiguration : IEntityTypeConfiguration<PodUploadHistory>
{
    public void Configure(EntityTypeBuilder<PodUploadHistory> builder)
    {
        builder.ToTable("PodUploadHistories");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.TripStopId, x.AttemptNumber }).IsUnique();
        builder.HasIndex(x => x.VerificationStatus);

        builder.Property(x => x.PhotoUrl).IsRequired().HasMaxLength(500);
        builder.Property(x => x.SubmittedReceiverName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.ExtractedReceiverName).HasMaxLength(150);
        builder.Property(x => x.ExtractedDate).HasMaxLength(50);
        builder.Property(x => x.VerificationReasonsJson).HasMaxLength(2000);
        builder.Property(x => x.ReuploadRequestNote).HasMaxLength(500);

        builder.Property(x => x.VerificationStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.NameMatch)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.DateMatch)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(x => x.TripStop)
            .WithMany(s => s.PodUploadHistories)
            .HasForeignKey(x => x.TripStopId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.ReuploadRequestedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}