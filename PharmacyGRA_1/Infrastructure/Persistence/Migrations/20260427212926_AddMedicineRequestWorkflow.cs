using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineRequestWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[MedicineRequests]
                    (
                        [Id] UNIQUEIDENTIFIER NOT NULL,
                        [CreatedAtUtc] DATETIME2 NOT NULL,
                        [PharmacyProfileId] UNIQUEIDENTIFIER NOT NULL,
                        [UserId] UNIQUEIDENTIFIER NOT NULL,
                        [MedicineId] UNIQUEIDENTIFIER NOT NULL,
                        [RequestedQuantity] INT NOT NULL,
                        [Note] NVARCHAR(1000) NULL,
                        [Status] NVARCHAR(50) NOT NULL,
                        [PharmacyResponseNote] NVARCHAR(1000) NULL,
                        [StatusUpdatedAtUtc] DATETIME2 NULL,
                        [RespondedAtUtc] DATETIME2 NULL,
                        [FulfilledAtUtc] DATETIME2 NULL,
                        [AcceptedAtUtc] DATETIME2 NULL,
                        [CancelledAtUtc] DATETIME2 NULL,
                        [ReadyForPickupAtUtc] DATETIME2 NULL,
                        [SeenAtUtc] DATETIME2 NULL,
                        [RequestCode] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_MedicineRequests_RequestCode] DEFAULT(''),
                        CONSTRAINT [PK_MedicineRequests] PRIMARY KEY ([Id]),
                        CONSTRAINT [FK_MedicineRequests_Pharmacies_PharmacyProfileId] FOREIGN KEY ([PharmacyProfileId]) REFERENCES [dbo].[Pharmacies]([Id]) ON DELETE CASCADE,
                        CONSTRAINT [FK_MedicineRequests_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]),
                        CONSTRAINT [FK_MedicineRequests_Medicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [dbo].[Medicines]([Id])
                    );
                    CREATE INDEX [IX_MedicineRequests_MedicineId] ON [dbo].[MedicineRequests]([MedicineId]);
                    CREATE INDEX [IX_MedicineRequests_PharmacyProfileId_Status] ON [dbo].[MedicineRequests]([PharmacyProfileId], [Status]);
                    CREATE INDEX [IX_MedicineRequests_UserId_CreatedAtUtc] ON [dbo].[MedicineRequests]([UserId], [CreatedAtUtc]);
                END
                ELSE
                BEGIN
                    IF COL_LENGTH('dbo.MedicineRequests', 'AcceptedAtUtc') IS NULL
                        ALTER TABLE [dbo].[MedicineRequests] ADD [AcceptedAtUtc] DATETIME2 NULL;
                    IF COL_LENGTH('dbo.MedicineRequests', 'CancelledAtUtc') IS NULL
                        ALTER TABLE [dbo].[MedicineRequests] ADD [CancelledAtUtc] DATETIME2 NULL;
                    IF COL_LENGTH('dbo.MedicineRequests', 'ReadyForPickupAtUtc') IS NULL
                        ALTER TABLE [dbo].[MedicineRequests] ADD [ReadyForPickupAtUtc] DATETIME2 NULL;
                    IF COL_LENGTH('dbo.MedicineRequests', 'RequestCode') IS NULL
                        ALTER TABLE [dbo].[MedicineRequests] ADD [RequestCode] NVARCHAR(MAX) NOT NULL CONSTRAINT [DF_MedicineRequests_RequestCode] DEFAULT('');
                    IF COL_LENGTH('dbo.MedicineRequests', 'SeenAtUtc') IS NULL
                        ALTER TABLE [dbo].[MedicineRequests] ADD [SeenAtUtc] DATETIME2 NULL;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
                BEGIN
                    IF COL_LENGTH('dbo.MedicineRequests', 'AcceptedAtUtc') IS NOT NULL ALTER TABLE [dbo].[MedicineRequests] DROP COLUMN [AcceptedAtUtc];
                    IF COL_LENGTH('dbo.MedicineRequests', 'CancelledAtUtc') IS NOT NULL ALTER TABLE [dbo].[MedicineRequests] DROP COLUMN [CancelledAtUtc];
                    IF COL_LENGTH('dbo.MedicineRequests', 'ReadyForPickupAtUtc') IS NOT NULL ALTER TABLE [dbo].[MedicineRequests] DROP COLUMN [ReadyForPickupAtUtc];
                    IF COL_LENGTH('dbo.MedicineRequests', 'SeenAtUtc') IS NOT NULL ALTER TABLE [dbo].[MedicineRequests] DROP COLUMN [SeenAtUtc];
                END
                """);
        }
    }
}
