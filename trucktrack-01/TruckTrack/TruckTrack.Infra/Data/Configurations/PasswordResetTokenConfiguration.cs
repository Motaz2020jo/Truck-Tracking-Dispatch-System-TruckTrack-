using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TruckTrack.Core.Entities;

namespace TruckTrack.Infra.Data.Configurations; 

public class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens", t =>
        {
            t.HasCheckConstraint(
                "CK_PasswordResetTokens_ExpiresAfterCreated",
                "\"ExpiresAtUtc\" > \"CreatedAtUtc\"");

            t.HasCheckConstraint(
                "CK_PasswordResetTokens_UsedAfterCreated",
                "\"UsedAtUtc\" IS NULL OR \"UsedAtUtc\" >= \"CreatedAtUtc\"");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TokenHash)
            .IsRequired()
            .HasMaxLength(64); // hex 264 characters for SHA-256


        builder.Property(t => t.CreatedAtUtc)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(t => t.ExpiresAtUtc)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(t => t.UsedAtUtc)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(t => t.TokenHash)
            .IsUnique();

        builder.HasIndex(t => new { t.UserId, t.UsedAtUtc });

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}