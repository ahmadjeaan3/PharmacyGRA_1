using Microsoft.AspNetCore.HttpOverrides;
using PharmacyProjectGRA.Api.Extensions;
using PharmacyProjectGRA.Api.Middleware;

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
// CORS
// مهم لـ Flutter Web
// ==========================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendApp", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                    return false;

                // السماح لـ Flutter Web على localhost
                // حتى لو تغير البورت في كل تشغيل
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
// CORS
// يجب أن يكون قبل Authentication و Authorization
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
// Run Application
// ==========================================
app.Run();


public partial class Program;