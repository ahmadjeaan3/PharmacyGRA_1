using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace PharmacyProjectGRA.Tests;

public sealed class FrontendApiContractTests : IClassFixture<PharmacyApiFactory>
{
    private readonly IReadOnlyList<(string Route, string Method)> _endpoints;

    public FrontendApiContractTests(PharmacyApiFactory factory)
    {
        _ = factory.CreateClient();
        var source = factory.Services.GetRequiredService<EndpointDataSource>();
        _endpoints = source.Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint =>
                (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => (Normalize(endpoint.RoutePattern.RawText ?? ""), method)))
            .ToList();
    }

    [Theory]
    [InlineData("api/auth/login", "POST")]
    [InlineData("api/auth/register/user", "POST")]
    [InlineData("api/auth/register/pharmacy", "POST")]
    [InlineData("api/auth/register/organization", "POST")]
    [InlineData("api/auth/register/warehouse", "POST")]
    [InlineData("api/account/me", "GET")]
    [InlineData("api/account/me/profile", "PUT")]
    [InlineData("api/notifications/me", "GET")]
    [InlineData("api/notifications/me/summary", "GET")]
    [InlineData("api/users/me/search-medicines", "POST")]
    [InlineData("api/pharmacy/me/medicines", "GET")]
    [InlineData("api/organization/me/dashboard", "GET")]
    [InlineData("api/donations/verification-pharmacies", "GET")]
    [InlineData("api/donations/offers", "POST")]
    [InlineData("api/pharmacy/donations/offers", "GET")]
    [InlineData("api/pharmacy/donations/offers/{offerId}/review", "PUT")]
    [InlineData("api/prescriptions/analyze", "POST")]
    [InlineData("api/admin/dashboard", "GET")]
    [InlineData("api/admin/accounts/{userId}/status", "PUT")]
    [InlineData("api/admin/home-ticker", "GET")]
    [InlineData("api/supply-chain/orders", "GET")]
    [InlineData("api/supply-chain/warehouse/dashboard", "GET")]
    [InlineData("api/supply-chain/warehouse/orders/{id}/shipment", "POST")]
    [InlineData("api/supply-chain/representative/shipments/{id}/status", "PUT")]
    [InlineData("api/supply-chain/pharmacy/shipments/{id}/confirm", "POST")]
    public void FrontendEndpoint_IsMapped(string route, string method)
    {
        Assert.Contains(
            _endpoints,
            endpoint =>
                endpoint.Route.Equals(route, StringComparison.OrdinalIgnoreCase) &&
                endpoint.Method.Equals(method, StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalize(string route)
    {
        var segments = route.Split('/');
        return string.Join(
            '/',
            segments.Select(segment =>
            {
                if (!segment.StartsWith('{') || !segment.EndsWith('}'))
                    return segment;
                var parameter = segment[1..^1].Split(':', 2)[0];
                return $"{{{parameter}}}";
            }));
    }
}
