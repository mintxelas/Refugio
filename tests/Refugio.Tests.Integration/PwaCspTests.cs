namespace Refugio.Tests.Integration;

/// <summary>
/// react-native-web creates an empty &lt;style&gt; element and fills it through CSSOM (insertRule), which CSP
/// does not govern. Only that empty element needs allowing, by the SHA-256 of the empty string, and only on /m.
/// </summary>
public class PwaCspTests(PwaWebFactory factory) : IClassFixture<PwaWebFactory>
{
    private const string WebPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; img-src 'self' data: blob: https:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    private const string EmptyStyleHash = "'sha256-47DEQpj8HBSa+/TImW+5JCeuQeRkm5NMpJWZG3hSuFU='";

    private async Task<string> PolicyOf(string path) =>
        (await factory.CreateClient().GetAsync(path)).Headers.GetValues("Content-Security-Policy").Single();

    [Theory]
    [InlineData("/")]
    [InlineData("/dogs/5")]
    [InlineData("/api/dogs")]
    public async Task The_web_SPA_and_the_API_keep_the_strict_policy(string path)
    {
        Assert.Equal(WebPolicy, await PolicyOf(path));
    }

    [Theory]
    [InlineData("/m")]
    [InlineData("/m/dogs/5")]
    public async Task The_PWA_policy_allows_only_the_empty_style_element(string path)
    {
        Assert.Equal(WebPolicy.Replace("style-src 'self'", $"style-src 'self' {EmptyStyleHash}"), await PolicyOf(path));
    }
}
