using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Threading.RateLimiting;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.Abstractions.Authentication;
using PharmacyProjectGRA.Application.Abstractions.Account;
using PharmacyProjectGRA.Application.Abstractions.Chat;
using PharmacyProjectGRA.Application.Abstractions.Donations;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Organizations;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.Abstractions.Prescriptions;
using PharmacyProjectGRA.Application.Abstractions.Search;
using PharmacyProjectGRA.Application.Abstractions.SupplyChain;
using PharmacyProjectGRA.Application.Abstractions.Sos;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.Features.Medicines;
using PharmacyProjectGRA.Application.Validators.Auth;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Repositories;
using PharmacyProjectGRA.Infrastructure.Authentication;
using PharmacyProjectGRA.Infrastructure.Options;
using PharmacyProjectGRA.Infrastructure.Persistence;
using PharmacyProjectGRA.Infrastructure.Repositories;
using PharmacyProjectGRA.Infrastructure.Services;
using PharmacyProjectGRA.Api.Infrastructure;

namespace PharmacyProjectGRA.Api.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:3000", "http://127.0.0.1:3000"];

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "Jwt:Audience is required.")
            .Validate(options => options.SecretKey.Length >= 32, "Jwt:SecretKey must contain at least 32 characters.")
            .Validate(options => !options.SecretKey.Contains("ChangeThis", StringComparison.OrdinalIgnoreCase), "Jwt:SecretKey must not use the sample value.")
            .Validate(options => options.ExpiryInMinutes is > 0 and <= 1440, "Jwt:ExpiryInMinutes must be between 1 and 1440.")
            .ValidateOnStart();
        services.AddOptions<GooglePlacesOptions>()
            .Bind(configuration.GetSection(GooglePlacesOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) && baseUri.Scheme == Uri.UriSchemeHttps,
                "GooglePlaces:BaseUrl must be an absolute HTTPS URL.")
            .Validate(options => options.DefaultRadius is > 0 and <= 50000, "GooglePlaces:DefaultRadius must be between 1 and 50000.")
            .Validate(options => !string.Equals(options.ApiKey, "your-google-places-key", StringComparison.OrdinalIgnoreCase),
                "GooglePlaces:ApiKey must not use the sample value.")
            .ValidateOnStart();
        services.AddOptions<RoutingOptions>()
            .Bind(configuration.GetSection(RoutingOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) && baseUri.Scheme == Uri.UriSchemeHttps,
                "Routing:BaseUrl must be an absolute HTTPS URL.")
            .Validate(options => options.Profile is "driving" or "cycling" or "walking", "Routing:Profile is invalid.")
            .Validate(options => options.TimeoutSeconds is >= 3 and <= 60, "Routing:TimeoutSeconds must be between 3 and 60.")
            .ValidateOnStart();
        services.AddOptions<SmartPharmacyBotOptions>()
            .Bind(configuration.GetSection(SmartPharmacyBotOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) &&
                 (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps)),
                "SmartPharmacyBot:BaseUrl must be an absolute HTTP or HTTPS URL.")
            .Validate(options => options.TimeoutSeconds is >= 5 and <= 300,
                "SmartPharmacyBot:TimeoutSeconds must be between 5 and 300.")
            .ValidateOnStart();
        services.AddOptions<LicenseAiServiceOptions>()
            .Bind(configuration.GetSection(LicenseAiServiceOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) &&
                 (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps)),
                "LicenseAiService:BaseUrl must be an absolute HTTP or HTTPS URL.")
            .Validate(options => !options.Enabled || string.IsNullOrWhiteSpace(options.ApiKey) ||
                options.ApiKey.Trim().Length >= 24,
                "LicenseAiService:ApiKey must be empty for a localhost-only service or contain at least 24 characters.")
            .Validate(options => options.TimeoutSeconds is >= 10 and <= 300,
                "LicenseAiService:TimeoutSeconds must be between 10 and 300.")
            .Validate(options => options.PollingIntervalSeconds is >= 2 and <= 60,
                "LicenseAiService:PollingIntervalSeconds must be between 2 and 60.")
            .Validate(options => options.MaxProcessingAttempts is >= 1 and <= 5,
                "LicenseAiService:MaxProcessingAttempts must be between 1 and 5.")
            .Validate(options => options.RetryDelaySeconds is >= 5 and <= 600,
                "LicenseAiService:RetryDelaySeconds must be between 5 and 600.")
            .Validate(options => options.StaleProcessingMinutes is >= 1 and <= 60,
                "LicenseAiService:StaleProcessingMinutes must be between 1 and 60.")
            .ValidateOnStart();
        services.AddOptions<DrugSearchServiceOptions>()
            .Bind(configuration.GetSection(DrugSearchServiceOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) &&
                 (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps)),
                "DrugSearchService:BaseUrl must be an absolute HTTP or HTTPS URL.")
            .Validate(options => !options.Enabled || options.ApiKey.Trim().Length >= 24,
                "DrugSearchService:ApiKey must contain at least 24 characters when enabled.")
            .Validate(options => options.TimeoutSeconds is >= 2 and <= 30,
                "DrugSearchService:TimeoutSeconds must be between 2 and 30.")
            .Validate(options => options.CandidateLimit is >= 1 and <= 20,
                "DrugSearchService:CandidateLimit must be between 1 and 20.")
            .Validate(options => options.MinimumMatchScore is >= 0 and <= 100,
                "DrugSearchService:MinimumMatchScore must be between 0 and 100.")
            .Validate(options => options.MinimumSuggestionScore is >= 0 and <= 100,
                "DrugSearchService:MinimumSuggestionScore must be between 0 and 100.")
            .ValidateOnStart();
        services.AddOptions<AdminAccountOptions>()
            .Bind(configuration.GetSection(AdminAccountOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (!string.IsNullOrWhiteSpace(options.FullName) &&
                 !string.IsNullOrWhiteSpace(options.Email) &&
                 !string.IsNullOrWhiteSpace(options.Password)),
                "AdminAccount fields are required when admin seeding is enabled.")
            .ValidateOnStart();
        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .Validate(options => !options.SmtpEnabled ||
                (!string.IsNullOrWhiteSpace(options.SmtpHost) &&
                 options.SmtpPort is > 0 and <= 65535 &&
                 !string.IsNullOrWhiteSpace(options.FromEmail)),
                "PasswordReset SMTP host, port, and sender are required when SMTP is enabled.")
            .Validate(options => !options.SmtpEnabled ||
                string.IsNullOrWhiteSpace(options.Username) == string.IsNullOrWhiteSpace(options.Password),
                "PasswordReset SMTP username and password must be configured together.")
            .ValidateOnStart();
        var keysDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "Keys");
        Directory.CreateDirectory(keysDirectory);

        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keysDirectory))
            .SetApplicationName("PharmacyProjectGRA");

        services.AddHttpContextAccessor();

        services.AddDbContext<PharmacyDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(PharmacyDbContext).Assembly.FullName);
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                sql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(3),
                    errorNumbersToAdd: [1205]);
            });
            options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<PharmacyDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromMinutes(15));

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
            });

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<Microsoft.Extensions.Options.IOptions<JwtOptions>>((options, configuredJwt) =>
            {
                var jwt = configuredJwt.Value;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
            options.AddPolicy("PharmacyOrAdmin", policy => policy.RequireRole("Admin", "Pharmacy"));
            options.AddPolicy("OrganizationOrAdmin", policy => policy.RequireRole("Admin", "Organization"));
        });

        services.AddCors(options =>
        {
            options.AddPolicy("FrontendApp", policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("GooglePlaces", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 60,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
            options.AddPolicy("Routing", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
            options.AddPolicy("PasswordReset", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
            options.AddPolicy("PublicUrgentRequest", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
            options.AddPolicy("PublicUrgentTracking", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddFluentValidationAutoValidation();
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        services.AddHttpClient<IGooglePlacesService, GooglePlacesService>(client =>
        {
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(30);
        }).RemoveAllLoggers();
        services.AddHttpClient<IRoutingService, RoutingService>((serviceProvider, client) =>
        {
            var routing = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<RoutingOptions>>().Value;
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PharmacyProjectGRA/1.0");
            client.Timeout = TimeSpan.FromSeconds(routing.TimeoutSeconds);
        }).RemoveAllLoggers();
        services.AddHttpClient<ISmartPharmacyBotClient, SmartPharmacyBotClient>((serviceProvider, client) =>
        {
            var smartBot = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<SmartPharmacyBotOptions>>()
                .Value;
            client.BaseAddress = new Uri($"{smartBot.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(smartBot.TimeoutSeconds);
        }).RemoveAllLoggers();
        services.AddHttpClient<IPrescriptionExtractionClient, PrescriptionExtractionClient>((serviceProvider, client) =>
        {
            var smartBot = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<SmartPharmacyBotOptions>>()
                .Value;
            client.BaseAddress = new Uri($"{smartBot.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(smartBot.TimeoutSeconds);
        }).RemoveAllLoggers();
        services.AddHttpClient<IPharmacyIntelligenceClient, PharmacyIntelligenceClient>((serviceProvider, client) =>
        {
            var smartBot = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<SmartPharmacyBotOptions>>()
                .Value;
            client.BaseAddress = new Uri($"{smartBot.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(smartBot.TimeoutSeconds);
        }).RemoveAllLoggers();
        services.AddHttpClient<ILicenseAiClient, LicenseAiClient>((serviceProvider, client) =>
        {
            var licenseAi = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<LicenseAiServiceOptions>>()
                .Value;
            client.BaseAddress = new Uri($"{licenseAi.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(licenseAi.TimeoutSeconds);
        }).RemoveAllLoggers();
        services.AddHttpClient<IDrugSearchClient, DrugSearchClient>((serviceProvider, client) =>
        {
            var drugSearch = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<DrugSearchServiceOptions>>()
                .Value;
            client.BaseAddress = new Uri($"{drugSearch.BaseUrl.TrimEnd('/')}/");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(drugSearch.TimeoutSeconds);
        }).RemoveAllLoggers();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "PharmacyProjectGRA API",
                Version = "v1",
                Description = "Graduation project API for pharmacy platform."
            });

            var securityScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Enter JWT Bearer token only.",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };

            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, securityScheme);
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, document)] = []
            });
        });

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IPasswordResetDeliveryService, PasswordResetDeliveryService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IChatBotService, ChatBotService>();
        services.AddScoped<IAdminManagementService, AdminManagementService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDonationNetworkService, DonationNetworkService>();
        services.AddScoped<ISupplyChainService, SupplyChainService>();
        services.AddScoped<IUrgentMedicineRequestService, UrgentMedicineRequestService>();
        services.AddScoped<IMedicineRepository, MedicineRepository>();
        services.AddScoped<IMedicineService, MedicineService>();
        services.AddScoped<IMedicineCatalogImportService, SyrianMedicineCatalogImportService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IOrganizationManagementService, OrganizationManagementService>();
        services.AddScoped<IOrganizationVerificationStorageService, OrganizationVerificationStorageService>();
        services.AddScoped<IPharmacyLicenseStorageService, PharmacyLicenseStorageService>();
        services.AddScoped<IPharmacyLicenseVerificationService, PharmacyLicenseVerificationService>();
        services.AddScoped<PharmacyLicenseVerificationProcessor>();
        services.AddScoped<IPharmacyLocationCacheService, PharmacyLocationCacheService>();
        services.AddScoped<IRankingService, RankingService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IPharmacyManagementService, PharmacyManagementService>();
        services.AddScoped<IPrescriptionWorkflowService, PrescriptionWorkflowService>();
        services.AddScoped<IUserFeaturesService, UserFeaturesService>();
        services.AddHostedService<PrescriptionMaintenanceWorker>();
        services.AddHostedService<PharmacyLicenseVerificationWorker>();

        return services;
    }

    public static async Task InitialiseDatabaseAsync(this IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue("Database:InitializeOnStartup", true))
        {
            return;
        }

        await DatabaseSeeder.SeedAsync(serviceProvider, cancellationToken);
    }
}


