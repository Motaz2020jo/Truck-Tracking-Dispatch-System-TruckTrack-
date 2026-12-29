using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TruckTrack.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddPodUploadHistoryAndVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LatestPodAttemptNumber",
                table: "TripStops",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PodReuploadRequestedAt",
                table: "TripStops",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PodVerificationNotes",
                table: "TripStops",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PodVerificationStatus",
                table: "TripStops",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PodVerifiedAt",
                table: "TripStops",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PodUploadHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TripStopId = table.Column<int>(type: "integer", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    PhotoUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SubmittedReceiverName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    UploadedByUserId = table.Column<int>(type: "integer", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VerificationStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsClearImage = table.Column<bool>(type: "boolean", nullable: true),
                    IsDeliveryRelated = table.Column<bool>(type: "boolean", nullable: true),
                    HasPackageOrSlip = table.Column<bool>(type: "boolean", nullable: true),
                    ExtractedReceiverName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ExtractedDate = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    NameMatch = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DateMatch = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Confidence = table.Column<double>(type: "double precision", nullable: true),
                    VerificationReasonsJson = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReuploadRequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReuploadRequestedByUserId = table.Column<int>(type: "integer", nullable: true),
                    ReuploadRequestNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PodUploadHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PodUploadHistories_TripStops_TripStopId",
                        column: x => x.TripStopId,
                        principalTable: "TripStops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PodUploadHistories_Users_ReuploadRequestedByUserId",
                        column: x => x.ReuploadRequestedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PodUploadHistories_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PodUploadHistories_ReuploadRequestedByUserId",
                table: "PodUploadHistories",
                column: "ReuploadRequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PodUploadHistories_TripStopId_AttemptNumber",
                table: "PodUploadHistories",
                columns: new[] { "TripStopId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PodUploadHistories_UploadedByUserId",
                table: "PodUploadHistories",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PodUploadHistories_VerificationStatus",
                table: "PodUploadHistories",
                column: "VerificationStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PodUploadHistories");

            migrationBuilder.DropColumn(
                name: "LatestPodAttemptNumber",
                table: "TripStops");

            migrationBuilder.DropColumn(
                name: "PodReuploadRequestedAt",
                table: "TripStops");

            migrationBuilder.DropColumn(
                name: "PodVerificationNotes",
                table: "TripStops");

            migrationBuilder.DropColumn(
                name: "PodVerificationStatus",
                table: "TripStops");

            migrationBuilder.DropColumn(
                name: "PodVerifiedAt",
                table: "TripStops");
        }
    }
}
