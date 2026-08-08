using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomePageVisitorStatistics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HomePageVisitors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitorHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    LastVisitedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VisitCount = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomePageVisitors", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HomePageVisitors_LastVisitedAtUtc",
                table: "HomePageVisitors",
                column: "LastVisitedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_HomePageVisitors_VisitorHash",
                table: "HomePageVisitors",
                column: "VisitorHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HomePageVisitors");
        }
    }
}
