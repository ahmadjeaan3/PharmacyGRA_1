using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<PharmacyProfile> PharmacyProfiles => Set<PharmacyProfile>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<SearchHistory> SearchHistories => Set<SearchHistory>();
    public DbSet<Prediction> Predictions => Set<Prediction>();
    public DbSet<SystemLog> SystemLogs => Set<SystemLog>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<PharmacyLocationCache> PharmacyLocationCaches => Set<PharmacyLocationCache>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(x => x.FullName).HasMaxLength(150);
            entity.Property(x => x.CurrentLatitude).HasColumnType("float");
            entity.Property(x => x.CurrentLongitude).HasColumnType("float");
            entity.HasOne(x => x.PharmacyProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<PharmacyProfile>(x => x.AppUserId)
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
            entity.Property(x => x.IsApproved).HasColumnName("IsApproved");
            entity.HasIndex(x => x.ExternalPlaceId);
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
            entity.Property(x => x.ExpiryDateUtc).HasColumnType("date").HasColumnName("ExpiryDate");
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

        builder.Entity<Prediction>(entity =>
        {
            entity.Property(x => x.InputText).HasMaxLength(2000);
            entity.Property(x => x.OutputText).HasMaxLength(4000);
            entity.HasOne(x => x.User)
                .WithMany(x => x.Predictions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SystemLog>(entity =>
        {
            entity.Property(x => x.Level).HasMaxLength(50);
            entity.Property(x => x.Message).HasMaxLength(2000);
            entity.Property(x => x.Details).HasMaxLength(4000);
        });

        builder.Entity<ChatSession>(entity =>
        {
            entity.Property(x => x.Title).HasMaxLength(200);
            entity.HasOne(x => x.User)
                .WithMany(x => x.ChatSessions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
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
