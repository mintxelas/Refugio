namespace Refugio.Web.Helpers;

/// <summary>Redirect targets for the legacy form endpoints: only local paths are allowed.</summary>
public static class LocalRedirect
{
    /// <summary>A single leading '/', not followed by '/' or '\' (which browsers read as another host).</summary>
    public static bool IsLocal(string? url) =>
        url is ['/'] or ['/', not ('/' or '\\'), ..];

    public static string Or(string? returnUrl, string fallback) => IsLocal(returnUrl) ? returnUrl! : fallback;
}
