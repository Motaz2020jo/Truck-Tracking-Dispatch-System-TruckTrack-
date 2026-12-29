using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using TruckTrack.Infra.Data;

#nullable disable

namespace TruckTrack.Infra.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261210200000_AddAuditLogs")]
partial class AddAuditLogs
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.15")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);
        modelBuilder.Entity("TruckTrack.Core.Entities.AuditLog", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("integer");
            NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));
            b.Property<string>("Action").IsRequired().HasColumnType("text");
            b.Property<string>("Details").HasColumnType("text");
            b.Property<int>("EntityId").HasColumnType("integer");
            b.Property<string>("EntityName").IsRequired().HasColumnType("text");
            b.Property<DateTime>("Timestamp").HasColumnType("timestamp with time zone");
            b.Property<int>("UserId").HasColumnType("integer");
            b.HasKey("Id");
            b.HasIndex("Timestamp");
            b.HasIndex("UserId", "Action", "Timestamp");
            b.ToTable("AuditLogs");
        });
    }
}
