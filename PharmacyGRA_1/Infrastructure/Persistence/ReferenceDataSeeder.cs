using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

internal static class ReferenceDataSeeder
{
    private const string PharmacyPassword = "Pharmacy@12345";
    private const string DemoUserPassword = "User@12345";
    private static readonly TimeSpan EndOfDay = new(23, 59, 59);

    private static readonly IReadOnlyList<ReferenceUserSeed> DemoUsers =
    [
        new(
            FullName: "مستخدم تجريبي - حلب",
            Email: "user.aleppo@pharmacygra.local",
            PhoneNumber: "0991000001",
            Latitude: 36.2011000,
            Longitude: 37.0976000,
            MedicalProfile: new ReferenceMedicalProfileSeed(
                DateOnly.Parse("1998-03-12"),
                BloodTypes.OPositive,
                ["حساسية من البنسلين"],
                ["ربو قصبي خفيف"],
                ["بخاخ سالبيوتامول عند الحاجة"],
                "أحمد محمد",
                "0992222222",
                "يفضل إظهار أقرب صيدلية مفتوحة عند البحث عن أدوية الربو.")),
        new(
            FullName: "مستخدم تجريبي - أعزاز",
            Email: "user.azaz@pharmacygra.local",
            PhoneNumber: "0991000002",
            Latitude: 36.5859000,
            Longitude: 37.0437000,
            MedicalProfile: null)
    ];

    private static readonly IReadOnlyList<ReferencePharmacySeed> PharmacySeeds =
    [
        new(
            OwnerFullName: "مدير صيدلية جميل عزالدين بركات",
            Email: "pharmacy.jamil.barakat@pharmacygra.local",
            PhoneNumber: "0215217496",
            PharmacyName: "صيدلية جميل عزالدين بركات",
            LicenseNumber: "ALP-REAL-001",
            City: "حلب",
            Area: "حلب الجديدة",
            Address: "53VV+W32، حي حلب الجديدة، حلب، سوريا",
            Latitude: 36.1947625,
            Longitude: 37.0926406,
            Description: "صيدلية معروفة في حي حلب الجديدة وتعمل على مدار الساعة.",
            HasDeliveryService: false,
            WorkingHours: CreateFullDayWeek(),
            InventoryItems: CreateInventory("Actidol", "Amoksiklav 1000", "Azithrocine 500", "Esocap 40", "Amlad 10")),
        new(
            OwnerFullName: "مدير صيدلية النور",
            Email: "pharmacy.alnour@pharmacygra.local",
            PhoneNumber: "0933342912",
            PharmacyName: "صيدلية النور",
            LicenseNumber: "ALP-REAL-002",
            City: "حلب",
            Area: "حلب الجديدة",
            Address: "شارع ابن عربي، حي حلب الجديدة، حلب، سوريا",
            Latitude: 36.2005882,
            Longitude: 37.0969319,
            Description: "صيدلية في حلب الجديدة قرب شارع المخفر والمشفى.",
            HasDeliveryService: true,
            WorkingHours: CreateClosedFridaySchedule(TimeSpan.FromHours(9.5), EndOfDay),
            InventoryItems: CreateInventory("Actidol", "AlliedSalbutamol 100", "Esocap 40", "Azithrocine 500", "ActazonePlus 15/850")),
        new(
            OwnerFullName: "مدير صيدلية الشافي",
            Email: "pharmacy.alshafi@pharmacygra.local",
            PhoneNumber: "0215225502",
            PharmacyName: "صيدلية الشافي",
            LicenseNumber: "ALP-REAL-003",
            City: "حلب",
            Area: "حلب الجديدة",
            Address: "طريق دارة عزة، حي حلب الجديدة، حلب، سوريا",
            Latitude: 36.2011515,
            Longitude: 37.0988813,
            Description: "صيدلية في حي حلب الجديدة على طريق دارة عزة.",
            HasDeliveryService: false,
            WorkingHours: CreateClosedFridaySchedule(TimeSpan.FromHours(10.5), TimeSpan.FromHours(22)),
            InventoryItems: CreateInventory("Amoksiklav 1000", "Amlad 10", "AlliedSalbutamol 100", "Abestol 40")),
        new(
            OwnerFullName: "مدير صيدلية الشرق الأوسط",
            Email: "pharmacy.middleeast@pharmacygra.local",
            PhoneNumber: "0215225401",
            PharmacyName: "صيدلية الشرق الأوسط",
            LicenseNumber: "ALP-REAL-004",
            City: "حلب",
            Area: "حلب الجديدة",
            Address: "الفتوحات المكية، حي حلب الجديدة، حلب، سوريا",
            Latitude: 36.2059038,
            Longitude: 37.0912206,
            Description: "صيدلية معروفة في حلب الجديدة وتخدم محيط الفتوحات المكية.",
            HasDeliveryService: false,
            WorkingHours: CreateDailySchedule(TimeSpan.FromHours(9), EndOfDay),
            InventoryItems: CreateInventory("Actidol", "Esocap 40", "Amlad 10", "Azithrocine 500")),
        new(
            OwnerFullName: "مدير صيدلية وليد خواتمي",
            Email: "pharmacy.khawatmi@pharmacygra.local",
            PhoneNumber: "0212222241",
            PharmacyName: "صيدلية وليد خواتمي",
            LicenseNumber: "ALP-REAL-005",
            City: "حلب",
            Area: "حي تشرين",
            Address: "647M+VHF، دوار المحافظة، حي تشرين، حلب، سوريا",
            Latitude: 36.2146875,
            Longitude: 37.1339219,
            Description: "صيدلية مركزية قرب دوار المحافظة، وتوفر خدمات سكر وضغط واستشارات عامة.",
            HasDeliveryService: false,
            WorkingHours: CreateSplitWeekSchedule(),
            InventoryItems: CreateInventory("ActazonePlus 15/850", "Amlad 10", "Esocap 40", "Abestol 40")),
        new(
            OwnerFullName: "مدير صيدلية يازجي",
            Email: "pharmacy.yazji@pharmacygra.local",
            PhoneNumber: "0212217730",
            PharmacyName: "صيدلية يازجي",
            LicenseNumber: "ALP-REAL-006",
            City: "حلب",
            Area: "حي تشرين",
            Address: "شارع الكلمة، حي تشرين، حلب، سوريا",
            Latitude: 36.2141687,
            Longitude: 37.1363906,
            Description: "صيدلية في حي تشرين ضمن مركز مدينة حلب.",
            HasDeliveryService: false,
            WorkingHours: CreateYazjiSchedule(),
            InventoryItems: CreateInventory("Actidol", "AlliedSalbutamol 100", "Amlad 10", "Azithrocine 500")),
        new(
            OwnerFullName: "مدير صيدلية براء قباني",
            Email: "pharmacy.baraqabbani@pharmacygra.local",
            PhoneNumber: "0943939709",
            PharmacyName: "صيدلية براء قباني",
            LicenseNumber: "ALP-REAL-007",
            City: "حلب",
            Area: "حي المحافظة",
            Address: "646Q+PWR، شارع زهير بن أبي سلمى، حلب، سوريا",
            Latitude: 36.2118625,
            Longitude: 37.1397656,
            Description: "صيدلية قرب شارع زهير بن أبي سلمى ضمن مركز المدينة.",
            HasDeliveryService: false,
            WorkingHours: CreateClosedFridaySchedule(TimeSpan.FromHours(11.5), EndOfDay),
            InventoryItems: CreateInventory("Actidol", "Amoksiklav 1000", "Esocap 40", "Acetalgin 10")),
        new(
            OwnerFullName: "مدير صيدلية بكار",
            Email: "pharmacy.bakkar.azaz@pharmacygra.local",
            PhoneNumber: "05050999908",
            PharmacyName: "صيدلية بكار",
            LicenseNumber: "AZZ-REAL-001",
            City: "أعزاز",
            Area: "مركز المدينة",
            Address: "H2PV+3XH، أعزاز، سوريا",
            Latitude: 36.5851875,
            Longitude: 37.0449844,
            Description: "صيدلية تعمل على مدار الساعة ضمن مركز مدينة أعزاز.",
            HasDeliveryService: false,
            WorkingHours: CreateFullDayWeek(),
            InventoryItems: CreateInventory("Actidol", "Amoksiklav 1000", "Azithrocine 500", "AlliedSalbutamol 100", "Esocap 40")),
        new(
            OwnerFullName: "مدير صيدلية الشفاء",
            Email: "pharmacy.shifa.azaz@pharmacygra.local",
            PhoneNumber: "0956710042",
            PharmacyName: "صيدلية الشفاء",
            LicenseNumber: "AZZ-REAL-002",
            City: "أعزاز",
            Area: "مركز المدينة",
            Address: "H2PR+7X2، أعزاز، سوريا",
            Latitude: 36.5856375,
            Longitude: 37.0423906,
            Description: "صيدلية في مركز أعزاز تخدم الأحياء المحيطة بالسوق الرئيسي.",
            HasDeliveryService: false,
            WorkingHours: CreateClosedFridaySchedule(TimeSpan.FromHours(9), TimeSpan.FromHours(22)),
            InventoryItems: CreateInventory("Actidol", "Amlad 10", "ActazonePlus 15/850", "Esocap 40"))
    ];

    private static readonly IReadOnlyList<ReferenceRatingSeed> RatingSeeds =
    [
        new("user.aleppo@pharmacygra.local", "pharmacy.alnour@pharmacygra.local", 5, "تعامل جيد وسرعة في الخدمة."),
        new("user.aleppo@pharmacygra.local", "pharmacy.khawatmi@pharmacygra.local", 5, "صيدلية موثوقة وسهلة الوصول."),
        new("user.aleppo@pharmacygra.local", "pharmacy.middleeast@pharmacygra.local", 4, "توفر جيد للأدوية الشائعة."),
        new("user.azaz@pharmacygra.local", "pharmacy.bakkar.azaz@pharmacygra.local", 5, "موقع واضح وخدمة مستمرة."),
        new("user.azaz@pharmacygra.local", "pharmacy.shifa.azaz@pharmacygra.local", 4, "صيدلية مناسبة للمنطقة وقريبة من المركز.")
    ];

    public static async Task SeedAsync(
        PharmacyDbContext context,
        UserManager<AppUser> userManager,
        CancellationToken cancellationToken = default)
    {
        await EnsureDemoUsersAsync(context, userManager, cancellationToken);
        await EnsurePharmaciesAsync(context, userManager, cancellationToken);
        await EnsureRatingsAsync(context, cancellationToken);
    }

    private static async Task EnsureDemoUsersAsync(
        PharmacyDbContext context,
        UserManager<AppUser> userManager,
        CancellationToken cancellationToken)
    {
        foreach (var seed in DemoUsers)
        {
            var user = await EnsureUserAccountAsync(
                userManager,
                seed.FullName,
                seed.Email,
                seed.PhoneNumber,
                DemoUserPassword,
                ApplicationRoles.User,
                cancellationToken);

            user.CurrentLatitude = seed.Latitude;
            user.CurrentLongitude = seed.Longitude;
            user.CurrentLocationAccuracyMeters = 20;
            user.CurrentLocationSource = UserLocationSources.BrowserGps;
            user.LastLocationUpdatedAtUtc ??= DateTime.UtcNow;

            if (seed.MedicalProfile is not null)
            {
                var medicalProfile = await context.UserMedicalProfiles
                    .FirstOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);

                if (medicalProfile is null)
                {
                    medicalProfile = new UserMedicalProfile
                    {
                        UserId = user.Id,
                        DateOfBirth = seed.MedicalProfile.DateOfBirth,
                        BloodType = seed.MedicalProfile.BloodType,
                        AllergiesSerialized = SerializeItems(seed.MedicalProfile.Allergies),
                        ChronicConditionsSerialized = SerializeItems(seed.MedicalProfile.ChronicConditions),
                        CurrentMedicationsSerialized = SerializeItems(seed.MedicalProfile.CurrentMedications),
                        EmergencyContactName = seed.MedicalProfile.EmergencyContactName,
                        EmergencyContactPhoneNumber = seed.MedicalProfile.EmergencyContactPhoneNumber,
                        EmergencyNotes = seed.MedicalProfile.EmergencyNotes,
                        LastUpdatedAtUtc = DateTime.UtcNow
                    };

                    await context.UserMedicalProfiles.AddAsync(medicalProfile, cancellationToken);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsurePharmaciesAsync(
        PharmacyDbContext context,
        UserManager<AppUser> userManager,
        CancellationToken cancellationToken)
    {
        var requiredMedicineNames = PharmacySeeds
            .SelectMany(x => x.InventoryItems)
            .Select(x => x.MedicineName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var medicines = await context.Medicines
            .AsNoTracking()
            .Where(x => requiredMedicineNames.Contains(x.Name))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var medicineLookup = medicines
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var pharmacySeed in PharmacySeeds)
        {
            var user = await EnsureUserAccountAsync(
                userManager,
                pharmacySeed.OwnerFullName,
                pharmacySeed.Email,
                pharmacySeed.PhoneNumber,
                PharmacyPassword,
                ApplicationRoles.Pharmacy,
                cancellationToken);

            var profile = await context.PharmacyProfiles
                .Include(x => x.WorkingHours)
                .Include(x => x.InventoryItems)
                .FirstOrDefaultAsync(x => x.AppUserId == user.Id, cancellationToken);

            if (profile is null)
            {
                profile = new PharmacyProfile
                {
                    AppUserId = user.Id
                };

                await context.PharmacyProfiles.AddAsync(profile, cancellationToken);
            }

            profile.PharmacyName = pharmacySeed.PharmacyName;
            profile.LicenseNumber = pharmacySeed.LicenseNumber;
            profile.City = pharmacySeed.City;
            profile.Area = pharmacySeed.Area;
            profile.Address = pharmacySeed.Address;
            profile.Description = pharmacySeed.Description;
            profile.IsApproved = true;
            profile.Latitude = pharmacySeed.Latitude;
            profile.Longitude = pharmacySeed.Longitude;
            profile.TimeZoneId = "Syria Standard Time";
            profile.LocationSource = PharmacyLocationSources.Manual;
            profile.IsLocationVerified = true;
            profile.LocationAccuracyMeters = 25;
            profile.LocationVerifiedAtUtc ??= DateTime.UtcNow;
            profile.LocationSyncedAtUtc ??= DateTime.UtcNow;
            profile.HasDeliveryService = pharmacySeed.HasDeliveryService;

            if (profile.WorkingHours.Count == 0)
            {
                foreach (var period in pharmacySeed.WorkingHours)
                {
                    profile.WorkingHours.Add(new WorkingHour
                    {
                        PharmacyProfile = profile,
                        DayOfWeek = period.DayOfWeek,
                        OpenTime = period.OpenTime,
                        CloseTime = period.CloseTime,
                        IsClosed = period.IsClosed
                    });
                }
            }

            if (profile.InventoryItems.Count == 0)
            {
                foreach (var inventorySeed in pharmacySeed.InventoryItems)
                {
                    if (!medicineLookup.TryGetValue(inventorySeed.MedicineName, out var medicine))
                    {
                        throw new InvalidOperationException($"Medicine '{inventorySeed.MedicineName}' was not found in the imported catalog.");
                    }

                    profile.InventoryItems.Add(new InventoryItem
                    {
                        PharmacyProfile = profile,
                        MedicineId = medicine.Id,
                        Quantity = inventorySeed.Quantity,
                        UnitPrice = medicine.SellingPrice > 0 ? medicine.SellingPrice : inventorySeed.FallbackUnitPrice,
                        IsAvailable = true,
                        ExpiryDateUtc = inventorySeed.ExpiryDateUtc,
                        LowStockThreshold = inventorySeed.LowStockThreshold,
                        LastRestockedAtUtc = DateTime.UtcNow.Date
                    });
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureRatingsAsync(PharmacyDbContext context, CancellationToken cancellationToken)
    {
        var userEmails = RatingSeeds.Select(r => r.UserEmail).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var pharmacyEmails = RatingSeeds.Select(r => r.PharmacyEmail).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var userLookup = await context.Users
            .AsNoTracking()
            .Where(x => x.Email != null && userEmails.Contains(x.Email))
            .ToDictionaryAsync(x => x.Email!, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var pharmacyLookup = await context.PharmacyProfiles
            .AsNoTracking()
            .Join(context.Users.AsNoTracking(), profile => profile.AppUserId, user => user.Id, (profile, user) => new { profile.Id, user.Email })
            .Where(x => x.Email != null && pharmacyEmails.Contains(x.Email))
            .ToDictionaryAsync(x => x.Email!, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var ratingSeed in RatingSeeds)
        {
            if (!userLookup.TryGetValue(ratingSeed.UserEmail, out var userId) ||
                !pharmacyLookup.TryGetValue(ratingSeed.PharmacyEmail, out var pharmacyId))
            {
                continue;
            }

            var existing = await context.Ratings
                .FirstOrDefaultAsync(x => x.UserId == userId && x.PharmacyProfileId == pharmacyId, cancellationToken);

            if (existing is null)
            {
                await context.Ratings.AddAsync(new Rating
                {
                    UserId = userId,
                    PharmacyProfileId = pharmacyId,
                    Score = ratingSeed.Score,
                    Comment = ratingSeed.Comment
                }, cancellationToken);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<AppUser> EnsureUserAccountAsync(
        UserManager<AppUser> userManager,
        string fullName,
        string email,
        string phoneNumber,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        var user = await userManager.Users.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        var isNewUser = false;

        if (user is null)
        {
            user = new AppUser
            {
                FullName = fullName,
                Email = email,
                UserName = email,
                PhoneNumber = phoneNumber,
                PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(phoneNumber),
                EmailConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password);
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

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", roleResult.Errors.Select(x => x.Description)));
            }
        }

        return user;
    }

    private static string? SerializeItems(IReadOnlyList<string> items) =>
        items.Count == 0 ? null : string.Join("||", items.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));

    private static IReadOnlyList<ReferenceWorkingHourSeed> CreateFullDayWeek()
    {
        var days = Enum.GetValues<DayOfWeek>();
        return days.Select(day => new ReferenceWorkingHourSeed(day, TimeSpan.Zero, EndOfDay, false)).ToList();
    }

    private static IReadOnlyList<ReferenceWorkingHourSeed> CreateDailySchedule(TimeSpan openTime, TimeSpan closeTime)
    {
        var days = Enum.GetValues<DayOfWeek>();
        return days.Select(day => new ReferenceWorkingHourSeed(day, openTime, closeTime, false)).ToList();
    }

    private static IReadOnlyList<ReferenceWorkingHourSeed> CreateClosedFridaySchedule(TimeSpan openTime, TimeSpan closeTime)
    {
        var days = Enum.GetValues<DayOfWeek>()
            .Where(day => day != DayOfWeek.Friday)
            .Select(day => new ReferenceWorkingHourSeed(day, openTime, closeTime, false))
            .ToList();

        return days;
    }

    private static IReadOnlyList<ReferenceWorkingHourSeed> CreateSplitWeekSchedule() =>
    [
        new(DayOfWeek.Saturday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Saturday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Sunday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Sunday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Monday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Tuesday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Tuesday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Wednesday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Wednesday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Thursday, TimeSpan.FromHours(9), TimeSpan.FromHours(14), false),
        new(DayOfWeek.Thursday, TimeSpan.FromHours(16), EndOfDay, false),
        new(DayOfWeek.Friday, TimeSpan.FromHours(16), EndOfDay, false)
    ];

    private static IReadOnlyList<ReferenceWorkingHourSeed> CreateYazjiSchedule() =>
    [
        new(DayOfWeek.Saturday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Sunday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Tuesday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Wednesday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Thursday, TimeSpan.FromHours(9), TimeSpan.FromHours(23), false),
        new(DayOfWeek.Friday, TimeSpan.FromHours(12), TimeSpan.FromHours(19), false)
    ];

    private static IReadOnlyList<ReferenceInventorySeed> CreateInventory(params string[] medicineNames)
    {
        var result = new List<ReferenceInventorySeed>();
        for (var index = 0; index < medicineNames.Length; index++)
        {
            result.Add(new ReferenceInventorySeed(
                medicineNames[index],
                Quantity: 8 + (index * 3),
                LowStockThreshold: 4,
                FallbackUnitPrice: 0,
                ExpiryDateUtc: DateTime.UtcNow.Date.AddMonths(8 + index)));
        }

        return result;
    }

    private sealed record ReferenceUserSeed(
        string FullName,
        string Email,
        string PhoneNumber,
        double Latitude,
        double Longitude,
        ReferenceMedicalProfileSeed? MedicalProfile);

    private sealed record ReferenceMedicalProfileSeed(
        DateOnly DateOfBirth,
        string BloodType,
        IReadOnlyList<string> Allergies,
        IReadOnlyList<string> ChronicConditions,
        IReadOnlyList<string> CurrentMedications,
        string EmergencyContactName,
        string EmergencyContactPhoneNumber,
        string EmergencyNotes);

    private sealed record ReferencePharmacySeed(
        string OwnerFullName,
        string Email,
        string PhoneNumber,
        string PharmacyName,
        string LicenseNumber,
        string City,
        string Area,
        string Address,
        double Latitude,
        double Longitude,
        string Description,
        bool HasDeliveryService,
        IReadOnlyList<ReferenceWorkingHourSeed> WorkingHours,
        IReadOnlyList<ReferenceInventorySeed> InventoryItems);

    private sealed record ReferenceWorkingHourSeed(
        DayOfWeek DayOfWeek,
        TimeSpan OpenTime,
        TimeSpan CloseTime,
        bool IsClosed);

    private sealed record ReferenceInventorySeed(
        string MedicineName,
        int Quantity,
        int LowStockThreshold,
        decimal FallbackUnitPrice,
        DateTime ExpiryDateUtc);

    private sealed record ReferenceRatingSeed(
        string UserEmail,
        string PharmacyEmail,
        int Score,
        string? Comment);
}
