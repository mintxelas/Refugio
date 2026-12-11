using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Refugio.Web.Helpers;

namespace Refugio.Tests.Integration;

public class ApiAuthStatusTests
{
    private static RedirectContext<CookieAuthenticationOptions> ContextFor(string path)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        return new RedirectContext<CookieAuthenticationOptions>(
            http, new AuthenticationScheme("Cookies", null, typeof(CookieAuthenticationHandler)),
            new CookieAuthenticationOptions(), new AuthenticationProperties(), "/login");
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public async Task ApiPaths_AnswerTheStatus_AndSkipTheRedirect(int status)
    {
        var redirected = false;
        var context = ContextFor("/api/dogs");

        await ApiAuthStatus.Or(status, _ => { redirected = true; return Task.CompletedTask; })(context);

        Assert.Equal(status, context.Response.StatusCode);
        Assert.False(redirected);
    }

    [Fact]
    public async Task OtherPaths_KeepTheRedirect()
    {
        var redirected = false;
        var context = ContextFor("/login");

        await ApiAuthStatus.Or(401, _ => { redirected = true; return Task.CompletedTask; })(context);

        Assert.True(redirected);
        Assert.Equal(200, context.Response.StatusCode);
    }
}
