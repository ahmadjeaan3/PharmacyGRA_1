using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class MedicineImageImportService(
    PharmacyDbContext context,
    HttpClient httpClient,
    IHostEnvironment environment,
    IConfiguration configuration,
    ILogger<MedicineImageImportService> logger)
{
    private const string DailyMedBaseUrl =
        "https://dailymed.nlm.nih.gov/dailymed/services/v2";

    private const string TalorDataUrl =
        "https://serpapi.talordata.net/serp/v1/request";

    public async Task<MedicineImageImportResult> ImportAsync(
        int take = 5,
        CancellationToken cancellationToken = default)
    {
        take = Math.Clamp(take, 1, 100);

        var medicines = await context.Medicines
            .Where(x => string.IsNullOrWhiteSpace(x.ImageUrl))
            .OrderBy(x => x.Name)
            .Take(take)
            .ToListAsync(cancellationToken);

        var result = new MedicineImageImportResult
        {
            RequestedCount = medicines.Count
        };

        var webRoot = Path.Combine(
            environment.ContentRootPath,
            "wwwroot");

        var imagesDirectory = Path.Combine(
            webRoot,
            "uploads",
            "medicines");

        Directory.CreateDirectory(imagesDirectory);

        foreach (var medicine in medicines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var dailyMedImage =
                    await FindDailyMedImageAsync(
                        medicine,
                        cancellationToken);

                if (dailyMedImage is not null)
                {
                    var extension =
                        GetSafeExtension(
                            dailyMedImage.FileName);

                    var localFileName =
                        $"{medicine.Id}{extension}";

                    var physicalPath =
                        Path.Combine(
                            imagesDirectory,
                            localFileName);

                    var downloaded =
                        await DownloadImageAsync(
                            dailyMedImage.Url,
                            physicalPath,
                            cancellationToken);

                    if (downloaded)
                    {
                        medicine.ImageUrl =
                            $"/uploads/medicines/{localFileName}";

                        result.SuccessCount++;

                        result.Items.Add(
                            new MedicineImageImportItem
                            {
                                MedicineId = medicine.Id,
                                MedicineName = medicine.Name,
                                ArabicMedicineName = medicine.ArabicName,
                                Manufacturer = medicine.Manufacturer,
                                Capacity = medicine.Capacity,
                                DosageForm = medicine.DosageForm,
                                Status = "Imported",
                                Source = "DailyMed",
                                ImageUrl = medicine.ImageUrl,
                                SourceUrl = dailyMedImage.Url,
                                DailyMedSetId = dailyMedImage.SetId,
                                DailyMedTitle = dailyMedImage.Title,
                                SearchQuery = BuildExternalSearchQuery(medicine)
                            });

                        await Task.Delay(250, cancellationToken);
                        continue;
                    }
                }

                var searchQuery =
                    BuildExternalSearchQuery(medicine);

                var candidates =
                    await SearchTalorDataImagesWithFallbackAsync(
                        medicine,
                        cancellationToken);

                if (candidates.Count > 0)
                {
                    var bestCandidate =
                        candidates.FirstOrDefault(x =>
                            x.MatchType == "ExactProduct" ||
                            x.MatchType == "NameMatch" ||
                            x.MatchType == "ScientificMatch");

                    if (bestCandidate is not null)
                    {
                        var extension =
                            GetSafeExtension(
                                bestCandidate.OriginalUrl);

                        var localFileName =
                            $"{medicine.Id}{extension}";

                        var physicalPath =
                            Path.Combine(
                                imagesDirectory,
                                localFileName);

                        var downloaded =
                            await DownloadImageAsync(
                                bestCandidate.OriginalUrl,
                                physicalPath,
                                cancellationToken);

                        if (downloaded)
                        {
                            medicine.ImageUrl =
                                $"/uploads/medicines/{localFileName}";

                            result.SuccessCount++;

                            result.Items.Add(
                                new MedicineImageImportItem
                                {
                                    MedicineId = medicine.Id,
                                    MedicineName = medicine.Name,
                                    ArabicMedicineName = medicine.ArabicName,
                                    Manufacturer = medicine.Manufacturer,
                                    Capacity = medicine.Capacity,
                                    DosageForm = medicine.DosageForm,
                                    Status = "Imported",
                                    Source = "TalorData",
                                    SearchQuery = searchQuery,
                                    ImageUrl = medicine.ImageUrl,
                                    SourceUrl = bestCandidate.OriginalUrl,
                                    CandidateImages = candidates
                                });

                            await Task.Delay(
                                250,
                                cancellationToken);

                            continue;
                        }
                    }
                }

                result.NeedsReviewCount++;

                result.Items.Add(
                    new MedicineImageImportItem
                    {
                        MedicineId = medicine.Id,
                        MedicineName = medicine.Name,
                        ArabicMedicineName = medicine.ArabicName,
                        Manufacturer = medicine.Manufacturer,
                        Capacity = medicine.Capacity,
                        DosageForm = medicine.DosageForm,
                        Status = candidates.Count > 0
                            ? "NeedsReview"
                            : "NotFound",
                        Source = candidates.Count > 0
                            ? "TalorData"
                            : null,
                        SearchQuery = searchQuery,
                        CandidateImages = candidates
                    });
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Could not process medicine image for {MedicineId} - {MedicineName}",
                    medicine.Id,
                    medicine.Name);

                result.FailedCount++;

                result.Items.Add(
                    new MedicineImageImportItem
                    {
                        MedicineId = medicine.Id,
                        MedicineName = medicine.Name,
                        ArabicMedicineName = medicine.ArabicName,
                        Manufacturer = medicine.Manufacturer,
                        Capacity = medicine.Capacity,
                        DosageForm = medicine.DosageForm,
                        Status = "Failed",
                        SearchQuery = BuildExternalSearchQuery(medicine),
                        Error = exception.Message
                    });
            }

            await Task.Delay(300, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return result;
    }

    private async Task<DailyMedImageResult?> FindDailyMedImageAsync(
        Medicine medicine,
        CancellationToken cancellationToken)
    {
        var searchTerms = new List<string>();

        if (!string.IsNullOrWhiteSpace(medicine.Name))
        {
            searchTerms.Add(medicine.Name.Trim());
        }

        if (!string.IsNullOrWhiteSpace(medicine.ScientificName))
        {
            var scientific = medicine.ScientificName.Trim();

            if (!searchTerms.Contains(
                    scientific,
                    StringComparer.OrdinalIgnoreCase))
            {
                searchTerms.Add(scientific);
            }
        }

        foreach (var searchTerm in searchTerms)
        {
            var candidates =
                await SearchSplsAsync(
                    searchTerm,
                    cancellationToken);

            if (candidates.Count == 0)
            {
                continue;
            }

            var orderedCandidates =
                candidates
                    .Select(x => new
                    {
                        Candidate = x,
                        Score = CalculateCandidateScore(
                            medicine,
                            x)
                    })
                    .OrderByDescending(x => x.Score)
                    .Take(5)
                    .ToList();

            foreach (var candidateItem in orderedCandidates)
            {
                if (candidateItem.Score < 2)
                {
                    continue;
                }

                var media =
                    await GetMediaAsync(
                        candidateItem.Candidate.SetId,
                        cancellationToken);

                var image =
                    media.FirstOrDefault(x =>
                        x.MimeType.StartsWith(
                            "image/",
                            StringComparison.OrdinalIgnoreCase));

                if (image is null)
                {
                    continue;
                }

                return new DailyMedImageResult
                {
                    SetId = candidateItem.Candidate.SetId,
                    Title = candidateItem.Candidate.Title,
                    FileName = image.Name,
                    Url = image.Url
                };
            }
        }

        return null;
    }

    private async Task<List<DailyMedSplItem>> SearchSplsAsync(
        string drugName,
        CancellationToken cancellationToken)
    {
        try
        {
            var encodedDrugName =
                Uri.EscapeDataString(drugName);

            var url =
                $"{DailyMedBaseUrl}/spls.json" +
                $"?drug_name={encodedDrugName}" +
                "&name_type=both" +
                "&pagesize=10" +
                "&page=1";

            using var response =
                await httpClient.GetAsync(
                    url,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            var json =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            using var document =
                JsonDocument.Parse(json);

            if (!document.RootElement.TryGetProperty(
                    "data",
                    out var data) ||
                data.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var results = new List<DailyMedSplItem>();

            foreach (var item in data.EnumerateArray())
            {
                var setId = ReadJsonString(item, "setid");
                var title = ReadJsonString(item, "title");

                if (string.IsNullOrWhiteSpace(setId))
                {
                    continue;
                }

                results.Add(
                    new DailyMedSplItem
                    {
                        SetId = setId,
                        Title = title ?? string.Empty
                    });
            }

            return results;
        }
        catch
        {
            return [];
        }
    }

    private async Task<List<DailyMedMediaItem>> GetMediaAsync(
        string setId,
        CancellationToken cancellationToken)
    {
        try
        {
            var url =
                $"{DailyMedBaseUrl}/spls/" +
                $"{Uri.EscapeDataString(setId)}/media.json";

            using var response =
                await httpClient.GetAsync(
                    url,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            var json =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            using var document =
                JsonDocument.Parse(json);

            if (!document.RootElement.TryGetProperty(
                    "data",
                    out var data))
            {
                return [];
            }

            if (data.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            if (!data.TryGetProperty(
                    "media",
                    out var media))
            {
                return [];
            }

            if (media.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var results =
                new List<DailyMedMediaItem>();

            foreach (var item in media.EnumerateArray())
            {
                var name = ReadJsonString(item, "name");
                var mimeType = ReadJsonString(item, "mime_type");
                var urlValue = ReadJsonString(item, "url");

                if (string.IsNullOrWhiteSpace(name) ||
                    string.IsNullOrWhiteSpace(urlValue))
                {
                    continue;
                }

                results.Add(
                    new DailyMedMediaItem
                    {
                        Name = name,
                        MimeType = mimeType ?? string.Empty,
                        Url = urlValue
                    });
            }

            return results;
        }
        catch
        {
            return [];
        }
    }

    private static readonly string[] BlockedImageHosts =
    [
        "scribd.com",
        "scribdassets.com",
        "pinterest.com",
        "pinimg.com",
        "facebook.com",
        "fbcdn.net",
        "instagram.com",
        "cdninstagram.com",
        "tiktok.com",
        "youtube.com",
        "ytimg.com",
        "wikipedia.org",
        "wikimedia.org"
    ];

    private async Task<List<MedicineImageCandidateDto>>
        SearchTalorDataImagesWithFallbackAsync(
            Medicine medicine,
            CancellationToken cancellationToken)
    {
        var queries =
            BuildExternalSearchQueries(
                medicine);

        foreach (var query in queries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            logger.LogInformation(
                "Trying TalorData query for {MedicineName}: {SearchQuery}",
                medicine.Name,
                query);

            var candidates =
                await SearchTalorDataImagesAsync(
                    medicine,
                    query,
                    cancellationToken);

            if (candidates.Count > 0)
            {
                logger.LogInformation(
                    "TalorData query returned {CandidateCount} usable candidates for {MedicineName}",
                    candidates.Count,
                    medicine.Name);

                return candidates;
            }

            await Task.Delay(
                200,
                cancellationToken);
        }

        return [];
    }

    private async Task<List<MedicineImageCandidateDto>>
        SearchTalorDataImagesAsync(
            Medicine medicine,
            string searchQuery,
            CancellationToken cancellationToken)
    {
        var apiToken =
            configuration["TalorData:ApiToken"];

        if (string.IsNullOrWhiteSpace(apiToken))
        {
            logger.LogWarning(
                "TalorData API token is missing. Add TalorData:ApiToken to User Secrets.");

            return [];
        }

        try
        {
            using var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    TalorDataUrl);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiToken);

            request.Content =
                new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["engine"] = "google_images",
                        ["q"] = searchQuery,
                        ["period_value"] = "1",
                        ["json"] = "1"
                    });

            using var response =
                await httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "TalorData search failed. Status: {StatusCode}. Query: {SearchQuery}",
                    (int)response.StatusCode,
                    searchQuery);

                return [];
            }

            var json =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            using var document =
                JsonDocument.Parse(json);

            var root =
                document.RootElement;

            JsonElement images;

            if (root.TryGetProperty(
                    "data",
                    out var data) &&
                data.ValueKind == JsonValueKind.Object &&
                data.TryGetProperty(
                    "images",
                    out var dataImages) &&
                dataImages.ValueKind == JsonValueKind.Array)
            {
                images = dataImages;
            }
            else if (
                root.TryGetProperty(
                    "images",
                    out var rootImages) &&
                rootImages.ValueKind == JsonValueKind.Array)
            {
                images = rootImages;
            }
            else if (
                root.TryGetProperty(
                    "result",
                    out var result) &&
                result.ValueKind == JsonValueKind.Object &&
                result.TryGetProperty(
                    "images",
                    out var resultImages) &&
                resultImages.ValueKind == JsonValueKind.Array)
            {
                images = resultImages;
            }
            else
            {
                return [];
            }

            var candidates =
                new List<MedicineImageCandidateDto>();

            foreach (var item in images.EnumerateArray())
            {
                var original =
                    ReadJsonString(
                        item,
                        "original");

                if (string.IsNullOrWhiteSpace(original))
                {
                    original =
                        ReadJsonString(
                            item,
                            "original_url");
                }

                if (!IsHttpUrl(original) ||
                    IsBlockedImageUrl(original))
                {
                    continue;
                }

                var sourcePage =
                    ReadJsonString(
                        item,
                        "link");

                if (IsBlockedImageUrl(sourcePage))
                {
                    continue;
                }

                var title =
                    ReadJsonString(
                        item,
                        "title");

                var thumbnail =
                    ReadJsonString(
                        item,
                        "image_url");

                if (string.IsNullOrWhiteSpace(thumbnail))
                {
                    thumbnail =
                        ReadJsonString(
                            item,
                            "image");
                }

                if (!IsHttpUrl(thumbnail) ||
                    IsBlockedImageUrl(thumbnail))
                {
                    thumbnail = null;
                }

                var isProduct =
                    string.Equals(
                        ReadJsonString(
                            item,
                            "is_product"),
                        "true",
                        StringComparison.OrdinalIgnoreCase);

                var rank =
                    ReadJsonInt32(
                        item,
                        "rank");

                var width =
                    ReadJsonInt32(
                        item,
                        "original_width");

                var height =
                    ReadJsonInt32(
                        item,
                        "original_height");

                if (width.HasValue &&
                    height.HasValue &&
                    (width.Value < 220 ||
                     height.Value < 220))
                {
                    continue;
                }

                var searchableText =
                    NormalizeForMatch(
                        $"{title} {sourcePage} {original}");

                // فلترة خفيفة فقط:
                // نرفض النتائج الواضحة غير الدوائية،
                // لكن لا نفرض تطابقاً صارماً للتركيز أو الشركة.
                if (ContainsBlockedProductTerms(searchableText))
                {
                    continue;
                }

                var matchType =
                    DetermineSimpleMatchType(
                        medicine,
                        title,
                        sourcePage,
                        original);

                var score =
                    CalculateSimpleCandidateScore(
                        medicine,
                        title,
                        sourcePage,
                        original,
                        isProduct,
                        width,
                        height);

                // نحتفظ بالنتائج المعقولة حتى لو لم تكن مطابقة 100%.
                if (score < 3)
                {
                    continue;
                }

                candidates.Add(
                    new MedicineImageCandidateDto
                    {
                        OriginalUrl = original!,
                        ThumbnailUrl = thumbnail,
                        SourcePageUrl =
                            IsHttpUrl(sourcePage)
                                ? sourcePage
                                : null,
                        Title = title,
                        MatchType = matchType,
                        IsExactProduct =
                            matchType == "ExactProduct",
                        CanApprove = true,
                        ApprovalNote =
                            matchType == "ExactProduct"
                                ? "Commercial name appears to match."
                                : "Review the image visually before approving.",
                        IsProduct = isProduct,
                        Rank = rank,
                        Width = width,
                        Height = height,
                        MatchScore = score
                    });
            }

            return candidates
                .OrderByDescending(x => x.IsExactProduct)
                .ThenByDescending(x => x.MatchScore)
                .ThenByDescending(x => x.IsProduct)
                .ThenBy(x => x.Rank ?? int.MaxValue)
                .Take(5)
                .ToList();
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                "TalorData image search timed out for {SearchQuery}",
                searchQuery);

            return [];
        }
        catch (JsonException exception)
        {
            logger.LogWarning(
                exception,
                "TalorData returned invalid JSON for {SearchQuery}",
                searchQuery);

            return [];
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "HTTP error while searching TalorData for {SearchQuery}",
                searchQuery);

            return [];
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "TalorData image search failed for {SearchQuery}",
                searchQuery);

            return [];
        }
    }

    private static bool IsBlockedImageUrl(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        var host =
            uri.Host
                .Trim()
                .ToLowerInvariant();

        return BlockedImageHosts.Any(blocked =>
            host.Equals(
                blocked,
                StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(
                "." + blocked,
                StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsLikelyMedicineMatch(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var searchableText =
            $"{title} {sourcePage} {original}"
                .ToLowerInvariant();

        if (ContainsBlockedProductTerms(
                searchableText))
        {
            return false;
        }

        if (HasConflictingStrength(
                medicine,
                title,
                sourcePage,
                original))
        {
            return false;
        }

        if (HasDosageFormConflict(
                medicine,
                title,
                sourcePage,
                original))
        {
            return false;
        }

        var normalizedName =
            NormalizeForMatch(
                medicine.Name);

        var normalizedScientific =
            NormalizeForMatch(
                medicine.ScientificName);

        var normalizedDosageForm =
            NormalizeForMatch(
                medicine.DosageForm);

        var fullNameMatch =
            !string.IsNullOrWhiteSpace(
                normalizedName) &&
            searchableText.Contains(
                normalizedName,
                StringComparison.OrdinalIgnoreCase);

        var scientificMatch =
            !string.IsNullOrWhiteSpace(
                normalizedScientific) &&
            searchableText.Contains(
                normalizedScientific,
                StringComparison.OrdinalIgnoreCase);

        var strengthMatch =
            HasMatchingStrength(
                medicine,
                title,
                sourcePage,
                original);

        var dosageFormMatch =
            !string.IsNullOrWhiteSpace(
                normalizedDosageForm) &&
            searchableText.Contains(
                normalizedDosageForm,
                StringComparison.OrdinalIgnoreCase);

        // الاسم التجاري الكامل يكفي، بشرط عدم وجود تعارض بالتركيز.
        if (fullNameMatch)
        {
            return true;
        }

        // عند الاعتماد على الاسم العلمي نطلب تركيزاً مطابقاً
        // أو شكل جرعة واضحاً مع عدم وجود تعارض.
        return scientificMatch &&
               (strengthMatch || dosageFormMatch);
    }

    private static bool ContainsBlockedProductTerms(
        string text)
    {
        string[] blockedTerms =
        [
            "cleaner",
            "cleaning",
            "detergent",
            "dishwashing",
            "dish washer",
            "cremoso",
            "cream cleaner",
            "bleach",
            "soap",
            "shampoo",
            "cosmetic",
            "makeup",
            "perfume",
            "deodorant",
            "skincare",
            "skin care",
            "household",
            "kitchen cleaner"
        ];

        return blockedTerms.Any(term =>
            text.Contains(
                term,
                StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeForMatch(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized =
            value.Trim();

        try
        {
            normalized =
                Uri.UnescapeDataString(
                    normalized);
        }
        catch
        {
            // نكمل بالنص الأصلي إذا لم يكن URL-encoded صالحاً.
        }

        normalized =
            normalized
                .ToLowerInvariant()
                .Replace('_', ' ')
                .Replace('-', ' ')
                .Replace('/', ' ')
                .Replace('\\', ' ')
                .Replace('.', ' ')
                .Replace(',', ' ')
                .Replace('(', ' ')
                .Replace(')', ' ')
                .Replace(':', ' ')
                .Replace(';', ' ')
                .Replace('=', ' ')
                .Replace('?', ' ')
                .Replace('&', ' ');

        var cleaned =
            new string(
                normalized
                    .Where(c =>
                        char.IsLetterOrDigit(c) ||
                        char.IsWhiteSpace(c))
                    .ToArray());

        return string.Join(
            " ",
            cleaned.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries));
    }

    private static List<string> GetMedicineMatchTokens(
        Medicine medicine)
    {
        var values =
            new[]
            {
                medicine.Name,
                medicine.ScientificName,
                medicine.Manufacturer
            };

        return values
            .Where(x =>
                !string.IsNullOrWhiteSpace(x))
            .SelectMany(x =>
                x!
                    .ToLowerInvariant()
                    .Split(
                        [' ', '-', '_', '/', '\\', '.', ',', '(', ')'],
                        StringSplitOptions.RemoveEmptyEntries |
                        StringSplitOptions.TrimEntries))
            .Select(x =>
                new string(
                    x.Where(char.IsLetterOrDigit)
                     .ToArray()))
            .Where(x =>
                x.Length >= 4 &&
                !x.All(char.IsDigit))
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool HasConflictingStrength(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var expectedMg =
            ExtractExpectedStrengthMg(
                medicine);

        if (!expectedMg.HasValue)
        {
            return false;
        }

        var text =
            $"{title} {sourcePage} {original}";

        var foundStrengths =
            ExtractStrengthsMg(
                text);

        if (foundStrengths.Count == 0)
        {
            return false;
        }

        // Any explicit strength different from the medicine's expected strength
        // makes the candidate unsafe for this commercial medicine.
        var hasExpected =
            foundStrengths.Any(x =>
                Math.Abs(
                    x - expectedMg.Value) < 0.01m);

        var hasConflicting =
            foundStrengths.Any(x =>
                Math.Abs(
                    x - expectedMg.Value) >= 0.01m);

        // If both 1000mg and 500mg appear in the same candidate, reject it too.
        return hasConflicting || !hasExpected;
    }

    private static bool HasMatchingStrength(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var expectedMg =
            ExtractExpectedStrengthMg(
                medicine);

        if (!expectedMg.HasValue)
        {
            return false;
        }

        var text =
            $"{title} {sourcePage} {original}";

        var foundStrengths =
            ExtractStrengthsMg(
                text);

        if (foundStrengths.Count == 0)
        {
            return false;
        }

        var hasExpected =
            foundStrengths.Any(x =>
                Math.Abs(
                    x - expectedMg.Value) < 0.01m);

        var hasConflicting =
            foundStrengths.Any(x =>
                Math.Abs(
                    x - expectedMg.Value) >= 0.01m);

        return hasExpected &&
               !hasConflicting;
    }

    private static decimal? ExtractExpectedStrengthMg(
        Medicine medicine)
    {
        var values =
            new[]
            {
                medicine.Capacity,
                medicine.ScientificName,
                medicine.Name,
                medicine.Composition
            };

        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var strengths =
                ExtractStrengthsMg(
                    value.ToLowerInvariant());

            if (strengths.Count > 0)
            {
                return strengths[0];
            }
        }

        return null;
    }

    private static List<decimal> ExtractStrengthsMg(
        string text)
    {
        var results =
            new List<decimal>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return results;
        }

        try
        {
            text =
                Uri.UnescapeDataString(text);
        }
        catch
        {
            // Keep original text if URL decoding fails.
        }

        text =
            text
                .ToLowerInvariant()
                .Replace('_', ' ')
                .Replace('-', ' ')
                .Replace('/', ' ')
                .Replace('\\', ' ');

        // mg / milligram / milligrams
        foreach (Match match in Regex.Matches(
                     text,
                     @"(?<![\d.,])(\d+(?:[.,]\d+)?)\s*(?:mg|milligram|milligrams)\b",
                     RegexOptions.IgnoreCase))
        {
            if (decimal.TryParse(
                    match.Groups[1].Value.Replace(',', '.'),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var mg))
            {
                results.Add(mg);
            }
        }

        // g / gm / gram / grams => mg
        foreach (Match match in Regex.Matches(
                     text,
                     @"(?<![\d.,])(\d+(?:[.,]\d+)?)\s*(?:g|gm|gram|grams)\b",
                     RegexOptions.IgnoreCase))
        {
            if (decimal.TryParse(
                    match.Groups[1].Value.Replace(',', '.'),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var grams))
            {
                results.Add(
                    grams * 1000m);
            }
        }

        return results
            .Where(x => x > 0)
            .Distinct()
            .ToList();
    }

    private static bool HasDosageFormConflict(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var dosageForm =
            NormalizeForMatch(
                medicine.DosageForm);

        if (string.IsNullOrWhiteSpace(
                dosageForm))
        {
            return false;
        }

        var text =
            $"{title} {sourcePage} {original}"
                .ToLowerInvariant();

        var expectsVial =
            dosageForm.Contains("vial") ||
            dosageForm.Contains("inject") ||
            dosageForm.Contains("ampoule") ||
            dosageForm.Contains("ampule");

        if (!expectsVial)
        {
            return false;
        }

        string[] conflictingForms =
        [
            "tablet",
            "tablets",
            "capsule",
            "capsules",
            "syrup",
            "cream",
            "ointment",
            "gel",
            "drops"
        ];

        return conflictingForms.Any(x =>
            text.Contains(
                x,
                StringComparison.OrdinalIgnoreCase));
    }

    private static string DetermineSimpleMatchType(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var text =
            NormalizeForMatch(
                $"{title} {sourcePage} {original}");

        var name =
            NormalizeForMatch(
                medicine.Name);

        var arabicName =
            NormalizeForMatch(
                medicine.ArabicName);

        var scientific =
            NormalizeForMatch(
                medicine.ScientificName);

        if (!string.IsNullOrWhiteSpace(name) &&
            text.Contains(
                name,
                StringComparison.OrdinalIgnoreCase))
        {
            return "ExactProduct";
        }

        if (!string.IsNullOrWhiteSpace(arabicName) &&
            text.Contains(
                arabicName,
                StringComparison.OrdinalIgnoreCase))
        {
            return "NameMatch";
        }

        if (!string.IsNullOrWhiteSpace(scientific) &&
            text.Contains(
                scientific,
                StringComparison.OrdinalIgnoreCase))
        {
            return "ScientificMatch";
        }

        return "SearchResult";
    }

    private static int CalculateSimpleCandidateScore(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original,
        bool isProduct,
        int? width,
        int? height)
    {
        var score = 0;

        var text =
            NormalizeForMatch(
                $"{title} {sourcePage} {original}");

        var name =
            NormalizeForMatch(
                medicine.Name);

        var arabicName =
            NormalizeForMatch(
                medicine.ArabicName);

        var scientific =
            NormalizeForMatch(
                medicine.ScientificName);

        var nameTokens =
            GetImportantNameTokens(
                medicine.Name);

        if (!string.IsNullOrWhiteSpace(name) &&
            text.Contains(
                name,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 12;
        }

        if (!string.IsNullOrWhiteSpace(arabicName) &&
            text.Contains(
                arabicName,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 10;
        }

        if (!string.IsNullOrWhiteSpace(scientific) &&
            text.Contains(
                scientific,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 7;
        }

        foreach (var token in nameTokens)
        {
            if (text.Contains(
                    token,
                    StringComparison.OrdinalIgnoreCase))
            {
                score += 3;
            }
        }

        if (isProduct)
        {
            score += 2;
        }

        if (IsPharmacyOrManufacturerSource(
                sourcePage))
        {
            score += 2;
        }

        if ((width ?? 0) >= 300 &&
            (height ?? 0) >= 300)
        {
            score += 1;
        }

        return score;
    }

    private static List<string> GetImportantNameTokens(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return NormalizeForMatch(value)
            .Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Where(x =>
                x.Length >= 3)
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToList();
    }


    private static string DetermineMatchType(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original)
    {
        var text =
            NormalizeForMatch(
                $"{title} {sourcePage} {original}");

        var normalizedName =
            NormalizeForMatch(
                medicine.Name);

        var normalizedScientific =
            NormalizeForMatch(
                medicine.ScientificName);

        var fullNameMatch =
            !string.IsNullOrWhiteSpace(
                normalizedName) &&
            text.Contains(
                normalizedName,
                StringComparison.OrdinalIgnoreCase);

        var scientificMatch =
            !string.IsNullOrWhiteSpace(
                normalizedScientific) &&
            text.Contains(
                normalizedScientific,
                StringComparison.OrdinalIgnoreCase);

        var strengthMatch =
            HasMatchingStrength(
                medicine,
                title,
                sourcePage,
                original);

        if (fullNameMatch && strengthMatch)
        {
            return "ExactProduct";
        }

        if (fullNameMatch)
        {
            return "ExactName";
        }

        if (scientificMatch && strengthMatch)
        {
            return "GenericMatch";
        }

        return "WeakMatch";
    }

    private static int CalculateExternalCandidateScore(
        Medicine medicine,
        string? title,
        string? sourcePage,
        string? original,
        bool isProduct,
        int? width,
        int? height)
    {
        var text =
            NormalizeForMatch(
                $"{title} {sourcePage} {original}");

        if (ContainsBlockedProductTerms(
                text))
        {
            return -100;
        }

        if (HasConflictingStrength(
                medicine,
                title,
                sourcePage,
                original))
        {
            return -100;
        }

        if (HasDosageFormConflict(
                medicine,
                title,
                sourcePage,
                original))
        {
            return -100;
        }

        var score = 0;

        var normalizedName =
            NormalizeForMatch(
                medicine.Name);

        var normalizedScientific =
            NormalizeForMatch(
                medicine.ScientificName);

        var normalizedManufacturer =
            NormalizeForMatch(
                medicine.Manufacturer);

        var normalizedDosageForm =
            NormalizeForMatch(
                medicine.DosageForm);

        if (!string.IsNullOrWhiteSpace(
                normalizedName) &&
            text.Contains(
                normalizedName,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 15;
        }

        if (!string.IsNullOrWhiteSpace(
                normalizedScientific) &&
            text.Contains(
                normalizedScientific,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 12;
        }

        if (HasMatchingStrength(
                medicine,
                title,
                sourcePage,
                original))
        {
            score += 10;
        }

        if (!string.IsNullOrWhiteSpace(
                normalizedDosageForm) &&
            text.Contains(
                normalizedDosageForm,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 5;
        }

        if (!string.IsNullOrWhiteSpace(
                normalizedManufacturer) &&
            text.Contains(
                normalizedManufacturer,
                StringComparison.OrdinalIgnoreCase))
        {
            score += 6;
        }

        if (isProduct)
        {
            score += 3;
        }

        if (IsPharmacyOrManufacturerSource(
                sourcePage))
        {
            score += 4;
        }

        if ((width ?? 0) >= 500 &&
            (height ?? 0) >= 500)
        {
            score += 1;
        }

        return score;
    }

    private static bool IsPharmacyOrManufacturerSource(
        string? sourcePage)
    {
        if (string.IsNullOrWhiteSpace(sourcePage))
        {
            return false;
        }

        var text =
            sourcePage.ToLowerInvariant();

        string[] indicators =
        [
            "pharmacy",
            "pharma",
            "farmacia",
            "drug",
            "medicine",
            "medic",
            "laborator",
            "manufacturer"
        ];

        return indicators.Any(indicator =>
            text.Contains(
                indicator,
                StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsHttpUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp ||
               uri.Scheme == Uri.UriSchemeHttps;
    }


    public async Task<MedicineImageApproveResult> ApproveCandidateAsync(
        Guid medicineId,
        string imageUrl,
        CancellationToken cancellationToken = default)
    {
        if (medicineId == Guid.Empty)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "MedicineId is required."
            };
        }

        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !IsHttpUrl(imageUrl))
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "A valid HTTP/HTTPS ImageUrl is required."
            };
        }

        if (IsBlockedImageUrl(imageUrl))
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                SourceUrl = imageUrl,
                Error = "This image source is blocked."
            };
        }

        var medicine = await context.Medicines
            .FirstOrDefaultAsync(
                x => x.Id == medicineId,
                cancellationToken);

        if (medicine is null)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Medicine was not found."
            };
        }

        var webRoot = Path.Combine(
            environment.ContentRootPath,
            "wwwroot");

        var imagesDirectory = Path.Combine(
            webRoot,
            "uploads",
            "medicines");

        Directory.CreateDirectory(imagesDirectory);

        try
        {
            using var response =
                await httpClient.GetAsync(
                    imageUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new MedicineImageApproveResult
                {
                    Success = false,
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    SourceUrl = imageUrl,
                    Error =
                        $"Could not download image. HTTP {(int)response.StatusCode}."
                };
            }

            var mediaType =
                response.Content.Headers.ContentType?.MediaType;

            if (string.IsNullOrWhiteSpace(mediaType) ||
                !mediaType.StartsWith(
                    "image/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return new MedicineImageApproveResult
                {
                    Success = false,
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    SourceUrl = imageUrl,
                    Error = "The selected URL did not return an image."
                };
            }

            var extension =
                GetExtensionFromContentType(
                    mediaType,
                    imageUrl);

            var localFileName =
                $"{medicine.Id}{extension}";

            var physicalPath =
                Path.Combine(
                    imagesDirectory,
                    localFileName);

            await using var sourceStream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            await using var destinationStream =
                File.Create(physicalPath);

            await sourceStream.CopyToAsync(
                destinationStream,
                cancellationToken);

            medicine.ImageUrl =
                $"/uploads/medicines/{localFileName}";

            await context.SaveChangesAsync(
                cancellationToken);

            return new MedicineImageApproveResult
            {
                Success = true,
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                ImageUrl = medicine.ImageUrl,
                SourceUrl = imageUrl
            };
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                SourceUrl = imageUrl,
                Error = "Image download timed out."
            };
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not approve image for medicine {MedicineId}",
                medicineId);

            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                SourceUrl = imageUrl,
                Error = exception.Message
            };
        }
    }


    public async Task<MedicineImageApproveResult> UploadImageAsync(
        Guid medicineId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (medicineId == Guid.Empty)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "MedicineId is required."
            };
        }

        if (file is null || file.Length == 0)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Image file is required."
            };
        }

        const long maxFileSize = 5 * 1024 * 1024;

        if (file.Length > maxFileSize)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Image size must not exceed 5 MB."
            };
        }

        var contentType =
            file.ContentType?
                .Trim()
                .ToLowerInvariant();

        var extension = contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };

        if (extension is null)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Only JPG, PNG and WEBP images are allowed."
            };
        }

        var medicine = await context.Medicines
            .FirstOrDefaultAsync(
                x => x.Id == medicineId,
                cancellationToken);

        if (medicine is null)
        {
            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Medicine was not found."
            };
        }

        var webRoot = Path.Combine(
            environment.ContentRootPath,
            "wwwroot");

        var imagesDirectory = Path.Combine(
            webRoot,
            "uploads",
            "medicines");

        Directory.CreateDirectory(imagesDirectory);

        try
        {
            // حذف الصورة القديمة إن وجدت
            if (!string.IsNullOrWhiteSpace(medicine.ImageUrl))
            {
                var oldFileName =
                    Path.GetFileName(
                        medicine.ImageUrl);

                if (!string.IsNullOrWhiteSpace(oldFileName))
                {
                    var oldPhysicalPath =
                        Path.Combine(
                            imagesDirectory,
                            oldFileName);

                    if (File.Exists(oldPhysicalPath))
                    {
                        File.Delete(oldPhysicalPath);
                    }
                }
            }

            var localFileName =
                $"{medicine.Id}{extension}";

            var physicalPath =
                Path.Combine(
                    imagesDirectory,
                    localFileName);

            await using (var destinationStream =
                         new FileStream(
                             physicalPath,
                             FileMode.Create,
                             FileAccess.Write,
                             FileShare.None))
            {
                await file.CopyToAsync(
                    destinationStream,
                    cancellationToken);
            }

            medicine.ImageUrl =
                $"/uploads/medicines/{localFileName}";

            await context.SaveChangesAsync(
                cancellationToken);

            return new MedicineImageApproveResult
            {
                Success = true,
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                ImageUrl = medicine.ImageUrl,
                SourceUrl = "ManualUpload"
            };
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not upload image for medicine {MedicineId}",
                medicineId);

            return new MedicineImageApproveResult
            {
                Success = false,
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                Error = exception.Message
            };
        }
    }


    public async Task<MedicineImageResetResult> ResetImageAsync(
        Guid medicineId,
        CancellationToken cancellationToken = default)
    {
        var medicine =
            await context.Medicines
                .FirstOrDefaultAsync(
                    x => x.Id == medicineId,
                    cancellationToken);

        if (medicine is null)
        {
            return new MedicineImageResetResult
            {
                Success = false,
                MedicineId = medicineId,
                Error = "Medicine was not found."
            };
        }

        var previousImageUrl =
            medicine.ImageUrl;

        if (!string.IsNullOrWhiteSpace(
                previousImageUrl))
        {
            try
            {
                var fileName =
                    Path.GetFileName(
                        previousImageUrl);

                if (!string.IsNullOrWhiteSpace(
                        fileName))
                {
                    var physicalPath =
                        Path.Combine(
                            environment.ContentRootPath,
                            "wwwroot",
                            "uploads",
                            "medicines",
                            fileName);

                    if (File.Exists(
                            physicalPath))
                    {
                        File.Delete(
                            physicalPath);
                    }
                }
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Could not delete existing medicine image for {MedicineId}",
                    medicineId);
            }
        }

        medicine.ImageUrl = null;

        await context.SaveChangesAsync(
            cancellationToken);

        return new MedicineImageResetResult
        {
            Success = true,
            MedicineId = medicine.Id,
            MedicineName = medicine.Name,
            PreviousImageUrl = previousImageUrl
        };
    }

    private static string GetExtensionFromContentType(
        string mediaType,
        string imageUrl)
    {
        return mediaType.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => GetSafeExtension(imageUrl)
        };
    }

    private async Task<bool> DownloadImageAsync(
        string sourceUrl,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response =
                await httpClient.GetAsync(
                    sourceUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var contentType =
                response.Content.Headers
                    .ContentType?
                    .MediaType;

            if (string.IsNullOrWhiteSpace(contentType) ||
                !contentType.StartsWith(
                    "image/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            await using var sourceStream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            await using var destinationStream =
                File.Create(destinationPath);

            await sourceStream.CopyToAsync(
                destinationStream,
                cancellationToken);

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string BuildExternalSearchQuery(
        Medicine medicine)
    {
        // هذه القيمة تظهر فقط في الـResponse للتوضيح.
        // البحث الفعلي يتم على مراحل بواسطة BuildExternalSearchQueries.
        return string.Join(
            " | ",
            BuildExternalSearchQueries(
                medicine));
    }

    private static List<string> BuildExternalSearchQueries(
        Medicine medicine)
    {
        var queries =
            new List<string>();

        var exclusions =
            "-scribd -pinterest -facebook -instagram -youtube -pdf " +
            "-cleaner -detergent -cremoso -soap -shampoo -cosmetic";

        var name =
            medicine.Name?
                .Trim();

        var arabicName =
            medicine.ArabicName?
                .Trim();

        var scientific =
            medicine.ScientificName?
                .Trim();

        // 1) الاسم التجاري هو الأساس.
        if (!string.IsNullOrWhiteSpace(name))
        {
            queries.Add(
                $"\"{name}\" medicine {exclusions}");

            queries.Add(
                $"\"{name}\" drug package {exclusions}");
        }

        // 2) الاسم العربي كخيار إضافي للأدوية المحلية.
        if (!string.IsNullOrWhiteSpace(arabicName))
        {
            queries.Add(
                $"\"{arabicName}\" دواء {exclusions}");
        }

        // 3) الاسم العلمي فقط كـ fallback.
        if (!string.IsNullOrWhiteSpace(scientific))
        {
            queries.Add(
                $"\"{scientific}\" medicine {exclusions}");
        }

        return queries
            .Where(x =>
                !string.IsNullOrWhiteSpace(x))
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static int CalculateCandidateScore(
        Medicine medicine,
        DailyMedSplItem candidate)
    {
        var score = 0;

        var title = candidate.Title.ToLowerInvariant();

        var name =
            medicine.Name?
                .Trim()
                .ToLowerInvariant();

        var scientificName =
            medicine.ScientificName?
                .Trim()
                .ToLowerInvariant();

        var manufacturer =
            medicine.Manufacturer?
                .Trim()
                .ToLowerInvariant();

        var capacity =
            medicine.Capacity?
                .Trim()
                .ToLowerInvariant();

        var dosageForm =
            medicine.DosageForm?
                .Trim()
                .ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(name) &&
            title.Contains(name))
        {
            score += 5;
        }

        if (!string.IsNullOrWhiteSpace(scientificName) &&
            title.Contains(scientificName))
        {
            score += 4;
        }

        if (!string.IsNullOrWhiteSpace(manufacturer) &&
            title.Contains(manufacturer))
        {
            score += 3;
        }

        if (!string.IsNullOrWhiteSpace(capacity) &&
            title.Contains(capacity))
        {
            score += 1;
        }

        if (!string.IsNullOrWhiteSpace(dosageForm) &&
            title.Contains(dosageForm))
        {
            score += 1;
        }

        return score;
    }

    private static string? ReadJsonString(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(
                propertyName,
                out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }

    private static int? ReadJsonInt32(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(
                propertyName,
                out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out var number))
        {
            return number;
        }

        return null;
    }

    private static string GetSafeExtension(
        string fileName)
    {
        var extension =
            Path.GetExtension(fileName)
                .ToLowerInvariant();

        return extension switch
        {
            ".jpg" => ".jpg",
            ".jpeg" => ".jpg",
            ".png" => ".png",
            ".webp" => ".webp",
            ".gif" => ".gif",
            _ => ".jpg"
        };
    }

    private sealed class DailyMedSplItem
    {
        public string SetId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
    }

    private sealed class DailyMedMediaItem
    {
        public string Name { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }

    private sealed class DailyMedImageResult
    {
        public string SetId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }
}

public class MedicineImageImportResult
{
    public int RequestedCount { get; set; }
    public int SuccessCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public int FailedCount { get; set; }

    public List<MedicineImageImportItem> Items { get; set; } = [];
}

public class MedicineImageImportItem
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } =
        string.Empty;

    public string? ArabicMedicineName { get; set; }
    public string? Manufacturer { get; set; }
    public string? Capacity { get; set; }
    public string? DosageForm { get; set; }

    public string Status { get; set; } =
        string.Empty;

    public string? Source { get; set; }
    public string? SearchQuery { get; set; }
    public string? ImageUrl { get; set; }
    public string? SourceUrl { get; set; }
    public string? DailyMedSetId { get; set; }
    public string? DailyMedTitle { get; set; }

    public List<MedicineImageCandidateDto> CandidateImages { get; set; } = [];

    public string? Error { get; set; }
}

public class MedicineImageCandidateDto
{
    public string OriginalUrl { get; set; } =
        string.Empty;

    public string? ThumbnailUrl { get; set; }
    public string? SourcePageUrl { get; set; }

    public string? Title { get; set; }

    public string MatchType { get; set; } =
        "WeakMatch";

    public bool IsExactProduct { get; set; }

    public bool CanApprove { get; set; }

    public string? ApprovalNote { get; set; }

    public int MatchScore { get; set; }

    public bool IsProduct { get; set; }

    public int? Rank { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
}

public class MedicineImageApproveRequest
{
    public Guid MedicineId { get; set; }

    public string ImageUrl { get; set; } =
        string.Empty;
}

public class MedicineImageApproveResult
{
    public bool Success { get; set; }

    public Guid MedicineId { get; set; }

    public string? MedicineName { get; set; }

    public string? ImageUrl { get; set; }

    public string? SourceUrl { get; set; }

    public string? Error { get; set; }
}


public class MedicineImageResetResult
{
    public bool Success { get; set; }

    public Guid MedicineId { get; set; }

    public string? MedicineName { get; set; }

    public string? PreviousImageUrl { get; set; }

    public string? Error { get; set; }
}