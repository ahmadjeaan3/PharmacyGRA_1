using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestUrgentMedicineRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "SosAlerts",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "GuestArea",
                table: "SosAlerts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestFullName",
                table: "SosAlerts",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestPhoneNumber",
                table: "SosAlerts",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicAccessTokenHash",
                table: "SosAlerts",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicReferenceCode",
                table: "SosAlerts",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SosAlerts_PublicAccessTokenHash",
                table: "SosAlerts",
                column: "PublicAccessTokenHash",
                unique: true,
                filter: "[PublicAccessTokenHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SosAlerts_PublicReferenceCode",
                table: "SosAlerts",
                column: "PublicReferenceCode",
                unique: true,
                filter: "[PublicReferenceCode] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SosAlerts_PublicAccessTokenHash",
                table: "SosAlerts");

            migrationBuilder.DropIndex(
                name: "IX_SosAlerts_PublicReferenceCode",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "GuestArea",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "GuestFullName",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "GuestPhoneNumber",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "PublicAccessTokenHash",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "PublicReferenceCode",
                table: "SosAlerts");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "SosAlerts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
