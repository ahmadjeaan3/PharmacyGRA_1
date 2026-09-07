using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplyOrderBatchAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupplyOrderItemBatchAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReservedQuantity = table.Column<int>(type: "int", nullable: false),
                    DeliveredQuantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyOrderItemBatchAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyOrderItemBatchAllocations_MedicineBatches_MedicineBatchId",
                        column: x => x.MedicineBatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplyOrderItemBatchAllocations_PharmacySupplyOrderItems_PharmacySupplyOrderItemId",
                        column: x => x.PharmacySupplyOrderItemId,
                        principalTable: "PharmacySupplyOrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupplyReturnBatchAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplyReturnId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplyOrderItemBatchAllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyReturnBatchAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyReturnBatchAllocations_SupplyOrderItemBatchAllocations_SupplyOrderItemBatchAllocationId",
                        column: x => x.SupplyOrderItemBatchAllocationId,
                        principalTable: "SupplyOrderItemBatchAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplyReturnBatchAllocations_SupplyReturns_SupplyReturnId",
                        column: x => x.SupplyReturnId,
                        principalTable: "SupplyReturns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplyOrderItemBatchAllocations_MedicineBatchId",
                table: "SupplyOrderItemBatchAllocations",
                column: "MedicineBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplyOrderItemBatchAllocations_PharmacySupplyOrderItemId_MedicineBatchId",
                table: "SupplyOrderItemBatchAllocations",
                columns: new[] { "PharmacySupplyOrderItemId", "MedicineBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplyReturnBatchAllocations_SupplyOrderItemBatchAllocationId",
                table: "SupplyReturnBatchAllocations",
                column: "SupplyOrderItemBatchAllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplyReturnBatchAllocations_SupplyReturnId_SupplyOrderItemBatchAllocationId",
                table: "SupplyReturnBatchAllocations",
                columns: new[] { "SupplyReturnId", "SupplyOrderItemBatchAllocationId" },
                unique: true);

            // Preserve legacy orders that were linked directly to a single batch.
            // New orders use one order item with one-or-more allocation rows.
            migrationBuilder.Sql("""
                INSERT INTO [SupplyOrderItemBatchAllocations]
                    ([Id], [PharmacySupplyOrderItemId], [MedicineBatchId], [ReservedQuantity],
                     [DeliveredQuantity], [UnitPrice], [CreatedAtUtc])
                SELECT NEWID(), item.[Id], item.[MedicineBatchId],
                       CASE
                           WHEN orders.[Status] IN ('Rejected', 'Cancelled', 'Delivered') THEN 0
                           ELSE item.[ApprovedQuantity]
                       END,
                       item.[DeliveredQuantity], item.[UnitPrice], item.[CreatedAtUtc]
                FROM [PharmacySupplyOrderItems] AS item
                INNER JOIN [PharmacySupplyOrders] AS orders
                    ON orders.[Id] = item.[PharmacySupplyOrderId]
                WHERE item.[MedicineBatchId] IS NOT NULL;
                """);

            // Every legacy return belonged to the item's single legacy batch.
            migrationBuilder.Sql("""
                INSERT INTO [SupplyReturnBatchAllocations]
                    ([Id], [SupplyReturnId], [SupplyOrderItemBatchAllocationId], [Quantity], [CreatedAtUtc])
                SELECT NEWID(), returns.[Id], allocation.[Id], returns.[Quantity], returns.[CreatedAtUtc]
                FROM [SupplyReturns] AS returns
                INNER JOIN [SupplyOrderItemBatchAllocations] AS allocation
                    ON allocation.[PharmacySupplyOrderItemId] = returns.[PharmacySupplyOrderItemId];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplyReturnBatchAllocations");

            migrationBuilder.DropTable(
                name: "SupplyOrderItemBatchAllocations");
        }
    }
}
