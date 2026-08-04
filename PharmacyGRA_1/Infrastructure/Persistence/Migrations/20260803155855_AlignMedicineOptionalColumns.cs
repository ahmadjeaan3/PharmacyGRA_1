using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignMedicineOptionalColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ScientificName",
                table: "Medicines",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "Manufacturer",
                table: "Medicines",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "DosageForm",
                table: "Medicines",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "PackageSize",
                table: "Medicines",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Capacity",
                table: "Medicines",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Composition",
                table: "Medicines",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Medicines] SET [ScientificName] = N'' WHERE [ScientificName] IS NULL;");
            migrationBuilder.Sql("UPDATE [Medicines] SET [Manufacturer] = N'' WHERE [Manufacturer] IS NULL;");
            migrationBuilder.Sql("UPDATE [Medicines] SET [DosageForm] = N'' WHERE [DosageForm] IS NULL;");
            migrationBuilder.Sql("UPDATE [Medicines] SET [PackageSize] = N'' WHERE [PackageSize] IS NULL;");
            migrationBuilder.Sql("UPDATE [Medicines] SET [Capacity] = N'' WHERE [Capacity] IS NULL;");
            migrationBuilder.Sql("UPDATE [Medicines] SET [Composition] = N'' WHERE [Composition] IS NULL;");

            migrationBuilder.AlterColumn<string>(name: "ScientificName", table: "Medicines", type: "nvarchar(2000)", maxLength: 2000, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(2000)", oldMaxLength: 2000, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "Manufacturer", table: "Medicines", type: "nvarchar(200)", maxLength: 200, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(200)", oldMaxLength: 200, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "DosageForm", table: "Medicines", type: "nvarchar(100)", maxLength: 100, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(100)", oldMaxLength: 100, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "PackageSize", table: "Medicines", type: "nvarchar(100)", maxLength: 100, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(100)", oldMaxLength: 100, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "Capacity", table: "Medicines", type: "nvarchar(100)", maxLength: 100, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(100)", oldMaxLength: 100, oldNullable: true);
            migrationBuilder.AlterColumn<string>(name: "Composition", table: "Medicines", type: "nvarchar(2000)", maxLength: 2000, nullable: false, oldClrType: typeof(string), oldType: "nvarchar(2000)", oldMaxLength: 2000, oldNullable: true);
        }
    }
}
