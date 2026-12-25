using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Refugio.Domain.Common;
using Refugio.Web.Endpoints;
using Refugio.Web.Helpers;
using Scalar.AspNetCore;

namespace Refugio.Web.Extensions;

/// <summary>Middleware pipeline and endpoint mapping, in the order they must run.</summary>
public static class WebApplicationExtensions
{
    /// <summary>Forwarded headers, error mapping, security headers, HTTPS, auth and rate limiting.</summary>
    public static WebApplication UseShelterPipeline(this WebApplication app)
    {
        // The Pi deployment sits behind a reverse proxy that terminates TLS; Kestrel itself only ever
        // sees plain HTTP. Without this, redirects (e.g. the cookie-auth login redirect) are built with
        // scheme "http", which browsers block as mixed content on an https:// page. Defaults trust only
        // loopback proxies, which matches the proxy running on the same Pi as Kestrel.
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        });

        // Map invalid input (InvalidInputException) to 400 and domain rule violations to 409
        // problem details. Any other exception (including BCL ArgumentExceptions) is a 500.
        app.UseExceptionHandler(handler => handler.Run(async context =>
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            switch (error)
            {
                case InvalidInputException:
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsJsonAsync(new { error = error.Message });
                    break;
                case DomainRuleViolation:
                    await Results.Problem(error.Message, statusCode: StatusCodes.Status409Conflict).ExecuteAsync(context);
                    break;
                default:
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    break;
            }
        }));

        // Security headers on every response (API, uploads, SPA). CSP is skipped in Development only
        // because the Scalar API explorer needs inline scripts; the SPA is served by Vite there anyway.
        const string contentSecurityPolicy =
            "default-src 'self'; script-src 'self'; style-src 'self' https://fonts.googleapis.com; " +
            "font-src 'self' https://fonts.gstatic.com; img-src 'self' data: blob: https:; connect-src 'self'; " +
            "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        // The phone PWA (react-native-web) creates one empty <style> element and fills it through CSSOM,
        // which CSP does not govern. Allowing the SHA-256 of the empty string admits only that empty element.
        const string emptyStyleHash = "'sha256-47DEQpj8HBSa+/TImW+5JCeuQeRkm5NMpJWZG3hSuFU='";
        var pwaContentSecurityPolicy = contentSecurityPolicy.Replace("style-src 'self'", $"style-src 'self' {emptyStyleHash}");
        app.Use(async (ctx, next) =>
        {
            var headers = ctx.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "same-origin";
            if (!app.Environment.IsDevelopment())
                headers.ContentSecurityPolicy = ctx.Request.Path.StartsWithSegments("/m")
                    ? pwaContentSecurityPolicy
                    : contentSecurityPolicy;
            await next();
        });

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }
        else
            app.UseHsts();

        app.UseHttpsRedirection();
        // Before static files: a phone opening /dogs/5 gets /m/dogs/5; photos and assets pass through.
        app.Use(async (ctx, next) =>
        {
            if (PhoneRedirect.Applies(ctx.Request)) ctx.Response.Redirect(PhoneRedirect.Target(ctx.Request));
            else await next();
        });
        app.UseStaticFiles();
        if (app.Environment.IsDevelopment())
            app.UseCors("Mobile"); // Expo dev servers only; native mobile fetch needs no CORS.
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        return app;
    }

    /// <summary>Antiforgery token endpoint, the /api group and the production SPA fallback.</summary>
    public static WebApplication MapShelterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/antiforgery/token", (IAntiforgery antiforgery, HttpContext ctx) =>
            Results.Text(antiforgery.GetAndStoreTokens(ctx).RequestToken!))
            .AllowAnonymous();

        var api = app.MapGroup("/api").RequireAuthorization().AddEndpointFilter(ValidateAntiforgery);
        api.MapApiAuthEndpoints();
        api.MapDogEndpoints();
        api.MapDogPhotoEndpoints();
        api.MapMedicalRecordEndpoints();
        api.MapMedicationEndpoints();
        api.MapAdoptionEndpoints();
        api.MapTaskEndpoints();
        api.MapFinanceEndpoints();
        api.MapVolunteerEndpoints();
        api.MapShelterEventEndpoints();
        api.MapSettingsEndpoints();

        // The phone PWA, exported into wwwroot/m (deploy/build-pi.ps1): its routes all render m/index.html.
        // Assets under /m are plain static files; this more specific pattern wins over the SPA fallback.
        app.MapFallbackToFile("/m/{**path:nonfile}", "m/index.html");

        // In production: serve the React SPA from ClientApp/dist (produced by publish target).
        // In development: SpaProxy starts Vite and forwards SPA requests to it automatically.
        if (!app.Environment.IsDevelopment())
        {
            var spaDist = Path.Combine(app.Environment.ContentRootPath, "ClientApp", "dist");
            if (Directory.Exists(spaDist))
            {
                var spaProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(spaDist);
                app.UseStaticFiles(new StaticFileOptions { FileProvider = spaProvider, RequestPath = "" });
                app.MapFallbackToFile("index.html", new StaticFileOptions { FileProvider = spaProvider });
            }
        }

        return app;
    }

    // Minimal APIs only auto-validate antiforgery for typed [FromForm]-bound parameters; every
    // mutating endpoint here reads JSON bodies (or the raw multipart form manually), so none of
    // them trip that automatic check. Validate explicitly for every non-safe method instead.
    private static async ValueTask<object?> ValidateAntiforgery(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var method = ctx.HttpContext.Request.Method;
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) &&
            !HttpMethods.IsOptions(method) && !HttpMethods.IsTrace(method))
        {
            var antiforgery = ctx.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            try
            {
                await antiforgery.ValidateRequestAsync(ctx.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.StatusCode(StatusCodes.Status400BadRequest);
            }
        }
        return await next(ctx);
    }
}