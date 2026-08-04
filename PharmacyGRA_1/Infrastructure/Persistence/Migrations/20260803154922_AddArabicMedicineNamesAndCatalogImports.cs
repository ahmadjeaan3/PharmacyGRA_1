using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddArabicMedicineNamesAndCatalogImports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArabicName",
                table: "Medicines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArabicNameNormalized",
                table: "Medicines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArabicScientificName",
                table: "Medicines",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArabicScientificNameNormalized",
                table: "Medicines",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MedicineAliases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NormalizedValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    AliasType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineAliases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineAliases_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicineCatalogImports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ImportedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    SourceSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SourceSheetName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    RowsRead = table.Column<int>(type: "int", nullable: false),
                    DistinctRows = table.Column<int>(type: "int", nullable: false),
                    InsertedCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedCount = table.Column<int>(type: "int", nullable: false),
                    UnchangedCount = table.Column<int>(type: "int", nullable: false),
                    AmbiguousDuplicateCount = table.Column<int>(type: "int", nullable: false),
                    ArabicNamesImportedCount = table.Column<int>(type: "int", nullable: false),
                    AliasesImportedCount = table.Column<int>(type: "int", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineCatalogImports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Medicines_ArabicNameNormalized",
                table: "Medicines",
                column: "ArabicNameNormalized");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAliases_MedicineId_Language_NormalizedValue",
                table: "MedicineAliases",
                columns: new[] { "MedicineId", "Language", "NormalizedValue" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAliases_NormalizedValue",
                table: "MedicineAliases",
                column: "NormalizedValue");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineCatalogImports_CompletedAtUtc",
                table: "MedicineCatalogImports",
                column: "CompletedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineCatalogImports_SourceSha256",
                table: "MedicineCatalogImports",
                column: "SourceSha256",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicineAliases");

            migrationBuilder.DropTable(
                name: "MedicineCatalogImports");

            migrationBuilder.DropIndex(
                name: "IX_Medicines_ArabicNameNormalized",
                table: "Medicines");

            migrationBuilder.DropColumn(
                name: "ArabicName",
                table: "Medicines");

            migrationBuilder.DropColumn(
                name: "ArabicNameNormalized",
                table: "Medicines");

            migrationBuilder.DropColumn(
                name: "ArabicScientificName",
                table: "Medicines");

            migrationBuilder.DropColumn(
                name: "ArabicScientificNameNormalized",
                table: "Medicines");
        }
    }
}
