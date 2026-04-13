using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        await context.Database.MigrateAsync(cancellationToken);
        await EnsurePharmacyLocationCacheTableAsync(context, cancellationToken);
        await EnsureUserFeaturesSchemaAsync(context, cancellationToken);

        foreach (var role in ApplicationRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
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

    private static async Task EnsureUserFeaturesSchemaAsync(PharmacyDbContext context, CancellationToken cancellationToken)
    {
        const string schemaSql = """
            IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLatitude') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLatitude] FLOAT NULL;

                IF COL_LENGTH('dbo.AspNetUsers', 'CurrentLongitude') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [CurrentLongitude] FLOAT NULL;

                IF COL_LENGTH('dbo.AspNetUsers', 'LastLocationUpdatedAtUtc') IS NULL
                    ALTER TABLE [dbo].[AspNetUsers] ADD [LastLocationUpdatedAtUtc] DATETIME2 NULL;
            END

            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
            BEGIN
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
            """;

        const string normalizationSql = """
            IF OBJECT_ID(N'[dbo].[Pharmacies]', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.Pharmacies', 'TimeZoneId') IS NOT NULL
            BEGIN
                UPDATE [dbo].[Pharmacies]
                SET [TimeZoneId] = 'Syria Standard Time'
                WHERE [TimeZoneId] IS NULL OR LTRIM(RTRIM([TimeZoneId])) = '';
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
            """;

        await context.Database.ExecuteSqlRawAsync(schemaSql, cancellationToken);
        await context.Database.ExecuteSqlRawAsync(normalizationSql, cancellationToken);
    }
}
