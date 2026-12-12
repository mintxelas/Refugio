using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Refugio.Tests.Integration;

public class RbacTests : IClassFixture<ShelterWebFactory>
{
    private readonly ShelterWebFactory _factory;

    public RbacTests(ShelterWebFactory factory)
    {
        _factory = factory;
    }

    private HttpClient AnonClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<int> CreateDogAsync()
    {
        var client = await _factory.CreateAuthenticatedClientAsync();
        var response = await client.PostAsJsonAsync("/api/dogs", new
        {
            Name = "RbacTestDog",
            Breed = "Test",
            AgeMonths = 12,
            Gender = "Male",
            WeightKg = 10.0m,
            PhotoUrl = (string?)null,
            Traits = (string?)null,
            Notes = (string?)null,
            ArrivalDate = DateTime.UtcNow
        });
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json).RootElement.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task UnauthenticatedDelete_ToManagerEndpoint_Answers401()
    {
        var dogId = await CreateDogAsync();
        var response = await AnonClient().DeleteAsync($"/api/dogs/{dogId}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ManagerDelete_ToManagerEndpoint_Answers204()
    {
        var dogId = await CreateDogAsync();
        var managerClient = await _factory.CreateAuthenticatedClientAsync();
        var response = await managerClient.DeleteAsync($"/api/dogs/{dogId}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedGet_ToExportEndpoint_ReturnsOk()
    {
        var managerClient = await _factory.CreateAuthenticatedClientAsync();
        var response = await managerClient.GetAsync("/api/export/donations");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
    }
}
