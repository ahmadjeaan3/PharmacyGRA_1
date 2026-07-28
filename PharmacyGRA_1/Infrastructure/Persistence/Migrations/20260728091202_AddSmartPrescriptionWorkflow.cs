using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSmartPrescriptionWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrescriptionOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacyProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    WarningsSerialized = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    MatchPercentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    ReservedUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PickupCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CollectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoseRemindersEnabled = table.Column<bool>(type: "bit", nullable: false),
                    RefillReminderEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionOrders_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionOrders_Pharmacies_PharmacyProfileId",
                        column: x => x.PharmacyProfileId,
                        principalTable: "Pharmacies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationReminders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrescriptionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MedicineName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DosageInstructions = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReminderTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RefillDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationReminders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicationReminders_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationReminders_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationReminders_PrescriptionOrders_PrescriptionOrderId",
                        column: x => x.PrescriptionOrderId,
                        principalTable: "PrescriptionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionOrderItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrescriptionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExtractedName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DosageInstructions = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    ReservedQuantity = table.Column<int>(type: "int", nullable: false),
                    ExtractionConfidence = table.Column<decimal>(type: "decimal(5,4)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrescriptionOrderItems_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionOrderItems_PrescriptionOrders_PrescriptionOrderId",
                        column: x => x.PrescriptionOrderId,
                        principalTable: "PrescriptionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationReminders_MedicineId",
                table: "MedicationReminders",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationReminders_PrescriptionOrderId",
                table: "MedicationReminders",
                column: "PrescriptionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationReminders_UserId_IsActive_RefillDueAtUtc",
                table: "MedicationReminders",
                columns: new[] { "UserId", "IsActive", "RefillDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionOrderItems_MedicineId",
                table: "PrescriptionOrderItems",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionOrderItems_PrescriptionOrderId",
                table: "PrescriptionOrderItems",
                column: "PrescriptionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionOrders_PharmacyProfileId_Status",
                table: "PrescriptionOrders",
                columns: new[] { "PharmacyProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionOrders_PickupCode",
                table: "PrescriptionOrders",
                column: "PickupCode");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionOrders_UserId_CreatedAtUtc",
                table: "PrescriptionOrders",
                columns: new[] { "UserId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicationReminders");

            migrationBuilder.DropTable(
                name: "PrescriptionOrderItems");

            migrationBuilder.DropTable(
                name: "PrescriptionOrders");
        }
    }
}
