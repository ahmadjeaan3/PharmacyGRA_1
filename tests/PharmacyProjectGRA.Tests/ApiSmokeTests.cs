using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PharmacyProjectGRA.Tests;

public sealed class ApiSmokeTests : IClassFixture<PharmacyApiFactory>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(PharmacyApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/pharmacies/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CacheClear_RequiresAuthentication()
    {
        var response = await _client.PostAsync("/api/pharmacies/cache/clear", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
