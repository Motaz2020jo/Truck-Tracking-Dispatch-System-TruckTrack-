using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TruckTrack.Infra.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_AuditLogs_Timestamp"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_AuditLogs_UserId_Action_Timestamp"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_Action_Timestamp",
                table: "AuditLogs",
                columns: new[] { "UserId", "Action", "Timestamp" });
        }
    }
}
