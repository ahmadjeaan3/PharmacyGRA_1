using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineRequestWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadyForPickupAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestCode",
                table: "MedicineRequests",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "SeenAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AcceptedAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "ReadyForPickupAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "RequestCode",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "SeenAtUtc",
                table: "MedicineRequests");
        }
    }
}
