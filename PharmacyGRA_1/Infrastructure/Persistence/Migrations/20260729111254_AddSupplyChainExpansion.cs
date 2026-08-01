using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplyChainExpansion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Warehouses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LicenseNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: true),
                    Longitude = table.Column<double>(type: "float", nullable: true),
                    MinimumOrderAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Warehouses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Warehouses_AspNetUsers_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicineBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QuantityAvailable = table.Column<int>(type: "int", nullable: false),
                    QuantityReserved = table.Column<int>(type: "int", nullable: false),
                    PurchasePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    WholesalePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ProductionDateUtc = table.Column<DateTime>(type: "date", nullable: true),
                    ExpiryDateUtc = table.Column<DateTime>(type: "date", nullable: false),
                    StorageLocation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineBatches_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineBatches_Warehouses_WarehouseProfileId",
                        column: x => x.WarehouseProfileId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PharmacySupplyOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacyProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PharmacyNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    WarehouseNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DeliveryFee = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacySupplyOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PharmacySupplyOrders_Pharmacies_PharmacyProfileId",
                        column: x => x.PharmacyProfileId,
                        principalTable: "Pharmacies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacySupplyOrders_Warehouses_WarehouseProfileId",
                        column: x => x.WarehouseProfileId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WarehouseRepresentatives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AppUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    VehiclePlateNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarehouseRepresentatives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WarehouseRepresentatives_AspNetUsers_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarehouseRepresentatives_Warehouses_WarehouseProfileId",
                        column: x => x.WarehouseProfileId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicineRecalls",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WarehouseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    InitiatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineRecalls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineRecalls_MedicineBatches_MedicineBatchId",
                        column: x => x.MedicineBatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineRecalls_Warehouses_WarehouseProfileId",
                        column: x => x.WarehouseProfileId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PharmacySupplyOrderItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    ApprovedQuantity = table.Column<int>(type: "int", nullable: false),
                    DeliveredQuantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacySupplyOrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PharmacySupplyOrderItems_MedicineBatches_MedicineBatchId",
                        column: x => x.MedicineBatchId,
                        principalTable: "MedicineBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacySupplyOrderItems_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PharmacySupplyOrderItems_PharmacySupplyOrders_PharmacySupplyOrderId",
                        column: x => x.PharmacySupplyOrderId,
                        principalTable: "PharmacySupplyOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryShipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RepresentativeProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ShipmentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PickupQrToken = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PackageCount = table.Column<int>(type: "int", nullable: false),
                    DispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryProofNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryShipments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryShipments_PharmacySupplyOrders_PharmacySupplyOrderId",
                        column: x => x.PharmacySupplyOrderId,
                        principalTable: "PharmacySupplyOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryShipments_WarehouseRepresentatives_RepresentativeProfileId",
                        column: x => x.RepresentativeProfileId,
                        principalTable: "WarehouseRepresentatives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplyReturns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PharmacySupplyOrderItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyReturns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplyReturns_PharmacySupplyOrderItems_PharmacySupplyOrderItemId",
                        column: x => x.PharmacySupplyOrderItemId,
                        principalTable: "PharmacySupplyOrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupplyReturns_PharmacySupplyOrders_PharmacySupplyOrderId",
                        column: x => x.PharmacySupplyOrderId,
                        principalTable: "PharmacySupplyOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DeliveryTrackingEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeliveryShipmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Latitude = table.Column<double>(type: "float", nullable: true),
                    Longitude = table.Column<double>(type: "float", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryTrackingEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryTrackingEvents_DeliveryShipments_DeliveryShipmentId",
                        column: x => x.DeliveryShipmentId,
                        principalTable: "DeliveryShipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShipments_PharmacySupplyOrderId",
                table: "DeliveryShipments",
                column: "PharmacySupplyOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShipments_PickupQrToken",
                table: "DeliveryShipments",
                column: "PickupQrToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShipments_RepresentativeProfileId",
                table: "DeliveryShipments",
                column: "RepresentativeProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryShipments_ShipmentCode",
                table: "DeliveryShipments",
                column: "ShipmentCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryTrackingEvents_DeliveryShipmentId_CreatedAtUtc",
                table: "DeliveryTrackingEvents",
                columns: new[] { "DeliveryShipmentId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_MedicineId",
                table: "MedicineBatches",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_WarehouseProfileId_ExpiryDateUtc_IsActive",
                table: "MedicineBatches",
                columns: new[] { "WarehouseProfileId", "ExpiryDateUtc", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineBatches_WarehouseProfileId_MedicineId_BatchNumber",
                table: "MedicineBatches",
                columns: new[] { "WarehouseProfileId", "MedicineId", "BatchNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineRecalls_MedicineBatchId",
                table: "MedicineRecalls",
                column: "MedicineBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineRecalls_WarehouseProfileId_Status_CreatedAtUtc",
                table: "MedicineRecalls",
                columns: new[] { "WarehouseProfileId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrderItems_MedicineBatchId",
                table: "PharmacySupplyOrderItems",
                column: "MedicineBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrderItems_MedicineId",
                table: "PharmacySupplyOrderItems",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrderItems_PharmacySupplyOrderId",
                table: "PharmacySupplyOrderItems",
                column: "PharmacySupplyOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrders_OrderCode",
                table: "PharmacySupplyOrders",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrders_PharmacyProfileId_CreatedAtUtc",
                table: "PharmacySupplyOrders",
                columns: new[] { "PharmacyProfileId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PharmacySupplyOrders_WarehouseProfileId_Status_CreatedAtUtc",
                table: "PharmacySupplyOrders",
                columns: new[] { "WarehouseProfileId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplyReturns_PharmacySupplyOrderId",
                table: "SupplyReturns",
                column: "PharmacySupplyOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplyReturns_PharmacySupplyOrderItemId",
                table: "SupplyReturns",
                column: "PharmacySupplyOrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseRepresentatives_AppUserId",
                table: "WarehouseRepresentatives",
                column: "AppUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WarehouseRepresentatives_WarehouseProfileId_EmployeeCode",
                table: "WarehouseRepresentatives",
                columns: new[] { "WarehouseProfileId", "EmployeeCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_AppUserId",
                table: "Warehouses",
                column: "AppUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_IsApproved_City",
                table: "Warehouses",
                columns: new[] { "IsApproved", "City" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliveryTrackingEvents");

            migrationBuilder.DropTable(
                name: "MedicineRecalls");

            migrationBuilder.DropTable(
                name: "SupplyReturns");

            migrationBuilder.DropTable(
                name: "DeliveryShipments");

            migrationBuilder.DropTable(
                name: "PharmacySupplyOrderItems");

            migrationBuilder.DropTable(
                name: "WarehouseRepresentatives");

            migrationBuilder.DropTable(
                name: "MedicineBatches");

            migrationBuilder.DropTable(
                name: "PharmacySupplyOrders");

            migrationBuilder.DropTable(
                name: "Warehouses");
        }
    }
}
