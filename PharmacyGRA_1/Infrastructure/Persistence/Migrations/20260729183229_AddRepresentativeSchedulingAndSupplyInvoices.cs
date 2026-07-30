using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRepresentativeSchedulingAndSupplyInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AvailabilityChangedAtUtc",
                table: "WarehouseRepresentatives",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AvailabilityNote",
                table: "WarehouseRepresentatives",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEnabled",
                table: "WarehouseRepresentatives",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ShiftEnd",
                table: "WarehouseRepresentatives",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ShiftStart",
                table: "WarehouseRepresentatives",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkingDays",
                table: "WarehouseRepresentatives",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "SupplyInvoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaymentStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WarehouseNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PharmacyNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyInvoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyInvoices_PharmacySupplyOrders_PharmacySupplyOrderId",
                        column: x => x.PharmacySupplyOrderId,
                        principalTable: "PharmacySupplyOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupplyPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplyInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyPayments_SupplyInvoices_SupplyInvoiceId",
                        column: x => x.SupplyInvoiceId,
                        principalTable: "SupplyInvoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplyInvoices_InvoiceNumber",
                table: "SupplyInvoices",
                column: "InvoiceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyInvoices_PaymentStatus_DueAtUtc",
                table: "SupplyInvoices",
                columns: new[] { "PaymentStatus", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplyInvoices_PharmacySupplyOrderId",
                table: "SupplyInvoices",
                column: "PharmacySupplyOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyPayments_SupplyInvoiceId_PaidAtUtc",
                table: "SupplyPayments",
                columns: new[] { "SupplyInvoiceId", "PaidAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplyPayments");

            migrationBuilder.DropTable(
                name: "SupplyInvoices");

            migrationBuilder.DropColumn(
                name: "AvailabilityChangedAtUtc",
                table: "WarehouseRepresentatives");

            migrationBuilder.DropColumn(
                name: "AvailabilityNote",
                table: "WarehouseRepresentatives");

            migrationBuilder.DropColumn(
                name: "IsEnabled",
                table: "WarehouseRepresentatives");

            migrationBuilder.DropColumn(
                name: "ShiftEnd",
                table: "WarehouseRepresentatives");

            migrationBuilder.DropColumn(
                name: "ShiftStart",
                table: "WarehouseRepresentatives");

            migrationBuilder.DropColumn(
                name: "WorkingDays",
                table: "WarehouseRepresentatives");
        }
    }
}
