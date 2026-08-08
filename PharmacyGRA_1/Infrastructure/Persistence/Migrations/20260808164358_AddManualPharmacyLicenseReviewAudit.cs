using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddManualPharmacyLicenseReviewAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ManualReviewNote",
                table: "PharmacyLicenseVerifications",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ManuallyReviewedAtUtc",
                table: "PharmacyLicenseVerifications",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ManualReviewNote",
                table: "PharmacyLicenseVerifications");

            migrationBuilder.DropColumn(
                name: "ManuallyReviewedAtUtc",
                table: "PharmacyLicenseVerifications");
        }
    }
}
