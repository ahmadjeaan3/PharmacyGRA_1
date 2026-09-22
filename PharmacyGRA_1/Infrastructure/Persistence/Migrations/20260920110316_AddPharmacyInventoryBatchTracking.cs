using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPharmacyInventoryBatchTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PharmacyInventoryBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacyProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplyOrderItemBatchAllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpiryDateUtc = table.Column<DateTime>(type: "date", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacyInventoryBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PharmacyInventoryBatches_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacyInventoryBatches_Pharmacies_PharmacyProfileId",
                        column: x => x.PharmacyProfileId,
                        principalTable: "Pharmacies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacyInventoryBatches_SupplyOrderItemBatchAllocations_SupplyOrderItemBatchAllocationId",
                        column: x => x.SupplyOrderItemBatchAllocationId,
                        principalTable: "SupplyOrderItemBatchAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyInventoryBatches_MedicineId",
                table: "PharmacyInventoryBatches",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyInventoryBatches_PharmacyProfileId_MedicineId_ExpiryDateUtc",
                table: "PharmacyInventoryBatches",
                columns: new[] { "PharmacyProfileId", "MedicineId", "ExpiryDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyInventoryBatches_SupplyOrderItemBatchAllocationId",
                table: "PharmacyInventoryBatches",
                column: "SupplyOrderItemBatchAllocationId",
                unique: true);

            // Preserve batch traceability for orders that were delivered before this migration.
            // Completed returns are deducted so the new ledger starts with the actual remaining quantity.
            migrationBuilder.Sql("""
                INSERT INTO [PharmacyInventoryBatches]
                    ([Id], [PharmacyProfileId], [MedicineId], [SupplyOrderItemBatchAllocationId],
                     [BatchNumber], [Quantity], [UnitCost], [ExpiryDateUtc], [ReceivedAtUtc], [CreatedAtUtc])
                SELECT NEWID(), orders.[PharmacyProfileId], items.[MedicineId], allocation.[Id],
                       batch.[BatchNumber], allocation.[DeliveredQuantity] - ISNULL(returned.[Quantity], 0),
                       allocation.[UnitPrice], batch.[ExpiryDateUtc],
                       COALESCE(orders.[DeliveredAtUtc], allocation.[CreatedAtUtc]),
                       COALESCE(orders.[DeliveredAtUtc], allocation.[CreatedAtUtc])
                FROM [SupplyOrderItemBatchAllocations] AS allocation
                INNER JOIN [PharmacySupplyOrderItems] AS items
                    ON items.[Id] = allocation.[PharmacySupplyOrderItemId]
                INNER JOIN [PharmacySupplyOrders] AS orders
                    ON orders.[Id] = items.[PharmacySupplyOrderId]
                INNER JOIN [MedicineBatches] AS batch
                    ON batch.[Id] = allocation.[MedicineBatchId]
                OUTER APPLY (
                    SELECT SUM(returnAllocation.[Quantity]) AS [Quantity]
                    FROM [SupplyReturnBatchAllocations] AS returnAllocation
                    INNER JOIN [SupplyReturns] AS supplyReturn
                        ON supplyReturn.[Id] = returnAllocation.[SupplyReturnId]
                    WHERE returnAllocation.[SupplyOrderItemBatchAllocationId] = allocation.[Id]
                      AND supplyReturn.[Status] = 'Completed'
                ) AS returned
                WHERE allocation.[DeliveredQuantity] > ISNULL(returned.[Quantity], 0);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PharmacyInventoryBatches");
        }
    }
}
