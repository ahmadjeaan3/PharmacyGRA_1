using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RefactorMedicineRequestAvailabilityResponses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [dbo].[MedicineRequests]
                SET [Status] = CASE
                    WHEN [Status] IN ('Accepted', 'Ready', 'ReadyForPickup', 'Fulfilled', 'Completed', 'Available', 'InStock') THEN 'Available'
                    WHEN [Status] IN ('Rejected', 'Unavailable', 'NotAvailable', 'OutOfStock') THEN 'Unavailable'
                    WHEN [Status] IN ('Seen', 'Pending') THEN 'Pending'
                    WHEN [Status] = 'Cancelled' THEN 'Cancelled'
                    ELSE [Status]
                END;

                UPDATE [dbo].[MedicineRequests]
                SET [RespondedAtUtc] = COALESCE([RespondedAtUtc], [StatusUpdatedAtUtc], [CreatedAtUtc])
                WHERE [Status] IN ('Available', 'Unavailable')
                  AND [RespondedAtUtc] IS NULL;

                UPDATE [dbo].[MedicineRequests]
                SET [CancelledAtUtc] = COALESCE([CancelledAtUtc], [StatusUpdatedAtUtc], [CreatedAtUtc])
                WHERE [Status] = 'Cancelled'
                  AND [CancelledAtUtc] IS NULL;

                ;WITH MissingCodes AS
                (
                    SELECT
                        [Id],
                        ROW_NUMBER() OVER (ORDER BY [CreatedAtUtc], [Id]) AS [RowNumber]
                    FROM [dbo].[MedicineRequests]
                    WHERE [RequestCode] IS NULL OR LTRIM(RTRIM([RequestCode])) = ''
                )
                UPDATE MR
                SET [RequestCode] = CONCAT(
                    'MR-LEGACY-',
                    CONVERT(VARCHAR(8), GETUTCDATE(), 112),
                    '-',
                    RIGHT('000000' + CAST(MC.[RowNumber] AS VARCHAR(6)), 6))
                FROM [dbo].[MedicineRequests] MR
                INNER JOIN MissingCodes MC ON MR.[Id] = MC.[Id];

                ;WITH DuplicateCodes AS
                (
                    SELECT
                        [Id],
                        [RequestCode],
                        ROW_NUMBER() OVER (PARTITION BY [RequestCode] ORDER BY [CreatedAtUtc], [Id]) AS [RowNumber]
                    FROM [dbo].[MedicineRequests]
                    WHERE [RequestCode] IS NOT NULL AND LTRIM(RTRIM([RequestCode])) <> ''
                )
                UPDATE MR
                SET [RequestCode] = CONCAT(MR.[RequestCode], '-', RIGHT(REPLACE(CONVERT(NVARCHAR(36), MR.[Id]), '-', ''), 6))
                FROM [dbo].[MedicineRequests] MR
                INNER JOIN DuplicateCodes DC ON MR.[Id] = DC.[Id]
                WHERE DC.[RowNumber] > 1;
                """);

            migrationBuilder.DropColumn(
                name: "AcceptedAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "FulfilledAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "ReadyForPickupAtUtc",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "SeenAtUtc",
                table: "MedicineRequests");

            migrationBuilder.AlterColumn<string>(
                name: "RequestCode",
                table: "MedicineRequests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<Guid>(
                name: "SuggestedAlternativeMedicineId",
                table: "MedicineRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineRequests_RequestCode",
                table: "MedicineRequests",
                column: "RequestCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineRequests_SuggestedAlternativeMedicineId",
                table: "MedicineRequests",
                column: "SuggestedAlternativeMedicineId");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicineRequests_Medicines_SuggestedAlternativeMedicineId",
                table: "MedicineRequests",
                column: "SuggestedAlternativeMedicineId",
                principalTable: "Medicines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MedicineRequests_Medicines_SuggestedAlternativeMedicineId",
                table: "MedicineRequests");

            migrationBuilder.DropIndex(
                name: "IX_MedicineRequests_RequestCode",
                table: "MedicineRequests");

            migrationBuilder.DropIndex(
                name: "IX_MedicineRequests_SuggestedAlternativeMedicineId",
                table: "MedicineRequests");

            migrationBuilder.DropColumn(
                name: "SuggestedAlternativeMedicineId",
                table: "MedicineRequests");

            migrationBuilder.AlterColumn<string>(
                name: "RequestCode",
                table: "MedicineRequests",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FulfilledAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadyForPickupAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SeenAtUtc",
                table: "MedicineRequests",
                type: "datetime2",
                nullable: true);
        }
    }
}
