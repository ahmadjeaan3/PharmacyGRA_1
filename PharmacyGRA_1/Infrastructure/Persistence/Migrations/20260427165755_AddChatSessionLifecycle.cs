using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChatSessionLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_UserId",
                table: "ChatSessions");

            migrationBuilder.AddColumn<DateTime?>(
                name: "LastActivityAtUtc",
                table: "ChatSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndedAtUtc",
                table: "ChatSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql("UPDATE [ChatSessions] SET [LastActivityAtUtc] = [CreatedAtUtc] WHERE [LastActivityAtUtc] IS NULL;");
            migrationBuilder.Sql("UPDATE [ChatSessions] SET [EndedAtUtc] = [CreatedAtUtc] WHERE [IsClosed] = 1 AND [EndedAtUtc] IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastActivityAtUtc",
                table: "ChatSessions",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "IsClosed",
                table: "ChatSessions");

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_UserId_LastActivityAtUtc",
                table: "ChatSessions",
                columns: new[] { "UserId", "LastActivityAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_UserId_LastActivityAtUtc",
                table: "ChatSessions");

            migrationBuilder.AddColumn<bool>(
                name: "IsClosed",
                table: "ChatSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE [ChatSessions] SET [IsClosed] = 1 WHERE [EndedAtUtc] IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "EndedAtUtc",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "LastActivityAtUtc",
                table: "ChatSessions");

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_UserId",
                table: "ChatSessions",
                column: "UserId");
        }
    }
}
