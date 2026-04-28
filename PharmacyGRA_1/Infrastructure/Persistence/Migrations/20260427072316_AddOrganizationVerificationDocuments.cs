using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationVerificationDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VerificationNotes",
                table: "Organizations",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationStatus",
                table: "Organizations",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "VerificationSubmittedAtUtc",
                table: "Organizations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAtUtc",
                table: "Organizations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrganizationVerificationDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RelativePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationVerificationDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationVerificationDocuments_AspNetUsers_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrganizationVerificationDocuments_Organizations_OrganizationProfileId",
                        column: x => x.OrganizationProfileId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_VerificationStatus",
                table: "Organizations",
                column: "VerificationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationVerificationDocuments_OrganizationProfileId_DocumentType_IsActive",
                table: "OrganizationVerificationDocuments",
                columns: new[] { "OrganizationProfileId", "DocumentType", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationVerificationDocuments_UploadedByUserId",
                table: "OrganizationVerificationDocuments",
                column: "UploadedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizationVerificationDocuments");

            migrationBuilder.DropIndex(
                name: "IX_Organizations_VerificationStatus",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "VerificationNotes",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "VerificationSubmittedAtUtc",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "VerifiedAtUtc",
                table: "Organizations");
        }
    }
}
