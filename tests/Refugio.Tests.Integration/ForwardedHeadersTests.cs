using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Refugio.Tests.Integration;

/// <summary>
/// The Pi deployment sits behind a reverse proxy that terminates TLS; Kestrel only ever sees
/// plain HTTP. Proves the app trusts X-Forwarded-Proto, so it treats the request as https.
/// The API answers 401 instead of a login redirect, so the proof is the auth cookie: with
/// CookieSecurePolicy.SameAsRequest it carries the Secure flag only when the request is https.
/// </summary>
public class ForwardedHeadersTests : IClassFixture<ShelterWebFactory>
{
    private readonly ShelterWebFactory _factory;

    public ForwardedHeadersTests(ShelterWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_HonorsForwardedProto_IssuesSecureCookie()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.1");
        await ShelterWebFactory.AttachCsrfTokenAsync(client);

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "elena@havensanctuary.org", password = "shelter123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var authCookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(".AspNetCore.Cookies"));
        Assert.Contains("secure", authCookie, StringComparison.OrdinalIgnoreCase);
    }
}
