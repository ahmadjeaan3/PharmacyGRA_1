using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineRequestMedicalProfileConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "MedicalProfileSharedAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShareMedicalProfileWithPharmacy",
                table: "MedicineRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MedicalProfileSharedAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "ShareMedicalProfileWithPharmacy",
                table: "MedicineRequests");
        }
    }
}
