using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations;

public partial class AddHomeTickerItems : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "HomeTickerItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                PharmacyProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                EndsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HomeTickerItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_HomeTickerItems_Pharmacies_PharmacyProfileId",
                    column: x => x.PharmacyProfileId,
                    principalTable: "Pharmacies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HomeTickerItems_IsActive_SortOrder",
            table: "HomeTickerItems",
            columns: new[] { "IsActive", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_HomeTickerItems_PharmacyProfileId",
            table: "HomeTickerItems",
            column: "PharmacyProfileId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "HomeTickerItems");
    }
}
