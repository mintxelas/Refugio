using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Refugio.Tests.Integration;

public class PhoneRedirectTests(ShelterWebFactory factory) : IClassFixture<ShelterWebFactory>
{
    private const string IPhone =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
    private const string AndroidPhone =
        "Mozilla/5.0 (Linux; Android 15; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36";
    private const string AndroidTablet =
        "Mozilla/5.0 (Linux; Android 15; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";
    // iPadOS reports itself as desktop Safari on a Mac.
    private const string IPad =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15";
    private const string Desktop =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";
    private const string PageAccept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";

    private async Task<HttpResponseMessage> Get(string path, string userAgent, string accept = PageAccept)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        request.Headers.TryAddWithoutValidation("Accept", accept);
        return await client.SendAsync(request);
    }

    [Theory]
    [InlineData(IPhone, "/dogs/5", "/m/dogs/5")]
    [InlineData(AndroidPhone, "/dogs/5", "/m/dogs/5")]
    [InlineData(IPhone, "/", "/m/")]
    [InlineData(IPhone, "/calendar?week=2026-12-21", "/m/calendar?week=2026-12-21")]
    public async Task A_phone_opening_a_web_page_goes_to_the_same_page_in_the_PWA(string userAgent, string path, string target)
    {
        var response = await Get(path, userAgent);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal(target, response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData(IPad)]
    [InlineData(AndroidTablet)]
    [InlineData(Desktop)]
    public async Task A_tablet_or_desktop_stays_on_the_web(string userAgent)
    {
        var response = await Get("/dogs/5", userAgent);

        Assert.NotEqual(HttpStatusCode.Found, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/photos/dogs/12/photo.png")]
    [InlineData("/m/dogs/5")]
    public async Task A_phone_asking_for_an_API_a_file_or_the_PWA_is_not_redirected(string path)
    {
        var response = await Get(path, IPhone);

        Assert.NotEqual(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task A_phone_request_that_does_not_want_a_page_is_not_redirected()
    {
        var response = await Get("/dogs/5", IPhone, accept: "application/json");

        Assert.NotEqual(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task A_phone_post_is_not_redirected()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var request = new HttpRequestMessage(HttpMethod.Post, "/dogs/5");
        request.Headers.TryAddWithoutValidation("User-Agent", IPhone);
        request.Headers.TryAddWithoutValidation("Accept", PageAccept);

        var response = await client.SendAsync(request);

        Assert.NotEqual(HttpStatusCode.Found, response.StatusCode);
    }
}
