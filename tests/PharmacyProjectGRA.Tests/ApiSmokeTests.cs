using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace PharmacyProjectGRA.Tests;

public sealed class ApiSmokeTests : IClassFixture<PharmacyApiFactory>
{
    private readonly HttpClient _client;
    private readonly PharmacyApiFactory _factory;

    public ApiSmokeTests(PharmacyApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public void SwaggerDocument_CanBeGenerated()
    {
        var swaggerProvider = _factory.Services.GetRequiredService<ISwaggerProvider>();

        var exception = Record.Exception(() => swaggerProvider.GetSwagger("v1"));

        Assert.Null(exception);
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/pharmacies/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Cors_AllowsConfiguredFrontendOrigin()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/pharmacies/health");
        request.Headers.Add("Origin", "http://localhost:5173");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "http://localhost:5173",
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task CacheClear_RequiresAuthentication()
    {
        var response = await _client.PostAsync("/api/pharmacies/cache/clear", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_DoesNotRevealUnknownAccount()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/password/forgot",
            new { Email = "unknown-account@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("message", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("developmentToken", body, StringComparison.OrdinalIgnoreCase);
    }

}

public sealed class PharmacyApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:InitializeOnStartup"] = "false",
                ["Jwt:Issuer"] = "PharmacyProjectGRA.Tests",
                ["Jwt:Audience"] = "PharmacyProjectGRA.Tests.Client",
                ["Jwt:SecretKey"] = "integration-test-secret-key-that-is-long-enough-123456",
                ["AdminAccount:Enabled"] = "false"
            });
        });
    }
}
