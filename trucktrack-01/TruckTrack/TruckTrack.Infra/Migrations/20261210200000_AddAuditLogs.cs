using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckTrack.Infra.Migrations;

public partial class AddAuditLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false).Annotation("Npgsql:ValueGenerationStrategy", Npgsql.EntityFrameworkCore.PostgreSQL.Metadata.NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<int>(type: "integer", nullable: false),
                Action = table.Column<string>(type: "text", nullable: false),
                EntityName = table.Column<string>(type: "text", nullable: false),
                EntityId = table.Column<int>(type: "integer", nullable: false),
                Details = table.Column<string>(type: "text", nullable: true),
                Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AuditLogs", x => x.Id));

        migrationBuilder.CreateIndex(name: "IX_AuditLogs_Timestamp", table: "AuditLogs", column: "Timestamp");
        migrationBuilder.CreateIndex(name: "IX_AuditLogs_UserId_Action_Timestamp", table: "AuditLogs", columns: new[] { "UserId", "Action", "Timestamp" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AuditLogs");
    }
}
