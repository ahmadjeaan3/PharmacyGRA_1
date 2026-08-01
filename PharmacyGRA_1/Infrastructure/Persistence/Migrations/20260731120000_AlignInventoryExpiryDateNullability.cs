using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PharmacyProjectGRA.Infrastructure.Persistence;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations;

/// <summary>
/// Aligns the physical database with the nullable inventory expiry date that is
/// already defined by the domain model, API contract, and EF model snapshot.
/// </summary>
[DbContext(typeof(PharmacyDbContext))]
[Migration("20260731120000_AlignInventoryExpiryDateNullability")]
public sealed class AlignInventoryExpiryDateNullability : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<DateTime>(
            name: "ExpiryDate",
            table: "InventoryItems",
            type: "date",
            nullable: true,
            oldClrType: typeof(DateTime),
            oldType: "date");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE [InventoryItems]
            SET [ExpiryDate] = CONVERT(date, SYSUTCDATETIME())
            WHERE [ExpiryDate] IS NULL;
            """);

        migrationBuilder.AlterColumn<DateTime>(
            name: "ExpiryDate",
            table: "InventoryItems",
            type: "date",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "date",
            oldNullable: true);
    }
}
