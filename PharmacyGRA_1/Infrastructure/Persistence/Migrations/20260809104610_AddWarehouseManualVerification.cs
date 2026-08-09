using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseManualVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ManualReviewNote",
                table: "Warehouses",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ManuallyReviewedAtUtc",
                table: "Warehouses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationStatus",
                table: "Warehouses",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "PendingReview");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ManualReviewNote",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "ManuallyReviewedAtUtc",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "Warehouses");
        }
    }
}
