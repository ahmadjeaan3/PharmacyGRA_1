using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PharmacyDbContext))]
[Migration("20260722233231_MakeWorkingHourTimesNullable")]
public partial class MakeWorkingHourTimesNullable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<TimeSpan>(name: "OpenAt", table: "WorkingHours", type: "time", nullable: true, oldClrType: typeof(TimeSpan), oldType: "time");
        migrationBuilder.AlterColumn<TimeSpan>(name: "CloseAt", table: "WorkingHours", type: "time", nullable: true, oldClrType: typeof(TimeSpan), oldType: "time");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<TimeSpan>(name: "OpenAt", table: "WorkingHours", type: "time", nullable: false, defaultValue: TimeSpan.Zero, oldClrType: typeof(TimeSpan), oldType: "time", oldNullable: true);
        migrationBuilder.AlterColumn<TimeSpan>(name: "CloseAt", table: "WorkingHours", type: "time", nullable: false, defaultValue: TimeSpan.Zero, oldClrType: typeof(TimeSpan), oldType: "time", oldNullable: true);
    }
}
