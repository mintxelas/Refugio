using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Refugio.Application.Contracts;

namespace Refugio.Tests.Integration;

/// <summary>
/// F13: the shelter always keeps one active manager. Each test gets its own database, where
/// the seed manager (Elena) is the only active manager.
/// </summary>
public sealed class LastManagerTests : IAsyncLifetime, IDisposable
{
    private static readonly JsonSerializerOptions J = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ShelterWebFactory _f = new();
    private HttpClient _m = null!;
    private VolunteerDto _self = null!;

    public async Task InitializeAsync()
    {
        _m = await _f.CreateAuthenticatedClientAsync();
        var id = (await _m.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("id").GetInt32();
        var all = await _m.GetFromJsonAsync<List<VolunteerDto>>("/api/volunteers", J);
        Assert.Single(all!, v => v.Role == "Manager" && v.Status.ToString() == "Active" && v.CanLogin);
        _self = all!.Single(v => v.Id == id);
    }

    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _f.Dispose();

    private Task<HttpResponseMessage> PutSelfAsync(string role, string status, bool canLogin = true)
        => _m.PutAsJsonAsync($"/api/volunteers/{_self.Id}", new
        {
            _self.Id, _self.Name, _self.Email, _self.Phone, Role = role, _self.Notes, CanLogin = canLogin, Status = status
        });

    private async Task AssertStillActiveManagerAsync()
    {
        var self = await _m.GetFromJsonAsync<VolunteerDto>($"/api/volunteers/{_self.Id}", J);
        Assert.Equal("Manager", self!.Role);
        Assert.Equal("Active", self.Status.ToString());
        Assert.True(self.CanLogin);
    }

    [Fact]
    public async Task DemotingTheLastManager_Answers409()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await PutSelfAsync("Volunteer", "Active")).StatusCode);
        await AssertStillActiveManagerAsync();
    }

    [Fact]
    public async Task DeactivatingTheLastManager_Answers409()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await PutSelfAsync("Manager", "Inactive")).StatusCode);
        var status = await _m.PutAsJsonAsync($"/api/volunteers/{_self.Id}/status", new { Status = "Inactive" });
        Assert.Equal(HttpStatusCode.Conflict, status.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PutSelfAsync("Manager", "Active", canLogin: false)).StatusCode);
        await AssertStillActiveManagerAsync();
    }

    [Fact]
    public async Task DeletingTheLastManager_Answers409()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await _m.DeleteAsync($"/api/volunteers/{_self.Id}")).StatusCode);
        await AssertStillActiveManagerAsync();
    }

    [Fact]
    public async Task DemotingAManager_IsAllowed_WhileAnotherActiveManagerRemains()
    {
        var other = await _m.PostAsJsonAsync("/api/volunteers", new
        {
            Name = "Second", Email = "second@x.org", Role = "Manager", CanLogin = true, Password = "secondpass"
        });
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await PutSelfAsync("Volunteer", "Active")).StatusCode);
    }
}
