namespace Refugio.Web.Helpers;

/// <summary>Sends a phone that opens a web page to the same page in the phone PWA under /m.</summary>
public static class PhoneRedirect
{
    // "Mobi" is in every phone browser's User-Agent; iPadOS and Android tablets leave it out.
    public static bool Applies(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && request.Headers.Accept.ToString().Contains("text/html")
        && !Path.HasExtension(request.Path.Value)
        && !request.Path.StartsWithSegments("/api")
        && !request.Path.StartsWithSegments("/m")
        && request.Headers.UserAgent.ToString().Contains("Mobi");

    public static string Target(HttpRequest request) => $"/m{request.Path}{request.QueryString}";
}
