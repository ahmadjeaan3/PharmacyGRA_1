using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyProjectGRA.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationsAndDonationNetwork : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Organizations_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DonationCampaigns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganizationProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RequestedMedicinesSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsUrgent = table.Column<bool>(type: "bit", nullable: false),
                    AcceptsPublicDonations = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonationCampaigns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DonationCampaigns_Organizations_OrganizationProfileId",
                        column: x => x.OrganizationProfileId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MedicineAssistanceRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetOrganizationProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DonationCampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestedPackageCount = table.Column<int>(type: "int", nullable: false),
                    NeededBeforeUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ResponseNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StatusUpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FulfilledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineAssistanceRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineAssistanceRequests_AspNetUsers_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineAssistanceRequests_DonationCampaigns_DonationCampaignId",
                        column: x => x.DonationCampaignId,
                        principalTable: "DonationCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MedicineAssistanceRequests_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineAssistanceRequests_Organizations_TargetOrganizationProfileId",
                        column: x => x.TargetOrganizationProfileId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicineDonationOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DonorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetOrganizationProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DonationCampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PackageCount = table.Column<int>(type: "int", nullable: false),
                    ExpiryDateUtc = table.Column<DateTime>(type: "date", nullable: true),
                    IsSealed = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicineDonationOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MedicineDonationOffers_AspNetUsers_DonorUserId",
                        column: x => x.DonorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineDonationOffers_DonationCampaigns_DonationCampaignId",
                        column: x => x.DonationCampaignId,
                        principalTable: "DonationCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MedicineDonationOffers_Medicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "Medicines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicineDonationOffers_Organizations_TargetOrganizationProfileId",
                        column: x => x.TargetOrganizationProfileId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DonationCampaigns_OrganizationProfileId_Status",
                table: "DonationCampaigns",
                columns: new[] { "OrganizationProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DonationCampaigns_Status_CreatedAtUtc",
                table: "DonationCampaigns",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAssistanceRequests_DonationCampaignId_Status",
                table: "MedicineAssistanceRequests",
                columns: new[] { "DonationCampaignId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAssistanceRequests_MedicineId",
                table: "MedicineAssistanceRequests",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAssistanceRequests_RequestedByUserId_CreatedAtUtc",
                table: "MedicineAssistanceRequests",
                columns: new[] { "RequestedByUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineAssistanceRequests_TargetOrganizationProfileId_Status",
                table: "MedicineAssistanceRequests",
                columns: new[] { "TargetOrganizationProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineDonationOffers_DonationCampaignId_Status",
                table: "MedicineDonationOffers",
                columns: new[] { "DonationCampaignId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineDonationOffers_DonorUserId_CreatedAtUtc",
                table: "MedicineDonationOffers",
                columns: new[] { "DonorUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicineDonationOffers_MedicineId",
                table: "MedicineDonationOffers",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicineDonationOffers_TargetOrganizationProfileId_Status",
                table: "MedicineDonationOffers",
                columns: new[] { "TargetOrganizationProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_RegistrationNumber",
                table: "Organizations",
                column: "RegistrationNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_UserId",
                table: "Organizations",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicineAssistanceRequests");

            migrationBuilder.DropTable(
                name: "MedicineDonationOffers");

            migrationBuilder.DropTable(
                name: "DonationCampaigns");

            migrationBuilder.DropTable(
                name: "Organizations");
        }
    }
}
