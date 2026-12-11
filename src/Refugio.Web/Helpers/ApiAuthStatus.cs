using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Refugio.Web.Helpers;

/// <summary>
/// Cookie auth redirects to /login or / by default. API callers (the SPA) need a status code
/// instead, so requests under /api answer the given status and other paths keep the redirect.
/// </summary>
public static class ApiAuthStatus
{
    public static Func<RedirectContext<CookieAuthenticationOptions>, Task> Or(
        int apiStatus, Func<RedirectContext<CookieAuthenticationOptions>, Task> redirect) => context =>
    {
        if (!context.Request.Path.StartsWithSegments("/api")) return redirect(context);
        context.Response.StatusCode = apiStatus;
        return Task.CompletedTask;
    };
}
