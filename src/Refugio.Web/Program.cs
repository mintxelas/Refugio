using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Refugio.Actors;
using Refugio.Application;
using Refugio.Domain.Common;
using Refugio.Domain.Helpers;
using Refugio.Infrastructure;
using Refugio.Infrastructure.Data;
using Refugio.Web.Endpoints;
using Refugio.Web.Helpers;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ShelterDbContext>(opt =>
    opt.UseSqlite("Data Source=shelter.db"));

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();
builder.Services.AddShelterActors();

builder.Services.ConfigureHttpJsonOptions(opts =>
{
    opts.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    opts.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "Refugio Shelter API";
        doc.Info.Version = "v1";
        return Task.CompletedTask;
    });
});

builder.Services.AddCors(opts =>
    opts.AddPolicy("Mobile", p => p
        .WithOrigins("http://localhost:8081", "http://localhost:19006")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/login";
        opt.AccessDeniedPath = "/";
        opt.ExpireTimeSpan = TimeSpan.FromDays(7);
        opt.SlidingExpiration = true;
        opt.Cookie.HttpOnly = true;
        opt.Cookie.SecurePolicy = builder.Environment.IsProduction()
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;
        opt.Cookie.SameSite = builder.Environment.IsDevelopment()
            ? SameSiteMode.Lax
            : SameSiteMode.Strict;
        opt.Events.OnSigningIn = VolunteerSession.AddStampAsync;
        opt.Events.OnValidatePrincipal = VolunteerSession.ValidateAsync;
        opt.Events.OnRedirectToLogin = ApiAuthStatus.Or(StatusCodes.Status401Unauthorized, opt.Events.OnRedirectToLogin);
        opt.Events.OnRedirectToAccessDenied = ApiAuthStatus.Or(StatusCodes.Status403Forbidden, opt.Events.OnRedirectToAccessDenied);
    });
builder.Services.AddAuthorization(opts =>
    opts.AddPolicy("Manager", p => p.RequireRole(Roles.Manager)));

// CSRF protection: double-submit header pattern. The SPA fetches a token from
// GET /api/antiforgery/token and echoes it back in the X-XSRF-TOKEN header on every
// mutating request; the antiforgery cookie itself stays HttpOnly (JS never reads it).
builder.Services.AddAntiforgery(opts => opts.HeaderName = "X-XSRF-TOKEN");

// Throttle credential-guessing attempts against auth endpoints, per client IP.
// Configurable so integration tests (many logins per run, one shared factory) can raise the limit.
var authRateLimitPermits = builder.Configuration.GetValue("Auth:RateLimitPermitLimit", 5);
var authRateLimitWindow = TimeSpan.FromSeconds(builder.Configuration.GetValue("Auth:RateLimitWindowSeconds", 60));
builder.Services.AddRateLimiter(opts =>
{
    opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opts.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authRateLimitPermits,
            Window = authRateLimitWindow,
            QueueLimit = 0,
        }));
});

var app = builder.Build();

// Demo password only outside Production; a fresh Production DB requires Seed:ManagerPassword.
DatabaseInitializer.Initialize(app.Services,
    app.Configuration["Seed:ManagerPassword"] ?? (app.Environment.IsProduction() ? null : "shelter123"));

// The Pi deployment sits behind a reverse proxy that terminates TLS; Kestrel itself only ever
// sees plain HTTP. Without this, redirects (e.g. the cookie-auth login redirect) are built with
// scheme "http", which browsers block as mixed content on an https:// page. Defaults trust only
// loopback proxies, which matches the proxy running on the same Pi as Kestrel.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Map input errors (ArgumentException) to 400 and domain rule violations to 409 problem details.
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    switch (error)
    {
        case ArgumentException:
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
app.Use(async (ctx, next) =>
{
    var headers = ctx.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    if (!app.Environment.IsDevelopment())
        headers.ContentSecurityPolicy = contentSecurityPolicy;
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
app.UseStaticFiles();
if (app.Environment.IsDevelopment())
    app.UseCors("Mobile"); // Expo dev servers only; native mobile fetch needs no CORS.
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/api/antiforgery/token", (IAntiforgery antiforgery, HttpContext ctx) =>
    Results.Text(antiforgery.GetAndStoreTokens(ctx).RequestToken!))
    .AllowAnonymous();

// Minimal APIs only auto-validate antiforgery for typed [FromForm]-bound parameters; every
// mutating endpoint here reads JSON bodies (or the raw multipart form manually), so none of
// them trip that automatic check. Validate explicitly for every non-safe method instead.
async ValueTask<object?> ValidateAntiforgery(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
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

var api = app.MapGroup("/api").RequireAuthorization().AddEndpointFilter(ValidateAntiforgery);
api.MapApiAuthEndpoints();
api.MapDogEndpoints();
api.MapAdoptionEndpoints();
api.MapTaskEndpoints();
api.MapFinanceEndpoints();
api.MapVolunteerEndpoints();
api.MapShelterEventEndpoints();
api.MapSettingsEndpoints();

// In production: serve the React SPA from ClientApp/dist (produced by publish target).
// In development: SpaProxy starts Vite and forwards SPA requests to it automatically.
if (!app.Environment.IsDevelopment())
{
    var spaDist = Path.Combine(builder.Environment.ContentRootPath, "ClientApp", "dist");
    if (Directory.Exists(spaDist))
    {
        var spaProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(spaDist);
        app.UseStaticFiles(new StaticFileOptions { FileProvider = spaProvider, RequestPath = "" });
        app.MapFallbackToFile("index.html", new StaticFileOptions { FileProvider = spaProvider });
    }
}

app.Run();

public partial class Program { }
