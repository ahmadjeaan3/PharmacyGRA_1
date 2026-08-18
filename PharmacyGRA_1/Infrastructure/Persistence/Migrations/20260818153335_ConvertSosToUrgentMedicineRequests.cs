using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConvertSosToUrgentMedicineRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HandledByName",
                table: "SosAlerts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedicineName",
                table: "SosAlerts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "SosAlertRecipients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SosAlertId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SosAlertRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SosAlertRecipients_SosAlerts_SosAlertId",
                        column: x => x.SosAlertId,
                        principalTable: "SosAlerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SosAlertRecipients_RecipientUserId",
                table: "SosAlertRecipients",
                column: "RecipientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SosAlertRecipients_SosAlertId_RecipientUserId",
                table: "SosAlertRecipients",
                columns: new[] { "SosAlertId", "RecipientUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SosAlertRecipients");

            migrationBuilder.DropColumn(
                name: "HandledByName",
                table: "SosAlerts");

            migrationBuilder.DropColumn(
                name: "MedicineName",
                table: "SosAlerts");
        }
    }
}
