using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<PharmacyProfile> PharmacyProfiles => Set<PharmacyProfile>();
    public DbSet<OrganizationProfile> OrganizationProfiles => Set<OrganizationProfile>();
    public DbSet<OrganizationVerificationDocument> OrganizationVerificationDocuments => Set<OrganizationVerificationDocument>();
    public DbSet<DonationCampaign> DonationCampaigns => Set<DonationCampaign>();
    public DbSet<MedicineDonationOffer> MedicineDonationOffers => Set<MedicineDonationOffer>();
    public DbSet<MedicineAssistanceRequest> MedicineAssistanceRequests => Set<MedicineAssistanceRequest>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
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
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.ReviewNote).HasMaxLength(1000);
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
            entity.HasIndex(x => new { x.DonorUserId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.TargetOrganizationProfileId, x.Status });
            entity.HasIndex(x => new { x.DonationCampaignId, x.Status });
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
            entity.Property(x => x.ScientificName).HasMaxLength(2000);
            entity.Property(x => x.PurchasePrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.SellingPrice).HasColumnType("decimal(18,2)");
            entity.Property(x => x.Manufacturer).HasMaxLength(200);
            entity.Property(x => x.DosageForm).HasMaxLength(100);
            entity.Property(x => x.PackageSize).HasMaxLength(100);
            entity.Property(x => x.Capacity).HasMaxLength(100);
            entity.Property(x => x.Composition).HasMaxLength(2000);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.HasIndex(x => x.Name);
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
            entity.Property(x => x.Content).HasMaxLength(4000);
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
    }
}







