using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var adminAccountOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminAccountOptions>>().Value;
        await EnsureDatabaseExistsAsync(context, cancellationToken);
        if (await MigrationHistoryExistsAsync(context, cancellationToken))
        {
            await ReconcileLegacyMigrationHistoryAsync(context, cancellationToken);
        }
        var dbOptions = scope.ServiceProvider.GetRequiredService<DbContextOptions<PharmacyDbContext>>();
        await using (var migrationContext = new PharmacyDbContext(dbOptions))
        {
            await migrationContext.Database.MigrateAsync(cancellationToken);
        }
        await EnsurePharmacyLocationCacheTableAsync(context, cancellationToken);
        await RemoveLeakedGoogleApiKeysFromCacheAsync(context, cancellationToken);
        await EnsureUserFeaturesSchemaAsync(context, cancellationToken);

        foreach (var role in ApplicationRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        await EnsureProfileRolesAsync(context, userManager, cancellationToken);
        await EnsureAdminAccountAsync(userManager, adminAccountOptions);
        await EnsureMedicineCatalogAsync(scope.ServiceProvider, cancellationToken);
        await EnsureMedicineImagesStoredInDatabaseAsync(
            context,
            scope.ServiceProvider,
            cancellationToken);
    }

    private static async Task EnsureMedicineImagesStoredInDatabaseAsync(
        PharmacyDbContext context,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        const string legacyPrefix = "/uploads/medicines/";
        const long maxImageSize = 5 * 1024 * 1024;

        var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
        var legacyDirectory = Path.Combine(
            environment.ContentRootPath,
            "wwwroot",
            "uploads",
            "medicines");
        var filesByMedicineId = Directory.Exists(legacyDirectory)
            ? Directory.EnumerateFiles(legacyDirectory)
                .Select(path => new
                {
                    Path = path,
                    Parsed = Guid.TryParse(
                        Path.GetFileNameWithoutExtension(path),
                        out var medicineId),
                    MedicineId = medicineId
                })
                .Where(file => file.Parsed)
                .GroupBy(file => file.MedicineId)
                .ToDictionary(group => group.Key, group => group.First().Path)
            : new Dictionary<Guid, string>();
        var fileMedicineIds = filesByMedicineId.Keys.ToArray();

        var medicines = await context.Medicines
            .Where(medicine =>
                medicine.ImageData == null &&
                ((medicine.ImageUrl != null &&
                  medicine.ImageUrl.StartsWith(legacyPrefix)) ||
                 fileMedicineIds.Contains(medicine.Id)))
            .ToListAsync(cancellationToken);

        if (medicines.Count == 0)
        {
            return;
        }

        var logger = serviceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MedicineImageBootstrap");
        var imported = 0;

        foreach (var medicine in medicines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var filePath = filesByMedicineId.GetValueOrDefault(medicine.Id);

            if (filePath is null && medicine.ImageUrl is not null)
            {
                filePath = Path.Combine(
                    legacyDirectory,
                    Path.GetFileName(medicine.ImageUrl));
            }

            if (filePath is null)
            {
                continue;
            }

            var fileName = Path.GetFileName(filePath);
            var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => null
            };

            if (contentType is null || string.IsNullOrWhiteSpace(fileName))
            {
                continue;
            }

            var fileInfo = new FileInfo(filePath);

            if (!fileInfo.Exists ||
                fileInfo.Length <= 0 ||
                fileInfo.Length > maxImageSize)
            {
                continue;
            }

            medicine.ImageData = await File.ReadAllBytesAsync(
                filePath,
                cancellationToken);
            medicine.ImageContentType = contentType;
            medicine.ImageUrl = $"/api/Medicines/{medicine.Id}/image";
            imported++;
        }

        if (imported == 0)
        {
            return;
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Imported {Count} legacy medicine images into the database.",
            imported);
    }

    private static async Task EnsureMedicineCatalogAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue("MedicineCatalog:ImportOnStartup", true))
        {
            return;
        }

        var configuredPath = configuration["MedicineCatalog:BootstrapFile"]?.Trim();
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException("MedicineCatalog:BootstrapFile is not configured.");
        }

        var normalizedPath = configuredPath.Replace('/', Path.DirectorySeparatorChar);
        var catalogPath = Path.IsPathRooted(normalizedPath)
            ? normalizedPath
            : Path.Combine(AppContext.BaseDirectory, normalizedPath);

        if (!File.Exists(catalogPath))
        {
            throw new FileNotFoundException(
                "The configured medicine catalog bootstrap file was not found.",
                catalogPath);
        }

        var importer = serviceProvider.GetRequiredService<IMedicineCatalogImportService>();
        await using var stream = File.OpenRead(catalogPath);
        var result = await importer.ImportAsync(
            Guid.Empty,
            Path.GetFileName(catalogPath),
            stream,
            dryRun: false,
            cancellationToken);

        var logger = serviceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MedicineCatalogBootstrap");
        logger.LogInformation(
            "Medicine catalog bootstrap completed. Already imported: {AlreadyImported}; rows: {RowsRead}; inserted: {Inserted}; updated: {Updated}; Arabic names: {ArabicNames}.",
            result.AlreadyImported,
            result.RowsRead,
            result.InsertedCount,
            result.UpdatedCount,
            result.ArabicNamesImportedCount);
    }

    private static async Task EnsureProfileRolesAsync(
        PharmacyDbContext context,
        UserManager<AppUser> userManager,
        CancellationToken cancellationToken)
    {
        var assignments = new[]
        {
            (Role: ApplicationRoles.Pharmacy, UserIds: await context.PharmacyProfiles.AsNoTracking().Select(x => x.AppUserId).ToListAsync(cancellationToken)),
            (Role: ApplicationRoles.Organization, UserIds: await context.OrganizationProfiles.AsNoTracking().Select(x => x.AppUserId).ToListAsync(cancellationToken)),
            (Role: ApplicationRoles.Warehouse, UserIds: await context.WarehouseProfiles.AsNoTracking().Select(x => x.AppUserId).ToListAsync(cancellationToken)),
            (Role: ApplicationRoles.Representative, UserIds: await context.WarehouseRepresentativeProfiles.AsNoTracking().Select(x => x.AppUserId).ToListAsync(cancellationToken))
        };

        foreach (var assignment in assignments)
        {
            foreach (var userId in assignment.UserIds.Distinct())
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user is null || await userManager.IsInRoleAsync(user, assignment.Role)) continue;

                var result = await userManager.AddToRoleAsync(user, assignment.Role);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to restore the {assignment.Role} role for {userId}: " +
                        string.Join(", ", result.Errors.Select(x => x.Description)));
                }
            }
        }
    }

    private static async Task EnsureDatabaseExistsAsync(
        PharmacyDbContext context,
        CancellationToken cancellationToken)
    {
        var configuredConnection = context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("The database connection string is missing.");
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(configuredConnection);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("The database name is missing from the connection string.");
        }

        builder.InitialCatalog = "master";
        var isLocalDb = builder.DataSource.Contains("(localdb)", StringComparison.OrdinalIgnoreCase);
        Microsoft.Data.SqlClient.SqlException? lastException = null;

        // LocalDB may need a few seconds to recover when Visual Studio stops and
        // immediately starts the API again. Raw SqlConnection.OpenAsync does not
        // use EF Core's configured execution strategy, so retry this bootstrap
        // connection explicitly instead of crashing on the first startup race.
        for (var attempt = 1; attempt <= (isLocalDb ? 4 : 1); attempt++)
        {
            await using var connection = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
            try
            {
                await connection.OpenAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    IF DB_ID(@databaseName) IS NULL
                    BEGIN
                        DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@databaseName);
                        EXEC(@sql);
                    END
                    """;
                command.Parameters.AddWithValue("@databaseName", databaseName);
                await command.ExecuteNonQueryAsync(cancellationToken);
                return;
            }
            catch (Microsoft.Data.SqlClient.SqlException exception) when (isLocalDb)
            {
                lastException = exception;
                if (attempt == 4)
                {
                    break;
                }
                await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
            }
        }

        throw new InvalidOperationException(
            "MSSQLLocalDB could not be started after several attempts. Stop duplicate API/debug sessions, " +
            "then run 'sqllocaldb stop MSSQLLocalDB -k' followed by 'sqllocaldb start MSSQLLocalDB'.",
            lastException);
    }

    private static async Task<bool> MigrationHistoryExistsAsync(
        PharmacyDbContext context,
        CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var openedHere = connection.State != System.Data.ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT CASE WHEN OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL THEN 0 ELSE 1 END";
            return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 1;
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static async Task ReconcileLegacyMigrationHistoryAsync(
        PharmacyDbContext context,
        CancellationToken cancellationToken)
    {
        // Some development databases received the prescription tables through
        // the schema compatibility bootstrap before their migrations were
        // recorded. Record only migrations whose complete table set exists so
        // EF does not attempt to create the same objects again.
        const string sql = """
            IF EXISTS (SELECT 1 FROM sys.tables WHERE [name] = N'PrescriptionOrders')
               AND NOT EXISTS (
                   SELECT 1 FROM [__EFMigrationsHistory]
                   WHERE [MigrationId] = N'20260728091202_AddSmartPrescriptionWorkflow'
               )
            BEGIN
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260728091202_AddSmartPrescriptionWorkflow', N'10.0.5');
            END

            IF EXISTS (SELECT 1 FROM sys.tables WHERE [name] = N'MedicationReminders')
               AND COL_LENGTH('dbo.MedicationReminders', 'LastDoseReminderAtUtc') IS NOT NULL
               AND COL_LENGTH('dbo.MedicationReminders', 'RefillNotificationSentAtUtc') IS NOT NULL
               AND NOT EXISTS (
                   SELECT 1 FROM [__EFMigrationsHistory]
                   WHERE [MigrationId] = N'20260728092820_AddPrescriptionReminderDelivery'
               )
            BEGIN
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260728092820_AddPrescriptionReminderDelivery', N'10.0.5');
            END
            """;

        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    private static async Task EnsureAdminAccountAsync(UserManager<AppUser> userManager, AdminAccountOptions options)
    {
        if (!options.Enabled)
        {
            return;
        }

        var email = options.Email.Trim();
        var fullName = options.FullName.Trim();
        var phoneNumber = options.PhoneNumber.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(options.Password) || string.IsNullOrWhiteSpace(fullName))
        {
            throw new InvalidOperationException("AdminAccount configuration is incomplete.");
        }

        var user = await userManager.Users.FirstOrDefaultAsync(x => x.Email == email);
        var isNewUser = false;

        if (user is null)
        {
            user = new AppUser
            {
                Id = Guid.NewGuid(),
                FullName = fullName,
                Email = email,
                UserName = email,
                PhoneNumber = phoneNumber,
                EmailConfirmed = true,
                PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(phoneNumber),
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, options.Password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", createResult.Errors.Select(x => x.Description)));
            }

            isNewUser = true;
        }

        var changed = false;

        if (!string.Equals(user.FullName, fullName, StringComparison.Ordinal))
        {
            user.FullName = fullName;
            changed = true;
        }

        if (!string.Equals(user.UserName, email, StringComparison.OrdinalIgnoreCase))
        {
            user.UserName = email;
            changed = true;
        }

        if (!string.Equals(user.PhoneNumber, phoneNumber, StringComparison.Ordinal))
        {
            user.PhoneNumber = phoneNumber;
            user.PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(phoneNumber);
            changed = true;
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            changed = true;
        }

        if (!user.IsActive)
        {
            user.IsActive = true;
            changed = true;
        }

        if (changed && !isNewUser)
        {
            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", updateResult.Errors.Select(x => x.Description)));
            }
        }

        if (!isNewUser && !await userManager.CheckPasswordAsync(user, options.Password))
        {
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await userManager.ResetPasswordAsync(user, resetToken, options.Password);
            if (!resetResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", resetResult.Errors.Select(x => x.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, ApplicationRoles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(user, ApplicationRoles.Admin);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", roleResult.Errors.Select(x => x.Description)));
            }
        }
    }

    private static async Task EnsurePharmacyLocationCacheTableAsync(PharmacyDbContext context, CancellationToken cancellationToken)
    {
        const string sql = """
            IF OBJECT_ID(N'[dbo].[PharmacyLocationCaches]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[PharmacyLocationCaches]
                (
                    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                    [CreatedAtUtc] DATETIME2 NOT NULL,
                    [PlaceId] NVARCHAR(150) NOT NULL,
                    [Name] NVARCHAR(300) NOT NULL,
                    [Address] NVARCHAR(500) NULL,
                    [Latitude] FLOAT NOT NULL,
                    [Longitude] FLOAT NOT NULL,
                    [Rating] FLOAT NOT NULL,
                    [TotalRatings] INT NOT NULL,
                    [IsOpenNow] BIT NOT NULL,
                    [TypesJson] NVARCHAR(4000) NULL,
                    [PhotoUrl] NVARCHAR(2000) NULL,
                    [GoogleMapsUrl] NVARCHAR(2000) NULL,
                    [LastUpdatedUtc] DATETIME2 NOT NULL
                );
                CREATE UNIQUE INDEX [IX_PharmacyLocationCaches_PlaceId] ON [dbo].[PharmacyLocationCaches]([PlaceId]);
            END
            """;

        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    private static async Task RemoveLeakedGoogleApiKeysFromCacheAsync(
        PharmacyDbContext context,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE [dbo].[PharmacyLocationCaches]
            SET [PhotoUrl] = NULL
            WHERE [PhotoUrl] LIKE '%maps.googleapis.com%'
              AND [PhotoUrl] LIKE '%key=%';
            """;

        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }

    private static async Task EnsureUserFeaturesSchemaAsync(PharmacyDbContext context, CancellationToken cancellationToken)
    {
        const string schemaSql = """
            IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLatitude') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLatitude] FLOAT NULL;

                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLongitude') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLongitude] FLOAT NULL;

                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLocationAccuracyMeters') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLocationAccuracyMeters] FLOAT NULL;

                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLocationSource') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLocationSource] NVARCHAR(50) NOT NULL CONSTRAINT [DF_AspNetUsers_CurrentLocationSource] DEFAULT('Unknown');

                IF COL_LENGTH('dbo.AspNetUsers', 'LastLocationUpdatedAtUtc') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [LastLocationUpdatedAtUtc] DATETIME2 NULL;
            END

            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.Pharmacies', 'UserId') IS NULL
                   AND COL_LENGTH('dbo.Pharmacies', 'AppUserId') IS NOT NULL
                    EXEC sp_rename 'dbo.Pharmacies.AppUserId', 'UserId', 'COLUMN';

                IF COL_LENGTH('dbo.Pharmacies', 'LicenseNumber') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [LicenseNumber] NVARCHAR(100) NOT NULL CONSTRAINT [DF_Pharmacies_LicenseNumber] DEFAULT('');

                IF COL_LENGTH('dbo.Pharmacies', 'Description') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [Description] NVARCHAR(MAX) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'IsApproved') IS NULL
                   AND COL_LENGTH('dbo.Pharmacies', 'IsVerified') IS NOT NULL
                    EXEC sp_rename 'dbo.Pharmacies.IsVerified', 'IsApproved', 'COLUMN';

                IF COL_LENGTH('dbo.Pharmacies', 'IsApproved') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [IsApproved] BIT NOT NULL CONSTRAINT [DF_Pharmacies_IsApproved] DEFAULT(0);

                IF COL_LENGTH('dbo.Pharmacies', 'PhoneNumber') IS NOT NULL
                    ALTER TABLE [dbo].[Pharmacies] ALTER COLUMN [PhoneNumber] NVARCHAR(30) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'AverageRating') IS NOT NULL
                    ALTER TABLE [dbo].[Pharmacies] ALTER COLUMN [AverageRating] DECIMAL(5,2) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'Area') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [Area] NVARCHAR(100) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'Latitude') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [Latitude] FLOAT NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'Longitude') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [Longitude] FLOAT NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'ExternalPlaceId') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [ExternalPlaceId] NVARCHAR(150) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'LocationSyncedAtUtc') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [LocationSyncedAtUtc] DATETIME2 NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'TimeZoneId') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [TimeZoneId] NVARCHAR(100) NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'LocationSource') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [LocationSource] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Pharmacies_LocationSource] DEFAULT('Unknown');

                IF COL_LENGTH('dbo.Pharmacies', 'IsLocationVerified') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [IsLocationVerified] BIT NOT NULL CONSTRAINT [DF_Pharmacies_IsLocationVerified] DEFAULT(0);

                IF COL_LENGTH('dbo.Pharmacies', 'LocationAccuracyMeters') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [LocationAccuracyMeters] FLOAT NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'LocationVerifiedAtUtc') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [LocationVerifiedAtUtc] DATETIME2 NULL;

                IF COL_LENGTH('dbo.Pharmacies', 'HasDeliveryService') IS NULL
                    ALTER TABLE [dbo].[Pharmacies] ADD [HasDeliveryService] BIT NOT NULL CONSTRAINT [DF_Pharmacies_HasDeliveryService] DEFAULT(0);
            END

            IF OBJECT_ID(N'[dbo].[SearchHistories]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.SearchHistories', 'SearchType') IS NULL
                    ALTER TABLE [dbo].[SearchHistories] ADD [SearchType] NVARCHAR(50) NOT NULL CONSTRAINT [DF_SearchHistories_SearchType] DEFAULT('MedicineSearch');

                IF COL_LENGTH('dbo.SearchHistories', 'Latitude') IS NULL
                    ALTER TABLE [dbo].[SearchHistories] ADD [Latitude] FLOAT NULL;

                IF COL_LENGTH('dbo.SearchHistories', 'Longitude') IS NULL
                    ALTER TABLE [dbo].[SearchHistories] ADD [Longitude] FLOAT NULL;

                IF COL_LENGTH('dbo.SearchHistories', 'RadiusInMeters') IS NULL
                    ALTER TABLE [dbo].[SearchHistories] ADD [RadiusInMeters] INT NULL;

                IF COL_LENGTH('dbo.SearchHistories', 'ResultCount') IS NULL
                    ALTER TABLE [dbo].[SearchHistories] ADD [ResultCount] INT NOT NULL CONSTRAINT [DF_SearchHistories_ResultCount] DEFAULT(0);
            END

            IF OBJECT_ID(N'[dbo].[InventoryItems]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.InventoryItems', 'QuantityAvailable') IS NULL
                   AND COL_LENGTH('dbo.InventoryItems', 'Quantity') IS NOT NULL
                    EXEC sp_rename 'dbo.InventoryItems.Quantity', 'QuantityAvailable', 'COLUMN';

                IF COL_LENGTH('dbo.InventoryItems', 'SellingPrice') IS NULL
                   AND COL_LENGTH('dbo.InventoryItems', 'UnitPrice') IS NOT NULL
                    EXEC sp_rename 'dbo.InventoryItems.UnitPrice', 'SellingPrice', 'COLUMN';

                IF COL_LENGTH('dbo.InventoryItems', 'ExpiryDate') IS NULL
                   AND COL_LENGTH('dbo.InventoryItems', 'ExpiryDateUtc') IS NOT NULL
                    EXEC sp_rename 'dbo.InventoryItems.ExpiryDateUtc', 'ExpiryDate', 'COLUMN';

                IF COL_LENGTH('dbo.InventoryItems', 'LowStockThreshold') IS NULL
                    ALTER TABLE [dbo].[InventoryItems] ADD [LowStockThreshold] INT NOT NULL CONSTRAINT [DF_InventoryItems_LowStockThreshold] DEFAULT(5);

                IF COL_LENGTH('dbo.InventoryItems', 'LastRestockedAtUtc') IS NULL
                    ALTER TABLE [dbo].[InventoryItems] ADD [LastRestockedAtUtc] DATETIME2 NULL;
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[MedicineRequests]
                (
                    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                    [CreatedAtUtc] DATETIME2 NOT NULL,
                    [PharmacyProfileId] UNIQUEIDENTIFIER NOT NULL,
                    [UserId] UNIQUEIDENTIFIER NOT NULL,
                    [MedicineId] UNIQUEIDENTIFIER NOT NULL,
                    [RequestCode] NVARCHAR(50) NOT NULL,
                    [RequestedQuantity] INT NOT NULL,
                    [Note] NVARCHAR(1000) NULL,
                    [Status] NVARCHAR(50) NOT NULL,
                    [PharmacyResponseNote] NVARCHAR(1000) NULL,
                    [SuggestedAlternativeMedicineId] UNIQUEIDENTIFIER NULL,
                    [StatusUpdatedAtUtc] DATETIME2 NULL,
                    [RespondedAtUtc] DATETIME2 NULL,
                    [CancelledAtUtc] DATETIME2 NULL,
                    CONSTRAINT [FK_MedicineRequests_Pharmacies_PharmacyProfileId] FOREIGN KEY ([PharmacyProfileId]) REFERENCES [dbo].[Pharmacies]([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_MedicineRequests_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]),
                    CONSTRAINT [FK_MedicineRequests_Medicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [dbo].[Medicines]([Id]),
                    CONSTRAINT [FK_MedicineRequests_Medicines_SuggestedAlternativeMedicineId] FOREIGN KEY ([SuggestedAlternativeMedicineId]) REFERENCES [dbo].[Medicines]([Id])
                );
                CREATE INDEX [IX_MedicineRequests_PharmacyProfileId_Status] ON [dbo].[MedicineRequests]([PharmacyProfileId], [Status]);
                CREATE INDEX [IX_MedicineRequests_UserId_CreatedAtUtc] ON [dbo].[MedicineRequests]([UserId], [CreatedAtUtc]);
                CREATE UNIQUE INDEX [IX_MedicineRequests_RequestCode] ON [dbo].[MedicineRequests]([RequestCode]);
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.MedicineRequests', 'RequestCode') IS NULL
                    ALTER TABLE [dbo].[MedicineRequests] ADD [RequestCode] NVARCHAR(50) NOT NULL CONSTRAINT [DF_MedicineRequests_RequestCode] DEFAULT('');

                IF COL_LENGTH('dbo.MedicineRequests', 'SuggestedAlternativeMedicineId') IS NULL
                    ALTER TABLE [dbo].[MedicineRequests] ADD [SuggestedAlternativeMedicineId] UNIQUEIDENTIFIER NULL;

                IF COL_LENGTH('dbo.MedicineRequests', 'CancelledAtUtc') IS NULL
                    ALTER TABLE [dbo].[MedicineRequests] ADD [CancelledAtUtc] DATETIME2 NULL;
            END
            """;

        const string normalizationSql = """
            IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.AspNetUsers', 'CurrentLocationSource') IS NOT NULL
            BEGIN
                UPDATE [dbo].[AspNetUsers]
                SET [CurrentLocationSource] = CASE
                    WHEN [CurrentLatitude] IS NOT NULL AND [CurrentLongitude] IS NOT NULL THEN 'BrowserGps'
                    ELSE 'Unknown'
                END
                WHERE [CurrentLocationSource] IS NULL OR LTRIM(RTRIM([CurrentLocationSource])) = '';
            END

            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.Pharmacies', 'TimeZoneId') IS NOT NULL
            BEGIN
                UPDATE [dbo].[Pharmacies]
                SET [TimeZoneId] = 'Syria Standard Time'
                WHERE [TimeZoneId] IS NULL OR LTRIM(RTRIM([TimeZoneId])) = '';
            END

            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.Pharmacies', 'LocationSource') IS NOT NULL
            BEGIN
                UPDATE [dbo].[Pharmacies]
                SET [LocationSource] =
                    CASE
                        WHEN [Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [ExternalPlaceId] IS NOT NULL THEN 'GooglePlace'
                        WHEN [Latitude] IS NOT NULL AND [Longitude] IS NOT NULL THEN 'Manual'
                        ELSE 'Unknown'
                    END
                WHERE [LocationSource] IS NULL OR LTRIM(RTRIM([LocationSource])) = '';
            END

            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.Pharmacies', 'IsLocationVerified') IS NOT NULL
            BEGIN
                UPDATE [dbo].[Pharmacies]
                SET [IsLocationVerified] = CASE WHEN [ExternalPlaceId] IS NOT NULL THEN 1 ELSE 0 END
                WHERE [IsLocationVerified] = 0 AND [ExternalPlaceId] IS NOT NULL;
            END

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = 'IX_Pharmacies_ExternalPlaceId'
                  AND object_id = OBJECT_ID(N'[dbo].[Pharmacies]')
            )
            BEGIN
                CREATE INDEX [IX_Pharmacies_ExternalPlaceId] ON [dbo].[Pharmacies]([ExternalPlaceId]);
            END

            IF EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = 'IX_WorkingHours_PharmacyProfileId_DayOfWeek'
                  AND object_id = OBJECT_ID(N'[dbo].[WorkingHours]')
            )
            BEGIN
                DROP INDEX [IX_WorkingHours_PharmacyProfileId_DayOfWeek] ON [dbo].[WorkingHours];
            END

            IF COL_LENGTH('dbo.WorkingHours', 'OpenAt') IS NULL
               AND COL_LENGTH('dbo.WorkingHours', 'OpenTime') IS NOT NULL
            BEGIN
                EXEC sp_rename 'dbo.WorkingHours.OpenTime', 'OpenAt', 'COLUMN';
            END

            IF COL_LENGTH('dbo.WorkingHours', 'CloseAt') IS NULL
               AND COL_LENGTH('dbo.WorkingHours', 'CloseTime') IS NOT NULL
            BEGIN
                EXEC sp_rename 'dbo.WorkingHours.CloseTime', 'CloseAt', 'COLUMN';
            END

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = 'IX_WorkingHours_PharmacyProfileId_DayOfWeek_OpenTime'
                  AND object_id = OBJECT_ID(N'[dbo].[WorkingHours]')
            )
            BEGIN
                CREATE INDEX [IX_WorkingHours_PharmacyProfileId_DayOfWeek_OpenTime]
                    ON [dbo].[WorkingHours]([PharmacyProfileId], [DayOfWeek], [OpenAt]);
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.MedicineRequests', 'Status') IS NOT NULL
            BEGIN
                UPDATE [dbo].[MedicineRequests]
                SET [Status] = CASE
                    WHEN [Status] IN ('Accepted', 'Ready', 'ReadyForPickup', 'Fulfilled', 'Completed', 'Available', 'InStock') THEN 'Available'
                    WHEN [Status] IN ('Rejected', 'Unavailable', 'NotAvailable', 'OutOfStock') THEN 'Unavailable'
                    WHEN [Status] IN ('Seen', 'Pending') THEN 'Pending'
                    WHEN [Status] = 'Cancelled' THEN 'Cancelled'
                    ELSE [Status]
                END;
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.MedicineRequests', 'RespondedAtUtc') IS NOT NULL
            BEGIN
                UPDATE [dbo].[MedicineRequests]
                SET [RespondedAtUtc] = COALESCE([RespondedAtUtc], [StatusUpdatedAtUtc], [CreatedAtUtc])
                WHERE [Status] IN ('Available', 'Unavailable')
                  AND [RespondedAtUtc] IS NULL;
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.MedicineRequests', 'CancelledAtUtc') IS NOT NULL
            BEGIN
                UPDATE [dbo].[MedicineRequests]
                SET [CancelledAtUtc] = COALESCE([CancelledAtUtc], [StatusUpdatedAtUtc], [CreatedAtUtc])
                WHERE [Status] = 'Cancelled'
                  AND [CancelledAtUtc] IS NULL;
            END

            IF OBJECT_ID(N'[dbo].[MedicineRequests]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.MedicineRequests', 'RequestCode') IS NOT NULL
            BEGIN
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

                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = 'IX_MedicineRequests_RequestCode'
                      AND object_id = OBJECT_ID(N'[dbo].[MedicineRequests]')
                )
                BEGIN
                    CREATE UNIQUE INDEX [IX_MedicineRequests_RequestCode] ON [dbo].[MedicineRequests]([RequestCode]);
                END
            END
            """;

        await context.Database.ExecuteSqlRawAsync(schemaSql, cancellationToken);
        await context.Database.ExecuteSqlRawAsync(normalizationSql, cancellationToken);
    }
}




