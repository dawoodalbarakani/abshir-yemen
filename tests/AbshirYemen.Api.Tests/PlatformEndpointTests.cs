using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class PlatformEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PlatformEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsSuccess()
    {
        using var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_route_returns_a_problem_details_response()
    {
        using var response = await _client.GetAsync("/api/v1/route-that-does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PlatformEndpoint_ReturnsHybridPlatformMetadata()
    {
        var response = await _client.GetFromJsonAsync<PlatformResponse>("/api/v1/platform");

        Assert.NotNull(response);
        Assert.Equal("Abshir Yemen", response.Name);
        Assert.Equal("hybrid", response.ServiceModel);
        Assert.Equal("v1", response.Version);
    }

    private sealed record PlatformResponse(string Name, string Version, string Status, string ServiceModel, string Api);
}
