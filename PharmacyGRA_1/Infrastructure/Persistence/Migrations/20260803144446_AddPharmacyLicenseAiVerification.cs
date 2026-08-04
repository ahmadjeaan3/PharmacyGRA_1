using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPharmacyLicenseAiVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PharmacyLicenseVerifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacyProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RegisteredName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RelativePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    IsReadable = table.Column<bool>(type: "bit", nullable: true),
                    ExtractedName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ParentName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    BirthPlace = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    BirthYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    RegistryNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RegistryDate = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DecreeNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DecreeDate = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DocumentSerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OcrConfidence = table.Column<double>(type: "float", nullable: true),
                    MatchScore = table.Column<double>(type: "float", nullable: true),
                    MatchThreshold = table.Column<double>(type: "float", nullable: true),
                    IsNameMatch = table.Column<bool>(type: "bit", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AiRequestId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AiLatencyMs = table.Column<long>(type: "bigint", nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    LastAttemptAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProcessingStartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacyLicenseVerifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PharmacyLicenseVerifications_Pharmacies_PharmacyProfileId",
                        column: x => x.PharmacyProfileId,
                        principalTable: "Pharmacies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyLicenseVerifications_PharmacyProfileId_IsActive",
                table: "PharmacyLicenseVerifications",
                columns: new[] { "PharmacyProfileId", "IsActive" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyLicenseVerifications_Status_NextAttemptAtUtc",
                table: "PharmacyLicenseVerifications",
                columns: new[] { "Status", "NextAttemptAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PharmacyLicenseVerifications");
        }
    }
}
