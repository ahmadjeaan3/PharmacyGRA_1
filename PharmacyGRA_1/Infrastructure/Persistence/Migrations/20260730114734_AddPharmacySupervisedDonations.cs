using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPharmacySupervisedDonations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PharmacyReceivedAtUtc",
                table: "MedicineDonationOffers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PharmacyReviewNote",
                table: "MedicineDonationOffers",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PharmacyReviewStatus",
                table: "MedicineDonationOffers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "PendingPharmacyReview");

            migrationBuilder.AddColumn<DateTime>(
                name: "PharmacyReviewedAtUtc",
                table: "MedicineDonationOffers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewingPharmacyProfileId",
                table: "MedicineDonationOffers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicineDonationOffers_ReviewingPharmacyProfileId_PharmacyReviewStatus",
                table: "MedicineDonationOffers",
                columns: new[] { "ReviewingPharmacyProfileId", "PharmacyReviewStatus" });

            migrationBuilder.AddForeignKey(
                name: "FK_MedicineDonationOffers_Pharmacies_ReviewingPharmacyProfileId",
                table: "MedicineDonationOffers",
                column: "ReviewingPharmacyProfileId",
                principalTable: "Pharmacies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MedicineDonationOffers_Pharmacies_ReviewingPharmacyProfileId",
                table: "MedicineDonationOffers");

            migrationBuilder.DropIndex(
                name: "IX_MedicineDonationOffers_ReviewingPharmacyProfileId_PharmacyReviewStatus",
                table: "MedicineDonationOffers");

            migrationBuilder.DropColumn(
                name: "PharmacyReceivedAtUtc",
                table: "MedicineDonationOffers");

            migrationBuilder.DropColumn(
                name: "PharmacyReviewNote",
                table: "MedicineDonationOffers");

            migrationBuilder.DropColumn(
                name: "PharmacyReviewStatus",
                table: "MedicineDonationOffers");

            migrationBuilder.DropColumn(
                name: "PharmacyReviewedAtUtc",
                table: "MedicineDonationOffers");

            migrationBuilder.DropColumn(
                name: "ReviewingPharmacyProfileId",
                table: "MedicineDonationOffers");
        }
    }
}
