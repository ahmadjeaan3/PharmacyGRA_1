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
            // Some early databases already contain LastActivityAtUtc because it was
            // accidentally included in the initial migration. Keep this migration
            // safe for both those databases and databases created from the full chain.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChatSessions_UserId' AND object_id = OBJECT_ID(N'[dbo].[ChatSessions]'))
                    DROP INDEX [IX_ChatSessions_UserId] ON [dbo].[ChatSessions];

                IF COL_LENGTH('dbo.ChatSessions', 'LastActivityAtUtc') IS NULL
                    ALTER TABLE [dbo].[ChatSessions] ADD [LastActivityAtUtc] DATETIME2 NULL;

                IF COL_LENGTH('dbo.ChatSessions', 'EndedAtUtc') IS NULL
                    ALTER TABLE [dbo].[ChatSessions] ADD [EndedAtUtc] DATETIME2 NULL;

                UPDATE [dbo].[ChatSessions]
                SET [LastActivityAtUtc] = [CreatedAtUtc]
                WHERE [LastActivityAtUtc] IS NULL;

                IF COL_LENGTH('dbo.ChatSessions', 'IsClosed') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE [dbo].[ChatSessions] SET [EndedAtUtc] = [CreatedAtUtc] WHERE [IsClosed] = 1 AND [EndedAtUtc] IS NULL;');
                    ALTER TABLE [dbo].[ChatSessions] DROP COLUMN [IsClosed];
                END

                ALTER TABLE [dbo].[ChatSessions] ALTER COLUMN [LastActivityAtUtc] DATETIME2 NOT NULL;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChatSessions_UserId_LastActivityAtUtc' AND object_id = OBJECT_ID(N'[dbo].[ChatSessions]'))
                    CREATE INDEX [IX_ChatSessions_UserId_LastActivityAtUtc] ON [dbo].[ChatSessions]([UserId], [LastActivityAtUtc]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChatSessions_UserId_LastActivityAtUtc' AND object_id = OBJECT_ID(N'[dbo].[ChatSessions]'))
                    DROP INDEX [IX_ChatSessions_UserId_LastActivityAtUtc] ON [dbo].[ChatSessions];

                IF COL_LENGTH('dbo.ChatSessions', 'IsClosed') IS NULL
                    ALTER TABLE [dbo].[ChatSessions] ADD [IsClosed] BIT NOT NULL CONSTRAINT [DF_ChatSessions_IsClosed] DEFAULT(0);

                IF COL_LENGTH('dbo.ChatSessions', 'EndedAtUtc') IS NOT NULL
                BEGIN
                    EXEC(N'UPDATE [dbo].[ChatSessions] SET [IsClosed] = 1 WHERE [EndedAtUtc] IS NOT NULL;');
                    ALTER TABLE [dbo].[ChatSessions] DROP COLUMN [EndedAtUtc];
                END

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChatSessions_UserId' AND object_id = OBJECT_ID(N'[dbo].[ChatSessions]'))
                    CREATE INDEX [IX_ChatSessions_UserId] ON [dbo].[ChatSessions]([UserId]);
                """);
        }
    }
}
