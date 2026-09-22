using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<PharmacyProfile> PharmacyProfiles => Set<PharmacyProfile>();
    public DbSet<PharmacyLicenseVerification> PharmacyLicenseVerifications => Set<PharmacyLicenseVerification>();
    public DbSet<OrganizationProfile> OrganizationProfiles => Set<OrganizationProfile>();
    public DbSet<OrganizationVerificationDocument> OrganizationVerificationDocuments => Set<OrganizationVerificationDocument>();
    public DbSet<DonationCampaign> DonationCampaigns => Set<DonationCampaign>();
    public DbSet<MedicineDonationOffer> MedicineDonationOffers => Set<MedicineDonationOffer>();
    public DbSet<MedicineDonationOfferImage> MedicineDonationOfferImages => Set<MedicineDonationOfferImage>();
    public DbSet<MedicineAssistanceRequest> MedicineAssistanceRequests => Set<MedicineAssistanceRequest>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineAlias> MedicineAliases => Set<MedicineAlias>();
    public DbSet<MedicineCatalogImport> MedicineCatalogImports => Set<MedicineCatalogImport>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<SearchHistory> SearchHistories => Set<SearchHistory>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<PharmacyLocationCache> PharmacyLocationCaches => Set<PharmacyLocationCache>();
    public DbSet<MedicineRequest> MedicineRequests => Set<MedicineRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserMedicalProfile> UserMedicalProfiles => Set<UserMedicalProfile>();
    public DbSet<PrescriptionOrder> PrescriptionOrders => Set<PrescriptionOrder>();
    public DbSet<PrescriptionOrderItem> PrescriptionOrderItems => Set<PrescriptionOrderItem>();
    public DbSet<MedicationReminder> MedicationReminders => Set<MedicationReminder>();
    public DbSet<HomeTickerItem> HomeTickerItems => Set<HomeTickerItem>();
    public DbSet<HomePageVisitor> HomePageVisitors => Set<HomePageVisitor>();
    public DbSet<WarehouseProfile> WarehouseProfiles => Set<WarehouseProfile>();
    public DbSet<WarehouseRepresentativeProfile> WarehouseRepresentativeProfiles => Set<WarehouseRepresentativeProfile>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();
    public DbSet<PharmacySupplyOrder> PharmacySupplyOrders => Set<PharmacySupplyOrder>();
    public DbSet<PharmacySupplyOrderItem> PharmacySupplyOrderItems => Set<PharmacySupplyOrderItem>();
    public DbSet<SupplyOrderItemBatchAllocation> SupplyOrderItemBatchAllocations => Set<SupplyOrderItemBatchAllocation>();
    public DbSet<PharmacyInventoryBatch> PharmacyInventoryBatches => Set<PharmacyInventoryBatch>();
    public DbSet<DeliveryShipment> DeliveryShipments => Set<DeliveryShipment>();
    public DbSet<DeliveryTrackingEvent> DeliveryTrackingEvents => Set<DeliveryTrackingEvent>();
    public DbSet<SupplyInvoice> SupplyInvoices => Set<SupplyInvoice>();
    public DbSet<SupplyPayment> SupplyPayments => Set<SupplyPayment>();
    public DbSet<SupplyReturn> SupplyReturns => Set<SupplyReturn>();
    public DbSet<SupplyReturnBatchAllocation> SupplyReturnBatchAllocations => Set<SupplyReturnBatchAllocation>();
    public DbSet<MedicineRecall> MedicineRecalls => Set<MedicineRecall>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SosAlert> SosAlerts => Set<SosAlert>();
    public DbSet<SosAlertRecipient> SosAlertRecipients => Set<SosAlertRecipient>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(x => x.FullName).HasMaxLength(150);
            entity.Property(x => x.CurrentLatitude).HasColumnType("float");
            entity.Property(x => x.CurrentLongitude).HasColumnType("float");
            entity.Property(x => x.CurrentLocationAccuracyMeters).HasColumnType("float");
            entity.Property(x => x.CurrentLocationSource).HasMaxLength(50);

            entity.HasOne(x => x.PharmacyProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<PharmacyProfile>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.OrganizationProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<OrganizationProfile>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.WarehouseProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<WarehouseProfile>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.RepresentativeProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<WarehouseRepresentativeProfile>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.MedicalProfile)
                .WithOne(x => x.User)
                .HasForeignKey<UserMedicalProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PharmacyProfile>(entity =>
        {
            entity.ToTable("Pharmacies");
            entity.Property(x => x.AppUserId).HasColumnName("UserId");
            entity.Property(x => x.PharmacyName).HasMaxLength(200);
            entity.Property(x => x.LicenseNumber).HasMaxLength(100);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.Area).HasMaxLength(100);
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.Description);
            entity.Property(x => x.Latitude).HasColumnType("float");
            entity.Property(x => x.Longitude).HasColumnType("float");
            entity.Property(x => x.ExternalPlaceId).HasMaxLength(150);
            entity.Property(x => x.TimeZoneId).HasMaxLength(100);
            entity.Property(x => x.LocationSource).HasMaxLength(50);
            entity.Property(x => x.LocationAccuracyMeters).HasColumnType("float");
            entity.Property(x => x.IsApproved).HasColumnName("IsApproved");
            entity.HasIndex(x => x.ExternalPlaceId);
            entity.HasMany(x => x.LicenseVerifications)
                .WithOne(x => x.PharmacyProfile)
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PharmacyLicenseVerification>(entity =>
        {
            entity.ToTable("PharmacyLicenseVerifications");
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.RegisteredName).HasMaxLength(200);
            entity.Property(x => x.OriginalFileName).HasMaxLength(260);
            entity.Property(x => x.StoredFileName).HasMaxLength(260);
            entity.Property(x => x.ContentType).HasMaxLength(100);
            entity.Property(x => x.RelativePath).HasMaxLength(500);
            entity.Property(x => x.FileSha256).HasMaxLength(64).IsUnicode(false);
            entity.Property(x => x.ExtractedName).HasMaxLength(200);
            entity.Property(x => x.ParentName).HasMaxLength(150);
            entity.Property(x => x.BirthPlace).HasMaxLength(150);
            entity.Property(x => x.BirthYear).HasMaxLength(20);
            entity.Property(x => x.RegistryNumber).HasMaxLength(100);
            entity.Property(x => x.RegistryDate).HasMaxLength(50);
            entity.Property(x => x.DecreeNumber).HasMaxLength(100);
            entity.Property(x => x.DecreeDate).HasMaxLength(50);
            entity.Property(x => x.DocumentSerialNumber).HasMaxLength(100);
            entity.Property(x => x.RejectionReason).HasMaxLength(1000);
            entity.Property(x => x.FailureReason).HasMaxLength(1000);
            entity.Property(x => x.ManualReviewNote).HasMaxLength(1000);
            entity.Property(x => x.AiRequestId).HasMaxLength(100);
            entity.HasIndex(x => new { x.Status, x.NextAttemptAtUtc });
            entity.HasIndex(x => new { x.PharmacyProfileId, x.IsActive })
                .IsUnique()
                .HasFilter("[IsActive] = 1");
        });

        builder.Entity<OrganizationProfile>(entity =>
        {
            entity.ToTable("Organizations");
            entity.Property(x => x.AppUserId).HasColumnName("UserId");
            entity.Property(x => x.OrganizationName).HasMaxLength(200);
            entity.Property(x => x.RegistrationNumber).HasMaxLength(100);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.Area).HasMaxLength(100);
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.VerificationStatus).HasMaxLength(50);
            entity.Property(x => x.VerificationNotes).HasMaxLength(2000);
            entity.HasMany(x => x.VerificationDocuments)
                .WithOne(x => x.OrganizationProfile)
                .HasForeignKey(x => x.OrganizationProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.AppUserId).IsUnique();
            entity.HasIndex(x => x.RegistrationNumber);
            entity.HasIndex(x => x.VerificationStatus);
        });

        builder.Entity<OrganizationVerificationDocument>(entity =>
        {
            entity.ToTable("OrganizationVerificationDocuments");
            entity.Property(x => x.DocumentType).HasMaxLength(100);
            entity.Property(x => x.OriginalFileName).HasMaxLength(260);
            entity.Property(x => x.StoredFileName).HasMaxLength(260);
            entity.Property(x => x.ContentType).HasMaxLength(150);
            entity.Property(x => x.RelativePath).HasMaxLength(500);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.OrganizationProfileId, x.DocumentType, x.IsActive });
        });

        builder.Entity<DonationCampaign>(entity =>
        {
            entity.ToTable("DonationCampaigns");
            entity.Property(x => x.Title).HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.RequestedMedicinesSummary).HasMaxLength(2000);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.Area).HasMaxLength(100);
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.HasOne(x => x.OrganizationProfile)
                .WithMany(x => x.DonationCampaigns)
                .HasForeignKey(x => x.OrganizationProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.OrganizationProfileId, x.Status });
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        });

        builder.Entity<MedicineDonationOffer>(entity =>
        {
            entity.ToTable("MedicineDonationOffers");
            entity.Property(x => x.ExpiryDateUtc).HasColumnType("date");
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.PharmacyReviewStatus)
                .HasMaxLength(50)
                .HasDefaultValue(DonationPharmacyReviewStatuses.Pending);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.ReviewNote).HasMaxLength(1000);
            entity.Property(x => x.PharmacyReviewNote).HasMaxLength(1000);
            entity.HasOne(x => x.DonorUser)
                .WithMany(x => x.DonationOffers)
                .HasForeignKey(x => x.DonorUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Medicine)
                .WithMany(x => x.DonationOffers)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TargetOrganizationProfile)
                .WithMany(x => x.TargetDonationOffers)
                .HasForeignKey(x => x.TargetOrganizationProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.DonationCampaign)
                .WithMany(x => x.DonationOffers)
                .HasForeignKey(x => x.DonationCampaignId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.ReviewingPharmacyProfile)
                .WithMany(x => x.ReviewedDonationOffers)
                .HasForeignKey(x => x.ReviewingPharmacyProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.DonorUserId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.TargetOrganizationProfileId, x.Status });
            entity.HasIndex(x => new { x.DonationCampaignId, x.Status });
            entity.HasIndex(x => new { x.ReviewingPharmacyProfileId, x.PharmacyReviewStatus });
        });

        builder.Entity<MedicineDonationOfferImage>(entity =>
        {
            entity.ToTable("MedicineDonationOfferImages");
            entity.HasKey(x => x.MedicineDonationOfferId);
            entity.Property(x => x.Data).HasColumnType("varbinary(max)").IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            entity.HasOne(x => x.MedicineDonationOffer)
                .WithOne(x => x.DonationImage)
                .HasForeignKey<MedicineDonationOfferImage>(x => x.MedicineDonationOfferId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MedicineAssistanceRequest>(entity =>
        {
            entity.ToTable("MedicineAssistanceRequests");
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.ResponseNote).HasMaxLength(1000);
            entity.HasOne(x => x.RequestedByUser)
                .WithMany(x => x.AssistanceRequests)
                .HasForeignKey(x => x.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Medicine)
                .WithMany(x => x.AssistanceRequests)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TargetOrganizationProfile)
                .WithMany(x => x.TargetAssistanceRequests)
                .HasForeignKey(x => x.TargetOrganizationProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.DonationCampaign)
                .WithMany(x => x.AssistanceRequests)
                .HasForeignKey(x => x.DonationCampaignId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(x => new { x.RequestedByUserId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.TargetOrganizationProfileId, x.Status });
            entity.HasIndex(x => new { x.DonationCampaignId, x.Status });
        });

        builder.Entity<Medicine>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(500);
            entity.Property(x => x.Barcode).HasMaxLength(64);
            entity.Property(x => x.ArabicName).HasMaxLength(500);
            entity.Property(x => x.ArabicNameNormalized).HasMaxLength(500);
            entity.Property(x => x.ScientificName).HasMaxLength(2000);
            entity.Property(x => x.ArabicScientificName).HasMaxLength(2000);
            entity.Property(x => x.ArabicScientificNameNormalized).HasMaxLength(2000);
            entity.Property(x => x.PurchasePrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.SellingPrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.Manufacturer).HasMaxLength(200);
            entity.Property(x => x.DosageForm).HasMaxLength(100);
            entity.Property(x => x.PackageSize).HasMaxLength(100);
            entity.Property(x => x.Capacity).HasMaxLength(100);
            entity.Property(x => x.Composition).HasMaxLength(2000);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.ImageUrl).HasMaxLength(2000);
            entity.Property(x => x.ImageData).HasColumnType("varbinary(max)");
            entity.Property(x => x.ImageContentType).HasMaxLength(50);
            entity.HasIndex(x => x.Name);
            entity.HasIndex(x => x.Barcode).IsUnique().HasFilter("[Barcode] IS NOT NULL");
            entity.HasIndex(x => x.ArabicNameNormalized);
        });

        builder.Entity<MedicineAlias>(entity =>
        {
            entity.Property(x => x.Value).HasMaxLength(500);
            entity.Property(x => x.NormalizedValue).HasMaxLength(500);
            entity.Property(x => x.Language).HasMaxLength(5);
            entity.Property(x => x.AliasType).HasMaxLength(30);
            entity.Property(x => x.Source).HasMaxLength(50);
            entity.HasIndex(x => x.NormalizedValue);
            entity.HasIndex(x => new { x.MedicineId, x.Language, x.NormalizedValue }).IsUnique();
            entity.HasOne(x => x.Medicine)
                .WithMany(x => x.Aliases)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MedicineCatalogImport>(entity =>
        {
            entity.Property(x => x.SourceFileName).HasMaxLength(260);
            entity.Property(x => x.SourceSha256).HasMaxLength(64);
            entity.Property(x => x.SourceSheetName).HasMaxLength(128);
            entity.HasIndex(x => x.SourceSha256).IsUnique();
            entity.HasIndex(x => x.CompletedAtUtc);
        });

        builder.Entity<InventoryItem>(entity =>
        {
            entity.Property(x => x.Quantity).HasColumnName("QuantityAvailable");
            entity.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)").HasColumnName("SellingPrice");
            entity.Property(x => x.IsPriceVisibleToUsers).HasDefaultValue(true);
            entity.Property(x => x.ExpiryDateUtc).HasColumnType("date").HasColumnName("ExpiryDate");
            entity.Property(x => x.LastRestockedAtUtc).HasColumnType("datetime2");
            entity.Property(x => x.LowStockThreshold).HasDefaultValue(5);
            entity.HasOne(x => x.PharmacyProfile)
                .WithMany(x => x.InventoryItems)
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Medicine)
                .WithMany(x => x.InventoryItems)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.PharmacyProfileId, x.MedicineId }).IsUnique();
        });

        builder.Entity<WorkingHour>(entity =>
        {
            entity.Property(x => x.OpenTime).HasColumnName("OpenAt");
            entity.Property(x => x.CloseTime).HasColumnName("CloseAt");
            entity.HasOne(x => x.PharmacyProfile)
                .WithMany(x => x.WorkingHours)
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.PharmacyProfileId, x.DayOfWeek, x.OpenTime })
                .HasDatabaseName("IX_WorkingHours_PharmacyProfileId_DayOfWeek_OpenTime");
        });

        builder.Entity<Rating>(entity =>
        {
            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.HasOne(x => x.PharmacyProfile)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.User)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PharmacyProfileId, x.UserId }).IsUnique();
        });

        builder.Entity<MedicineRequest>(entity =>
        {
            entity.Property(x => x.Note).HasMaxLength(1000);
            entity.Property(x => x.RequestCode).HasMaxLength(50);
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.PharmacyResponseNote).HasMaxLength(1000);
            entity.Property(x => x.ShareMedicalProfileWithPharmacy).HasDefaultValue(false);
            entity.HasOne(x => x.PharmacyProfile)
                .WithMany(x => x.MedicineRequests)
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.User)
                .WithMany(x => x.MedicineRequests)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Medicine)
                .WithMany(x => x.MedicineRequests)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SuggestedAlternativeMedicine)
                .WithMany(x => x.SuggestedAlternativeForRequests)
                .HasForeignKey(x => x.SuggestedAlternativeMedicineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PharmacyProfileId, x.Status });
            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
            entity.HasIndex(x => x.RequestCode).IsUnique();
        });

        builder.Entity<Notification>(entity =>
        {
            entity.Property(x => x.Type).HasMaxLength(100);
            entity.Property(x => x.Title).HasMaxLength(200);
            entity.Property(x => x.Message).HasMaxLength(1000);
            entity.Property(x => x.RelatedEntityType).HasMaxLength(100);
            entity.HasOne(x => x.User)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc });
        });

        builder.Entity<PrescriptionOrder>(entity =>
        {
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.OriginalFileName).HasMaxLength(260);
            entity.Property(x => x.ContentType).HasMaxLength(100);
            entity.Property(x => x.FileHash).HasMaxLength(64);
            entity.Property(x => x.WarningsSerialized).HasMaxLength(8000);
            entity.Property(x => x.MatchPercentage).HasColumnType("decimal(5,2)");
            entity.Property(x => x.PickupCode).HasMaxLength(20);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PharmacyProfile).WithMany().HasForeignKey(x => x.PharmacyProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.PharmacyProfileId, x.Status });
            entity.HasIndex(x => x.PickupCode);
        });

        builder.Entity<PrescriptionOrderItem>(entity =>
        {
            entity.Property(x => x.ExtractedName).HasMaxLength(500);
            entity.Property(x => x.Strength).HasMaxLength(100);
            entity.Property(x => x.DosageInstructions).HasMaxLength(1000);
            entity.Property(x => x.ExtractionConfidence).HasColumnType("decimal(5,4)");
            entity.HasOne(x => x.PrescriptionOrder).WithMany(x => x.Items).HasForeignKey(x => x.PrescriptionOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PrescriptionOrderId);
        });

        builder.Entity<MedicationReminder>(entity =>
        {
            entity.Property(x => x.MedicineName).HasMaxLength(500);
            entity.Property(x => x.DosageInstructions).HasMaxLength(1000);
            entity.Property(x => x.ReminderTime).HasColumnType("time");
            entity.Property(x => x.StartDate).HasColumnType("date");
            entity.Property(x => x.EndDate).HasColumnType("date");
            entity.HasOne(x => x.PrescriptionOrder).WithMany(x => x.Reminders).HasForeignKey(x => x.PrescriptionOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.UserId, x.IsActive, x.RefillDueAtUtc });
        });

        builder.Entity<UserMedicalProfile>(entity =>
        {
            entity.ToTable("UserMedicalProfiles");
            entity.Property(x => x.DateOfBirth).HasColumnType("date");
            entity.Property(x => x.BloodType).HasMaxLength(5);
            entity.Property(x => x.AllergiesSerialized).HasMaxLength(4000);
            entity.Property(x => x.ChronicConditionsSerialized).HasMaxLength(4000);
            entity.Property(x => x.CurrentMedicationsSerialized).HasMaxLength(4000);
            entity.Property(x => x.EmergencyContactName).HasMaxLength(150);
            entity.Property(x => x.EmergencyContactPhoneNumber).HasMaxLength(30);
            entity.Property(x => x.EmergencyNotes).HasMaxLength(1000);
            entity.HasIndex(x => x.UserId).IsUnique();
        });

        builder.Entity<HomeTickerItem>(entity =>
        {
            entity.ToTable("HomeTickerItems");
            entity.Property(x => x.Type).HasMaxLength(30);
            entity.Property(x => x.Title).HasMaxLength(150);
            entity.Property(x => x.Message).HasMaxLength(500);
            entity.HasOne(x => x.PharmacyProfile)
                .WithMany()
                .HasForeignKey(x => x.PharmacyProfileId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(x => new { x.IsActive, x.SortOrder });
        });

        builder.Entity<HomePageVisitor>(entity =>
        {
            entity.ToTable("HomePageVisitors");
            entity.Property(x => x.VisitorHash).HasMaxLength(64);
            entity.HasIndex(x => x.VisitorHash).IsUnique();
            entity.HasIndex(x => x.LastVisitedAtUtc);
        });

        builder.Entity<WarehouseProfile>(entity =>
        {
            entity.ToTable("Warehouses");
            entity.Property(x => x.WarehouseName).HasMaxLength(200);
            entity.Property(x => x.LicenseNumber).HasMaxLength(100);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.Area).HasMaxLength(100);
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.VerificationStatus).HasMaxLength(40);
            entity.Property(x => x.ManualReviewNote).HasMaxLength(2000);
            entity.Property(x => x.MinimumOrderAmount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.DeliveryFee).HasColumnType("decimal(18,2)");
            entity.HasIndex(x => x.AppUserId).IsUnique();
            entity.HasIndex(x => new { x.IsApproved, x.City });
        });

        builder.Entity<WarehouseRepresentativeProfile>(entity =>
        {
            entity.ToTable("WarehouseRepresentatives");
            entity.Property(x => x.EmployeeCode).HasMaxLength(50);
            entity.Property(x => x.VehiclePlateNumber).HasMaxLength(50);
            entity.Property(x => x.WorkingDays).HasMaxLength(30);
            entity.Property(x => x.ShiftStart).HasColumnType("time");
            entity.Property(x => x.ShiftEnd).HasColumnType("time");
            entity.Property(x => x.AvailabilityNote).HasMaxLength(300);
            entity.HasOne(x => x.WarehouseProfile).WithMany(x => x.Representatives)
                .HasForeignKey(x => x.WarehouseProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.AppUserId).IsUnique();
            entity.HasIndex(x => new { x.WarehouseProfileId, x.EmployeeCode }).IsUnique();
        });

        builder.Entity<MedicineBatch>(entity =>
        {
            entity.Property(x => x.BatchNumber).HasMaxLength(100);
            entity.Property(x => x.PurchasePrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.WholesalePrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.ProductionDateUtc).HasColumnType("date");
            entity.Property(x => x.ExpiryDateUtc).HasColumnType("date");
            entity.Property(x => x.StorageLocation).HasMaxLength(100);
            entity.HasOne(x => x.WarehouseProfile).WithMany(x => x.MedicineBatches)
                .HasForeignKey(x => x.WarehouseProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseProfileId, x.MedicineId, x.BatchNumber }).IsUnique();
            entity.HasIndex(x => new { x.WarehouseProfileId, x.ExpiryDateUtc, x.IsActive });
        });

        builder.Entity<PharmacySupplyOrder>(entity =>
        {
            entity.Property(x => x.OrderCode).HasMaxLength(50);
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.PharmacyNote).HasMaxLength(1000);
            entity.Property(x => x.WarehouseNote).HasMaxLength(1000);
            entity.Property(x => x.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(x => x.DeliveryFee).HasColumnType("decimal(18,2)");
            entity.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            entity.HasOne(x => x.PharmacyProfile).WithMany().HasForeignKey(x => x.PharmacyProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.WarehouseProfile).WithMany(x => x.SupplyOrders).HasForeignKey(x => x.WarehouseProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.OrderCode).IsUnique();
            entity.HasIndex(x => new { x.WarehouseProfileId, x.Status, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.PharmacyProfileId, x.CreatedAtUtc });
        });

        builder.Entity<PharmacySupplyOrderItem>(entity =>
        {
            entity.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            entity.HasOne(x => x.PharmacySupplyOrder).WithMany(x => x.Items).HasForeignKey(x => x.PharmacySupplyOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.MedicineBatch).WithMany().HasForeignKey(x => x.MedicineBatchId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SupplyOrderItemBatchAllocation>(entity =>
        {
            entity.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            entity.HasOne(x => x.PharmacySupplyOrderItem).WithMany(x => x.BatchAllocations)
                .HasForeignKey(x => x.PharmacySupplyOrderItemId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.MedicineBatch).WithMany()
                .HasForeignKey(x => x.MedicineBatchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PharmacySupplyOrderItemId, x.MedicineBatchId }).IsUnique();
        });

        builder.Entity<PharmacyInventoryBatch>(entity =>
        {
            entity.Property(x => x.BatchNumber).HasMaxLength(100);
            entity.Property(x => x.UnitCost).HasColumnType("decimal(18,2)");
            entity.Property(x => x.ExpiryDateUtc).HasColumnType("date");
            entity.HasOne(x => x.PharmacyProfile).WithMany()
                .HasForeignKey(x => x.PharmacyProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Medicine).WithMany()
                .HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SupplyOrderItemBatchAllocation).WithOne(x => x.PharmacyInventoryBatch)
                .HasForeignKey<PharmacyInventoryBatch>(x => x.SupplyOrderItemBatchAllocationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplyOrderItemBatchAllocationId).IsUnique();
            entity.HasIndex(x => new { x.PharmacyProfileId, x.MedicineId, x.ExpiryDateUtc });
        });

        builder.Entity<SupplyInvoice>(entity =>
        {
            entity.Property(x => x.InvoiceNumber).HasMaxLength(50);
            entity.Property(x => x.Status).HasMaxLength(30);
            entity.Property(x => x.PaymentStatus).HasMaxLength(30);
            entity.Property(x => x.PaymentMethod).HasMaxLength(30);
            entity.Property(x => x.Subtotal).HasColumnType("decimal(18,2)");
            entity.Property(x => x.DeliveryFee).HasColumnType("decimal(18,2)");
            entity.Property(x => x.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.TaxAmount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.PaidAmount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.WarehouseNote).HasMaxLength(1000);
            entity.Property(x => x.PharmacyNote).HasMaxLength(1000);
            entity.HasOne(x => x.PharmacySupplyOrder).WithOne(x => x.Invoice)
                .HasForeignKey<SupplyInvoice>(x => x.PharmacySupplyOrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.InvoiceNumber).IsUnique();
            entity.HasIndex(x => new { x.PaymentStatus, x.DueAtUtc });
        });

        builder.Entity<SupplyPayment>(entity =>
        {
            entity.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            entity.Property(x => x.Method).HasMaxLength(30);
            entity.Property(x => x.Status).HasMaxLength(30);
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.Property(x => x.Note).HasMaxLength(1000);
            entity.HasOne(x => x.SupplyInvoice).WithMany(x => x.Payments)
                .HasForeignKey(x => x.SupplyInvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.SupplyInvoiceId, x.PaidAtUtc });
        });

        builder.Entity<DeliveryShipment>(entity =>
        {
            entity.Property(x => x.ShipmentCode).HasMaxLength(50);
            entity.Property(x => x.PickupQrToken).HasMaxLength(100);
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.HasOne(x => x.PharmacySupplyOrder).WithOne(x => x.Shipment).HasForeignKey<DeliveryShipment>(x => x.PharmacySupplyOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RepresentativeProfile).WithMany().HasForeignKey(x => x.RepresentativeProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.ShipmentCode).IsUnique();
            entity.HasIndex(x => x.PickupQrToken).IsUnique();
        });

        builder.Entity<DeliveryTrackingEvent>(entity =>
        {
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.Note).HasMaxLength(1000);
            entity.HasOne(x => x.DeliveryShipment).WithMany(x => x.TrackingEvents).HasForeignKey(x => x.DeliveryShipmentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.DeliveryShipmentId, x.CreatedAtUtc });
        });

        builder.Entity<SupplyReturn>(entity =>
        {
            entity.Property(x => x.Reason).HasMaxLength(1000);
            entity.Property(x => x.Status).HasMaxLength(50);
            entity.Property(x => x.ReviewNote).HasMaxLength(1000);
            entity.HasOne(x => x.PharmacySupplyOrder).WithMany().HasForeignKey(x => x.PharmacySupplyOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PharmacySupplyOrderItem).WithMany().HasForeignKey(x => x.PharmacySupplyOrderItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SupplyReturnBatchAllocation>(entity =>
        {
            entity.HasOne(x => x.SupplyReturn).WithMany(x => x.BatchAllocations)
                .HasForeignKey(x => x.SupplyReturnId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.SupplyOrderItemBatchAllocation).WithMany(x => x.ReturnAllocations)
                .HasForeignKey(x => x.SupplyOrderItemBatchAllocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.SupplyReturnId, x.SupplyOrderItemBatchAllocationId }).IsUnique();
        });

        builder.Entity<MedicineRecall>(entity =>
        {
            entity.Property(x => x.Reason).HasMaxLength(2000);
            entity.Property(x => x.Severity).HasMaxLength(30);
            entity.Property(x => x.Status).HasMaxLength(30);
            entity.HasOne(x => x.WarehouseProfile).WithMany().HasForeignKey(x => x.WarehouseProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.MedicineBatch).WithMany().HasForeignKey(x => x.MedicineBatchId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseProfileId, x.Status, x.CreatedAtUtc });
        });

        builder.Entity<SearchHistory>(entity =>
        {
            entity.Property(x => x.SearchType).HasMaxLength(50);
            entity.Property(x => x.Query).HasMaxLength(500);
            entity.Property(x => x.Latitude).HasColumnType("float");
            entity.Property(x => x.Longitude).HasColumnType("float");
            entity.HasOne(x => x.User)
                .WithMany(x => x.SearchHistories)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ChatSession>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(200);
            entity.Property(x => x.EndedAtUtc).HasColumnType("datetime2");
            entity.HasOne(x => x.User)
                .WithMany(x => x.ChatSessions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.UserId, x.LastActivityAtUtc });
        });

        builder.Entity<ChatMessage>(entity =>
        {
            // Assistant answers may include detailed RAG evidence and can safely
            // exceed SQL Server's nvarchar(4000) limit.
            entity.Property(x => x.Content).HasColumnType("nvarchar(max)");
            entity.HasOne(x => x.ChatSession)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ChatSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PharmacyLocationCache>(entity =>
        {
            entity.ToTable("PharmacyLocationCaches");
            entity.Property(x => x.PlaceId).HasMaxLength(150);
            entity.Property(x => x.Name).HasMaxLength(300);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.PhotoUrl).HasMaxLength(2000);
            entity.Property(x => x.GoogleMapsUrl).HasMaxLength(2000);
            entity.Property(x => x.TypesJson).HasMaxLength(4000);
            entity.HasIndex(x => x.PlaceId).IsUnique();
        });

        builder.Entity<SosAlert>(entity =>
        {
            entity.ToTable("SosAlerts");
            entity.Property(x => x.Message).HasMaxLength(500);
            entity.Property(x => x.MedicineName).HasMaxLength(200);
            entity.Property(x => x.Status).HasMaxLength(30);
            entity.Property(x => x.ResolutionNote).HasMaxLength(1000);
            entity.Property(x => x.HandledByName).HasMaxLength(200);
            entity.Property(x => x.GuestFullName).HasMaxLength(120);
            entity.Property(x => x.GuestPhoneNumber).HasMaxLength(24);
            entity.Property(x => x.GuestArea).HasMaxLength(200);
            entity.Property(x => x.PublicReferenceCode).HasMaxLength(32);
            entity.Property(x => x.PublicAccessTokenHash).HasMaxLength(64);
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
            entity.HasIndex(x => x.PublicReferenceCode).IsUnique().HasFilter("[PublicReferenceCode] IS NOT NULL");
            entity.HasIndex(x => x.PublicAccessTokenHash).IsUnique().HasFilter("[PublicAccessTokenHash] IS NOT NULL");
            entity.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SosAlertRecipient>(entity =>
        {
            entity.ToTable("SosAlertRecipients");
            entity.HasIndex(x => new { x.SosAlertId, x.RecipientUserId }).IsUnique();
            entity.HasIndex(x => x.RecipientUserId);
            entity.HasOne(x => x.SosAlert).WithMany(x => x.Recipients).HasForeignKey(x => x.SosAlertId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.Property(x => x.UserName).HasMaxLength(200);
            entity.Property(x => x.UserRole).HasMaxLength(50);
            entity.Property(x => x.Action).HasMaxLength(50);
            entity.Property(x => x.Area).HasMaxLength(100);
            entity.Property(x => x.HttpMethod).HasMaxLength(10);
            entity.Property(x => x.Path).HasMaxLength(500);
            entity.Property(x => x.IpAddress).HasMaxLength(64);
            entity.Property(x => x.UserAgent).HasMaxLength(500);
            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => new { x.Area, x.Action, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        });
    }
}


