using Microsoft.AspNetCore.HttpOverrides;
using PharmacyProjectGRA.Api.Extensions;
using PharmacyProjectGRA.Api.Middleware;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// Logging
// ==========================================
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();


// ==========================================
// Forwarded Headers
// ==========================================
var trustForwardedHeaders = builder.Configuration.GetValue(
    "ReverseProxy:TrustForwardedHeaders",
    false
);

if (trustForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto;

        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}


// ==========================================
// Application Services
// ==========================================
builder.Services.AddApiServices(
    builder.Configuration,
    builder.Environment
);


// ==========================================
// Medicine Image Import Service
// ==========================================
builder.Services.AddHttpClient<MedicineImageImportService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);

    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Dawaai-Graduation-Project/1.0"
    );
});


// ==========================================
// CORS
// Flutter Web + React على localhost
// ==========================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendApp", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
            {
                if (!Uri.TryCreate(
                        origin,
                        UriKind.Absolute,
                        out var uri))
                {
                    return false;
                }

                return uri.Host == "localhost" ||
                       uri.Host == "127.0.0.1";
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});


var app = builder.Build();


// ==========================================
// Database Initialization
// ==========================================
await app.Services.InitialiseDatabaseAsync();


// ==========================================
// Exception Handler
// ==========================================
app.UseExceptionHandler();


// ==========================================
// Forwarded Headers
// ==========================================
if (trustForwardedHeaders)
{
    app.UseForwardedHeaders();
}


// ==========================================
// Swagger
// ==========================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


// ==========================================
// HTTPS
// ==========================================
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}


// ==========================================
// Static Files
// مهم لعرض الصور من wwwroot
// ==========================================
app.UseStaticFiles();


// ==========================================
// CORS
// ==========================================
app.UseCors("FrontendApp");


// ==========================================
// Rate Limiter
// ==========================================
app.UseRateLimiter();


// ==========================================
// Authentication
// ==========================================
app.UseAuthentication();


// ==========================================
// Active Account Middleware
// ==========================================
app.UseMiddleware<ActiveAccountMiddleware>();


// ==========================================
// Authorization
// ==========================================
app.UseAuthorization();


// ==========================================
// Controllers
// ==========================================
app.MapControllers();


// ==========================================
// Development - Medicine Images
// ==========================================
if (app.Environment.IsDevelopment())
{
    // ==========================================
    // أكثر الأدوية بحثاً
    // نفس البيانات المستخدمة في الواجهة
    // ==========================================
    app.MapGet(
        "/api/dev/medicine-images/top-searched",
        async (
            int? take,
            IUserFeaturesService userFeaturesService,
            CancellationToken cancellationToken) =>
        {
            var count =
                Math.Clamp(
                    take ?? 20,
                    1,
                    20);

            var medicines =
                await userFeaturesService
                    .GetPopularMedicinesAsync(
                        count,
                        cancellationToken);

            var result =
                medicines.Select(medicine => new
                {
                    medicineId =
                        medicine.MedicineId,

                    medicineName =
                        medicine.MedicineName,

                    arabicMedicineName =
                        medicine.ArabicMedicineName,

                    displayName =
                        medicine.MedicineDisplayName,

                    scientificName =
                        medicine.ScientificName,

                    manufacturer =
                        medicine.Manufacturer,

                    dosageForm =
                        medicine.DosageForm,

                    capacity =
                        medicine.Capacity,

                    imageUrl =
                        medicine.ImageUrl,

                    hasImage =
                        !string.IsNullOrWhiteSpace(
                            medicine.ImageUrl),

                    searchCount =
                        medicine.SearchCount
                })
                .ToList();

            return Results.Ok(result);
        })
        .WithName("GetTopSearchedMedicinesForImages")
        .WithTags("Development - Medicine Images");


    // ==========================================
    // البحث عن صور للأدوية
    // ==========================================
    app.MapPost(
        "/api/dev/medicine-images/import",
        async (
            int? take,
            MedicineImageImportService service,
            CancellationToken cancellationToken) =>
        {
            var numberOfMedicines =
                Math.Clamp(
                    take ?? 1,
                    1,
                    100);

            var result =
                await service.ImportAsync(
                    numberOfMedicines,
                    cancellationToken);

            return Results.Ok(result);
        })
        .WithName("ImportMedicineImages")
        .WithTags("Development - Medicine Images");


    // ==========================================
    // اعتماد صورة من الصور المرشحة
    // ==========================================
    app.MapPost(
        "/api/dev/medicine-images/approve",
        async (
            MedicineImageApproveRequest request,
            MedicineImageImportService service,
            CancellationToken cancellationToken) =>
        {
            if (request.MedicineId ==
                Guid.Empty)
            {
                return Results.BadRequest(
                    new
                    {
                        message =
                            "MedicineId is required."
                    });
            }

            if (string.IsNullOrWhiteSpace(
                    request.ImageUrl))
            {
                return Results.BadRequest(
                    new
                    {
                        message =
                            "ImageUrl is required."
                    });
            }

            var result =
                await service
                    .ApproveCandidateAsync(
                        request.MedicineId,
                        request.ImageUrl,
                        cancellationToken);

            if (!result.Success)
            {
                return Results.BadRequest(
                    result);
            }

            return Results.Ok(
                result);
        })
        .WithName("ApproveMedicineImage")
        .WithTags("Development - Medicine Images");


    // ==========================================
    // رفع صورة دواء يدوياً
    // ==========================================
    app.MapPost(
        "/api/dev/medicine-images/upload/{medicineId:guid}",
        async (
            Guid medicineId,
            IFormFile file,
            MedicineImageImportService service,
            CancellationToken cancellationToken) =>
        {
            var result =
                await service.UploadImageAsync(
                    medicineId,
                    file,
                    cancellationToken);

            if (!result.Success)
            {
                return Results.BadRequest(
                    result);
            }

            return Results.Ok(
                result);
        })
        .DisableAntiforgery()
        .Accepts<IFormFile>(
            "multipart/form-data")
        .WithName("UploadMedicineImage")
        .WithTags("Development - Medicine Images");


    // ==========================================
    // حذف صورة الدواء
    // ==========================================
    app.MapPost(
        "/api/dev/medicine-images/reset/{medicineId:guid}",
        async (
            Guid medicineId,
            MedicineImageImportService service,
            CancellationToken cancellationToken) =>
        {
            var result =
                await service.ResetImageAsync(
                    medicineId,
                    cancellationToken);

            if (!result.Success)
            {
                return Results.NotFound(
                    result);
            }

            return Results.Ok(
                result);
        })
        .WithName("ResetMedicineImage")
        .WithTags("Development - Medicine Images");
}


// ==========================================
// Run Application
// ==========================================
app.Run();


public partial class Program;