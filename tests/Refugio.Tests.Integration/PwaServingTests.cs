using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace Refugio.Tests.Integration;

/// <summary>A host whose web root holds a stand-in PWA export under m/.</summary>
public class PwaWebFactory : ShelterWebFactory
{
    public const string IndexMarker = "stand-in PWA index";
    private readonly string _webRoot = Directory.CreateTempSubdirectory("refugio-pwa-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        Directory.CreateDirectory(Path.Combine(_webRoot, "m", "_expo"));
        File.WriteAllText(Path.Combine(_webRoot, "m", "index.html"), $"<!doctype html><html><body>{IndexMarker}</body></html>");
        File.WriteAllText(Path.Combine(_webRoot, "m", "_expo", "entry.js"), "console.log('pwa');");
        File.WriteAllText(Path.Combine(_webRoot, "m", "manifest.webmanifest"), "{\"name\":\"Refugio\"}");
        builder.UseWebRoot(_webRoot);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_webRoot)) Directory.Delete(_webRoot, recursive: true);
    }
}

public class PwaServingTests(PwaWebFactory factory) : IClassFixture<PwaWebFactory>
{
    [Theory]
    [InlineData("/m")]
    [InlineData("/m/")]
    [InlineData("/m/dogs/5")]
    [InlineData("/m/funds/expenses/3")]
    public async Task A_PWA_route_serves_the_PWA_index(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(PwaWebFactory.IndexMarker, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_PWA_asset_is_served_as_the_file()
    {
        var response = await factory.CreateClient().GetAsync("/m/_expo/entry.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("console.log('pwa');", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_missing_PWA_asset_is_not_found()
    {
        var response = await factory.CreateClient().GetAsync("/m/_expo/missing.js");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_manifest_is_served_as_a_web_manifest()
    {
        var response = await factory.CreateClient().GetAsync("/m/manifest.webmanifest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/manifest+json", response.Content.Headers.ContentType?.MediaType);
    }
}
