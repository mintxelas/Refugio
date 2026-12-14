using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Refugio.Actors;
using Refugio.Application;
using Refugio.Domain.Helpers;
using Refugio.Infrastructure;
using Refugio.Infrastructure.Data;
using Refugio.Web.Helpers;
using System.Threading.RateLimiting;

namespace Refugio.Web.Extensions;

/// <summary>Service registration for the whole app, grouped by concern.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Database, the three layers, JSON, OpenAPI, CORS, cookie auth, antiforgery and rate limiting.</summary>
    public static IServiceCollection AddShelterServices(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDbContext<ShelterDbContext>(opt =>
            opt.UseSqlite("Data Source=shelter.db"));

        services.AddApplicationServices();
        services.AddInfrastructureServices();
        services.AddShelterActors();

        services.ConfigureHttpJsonOptions(opts =>
        {
            opts.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
            opts.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info.Title = "Refugio Shelter API";
                doc.Info.Version = "v1";
                return Task.CompletedTask;
            });
        });

        services.AddCors(opts =>
            opts.AddPolicy("Mobile", p => p
                .WithOrigins("http://localhost:8081", "http://localhost:19006")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()));

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(opt =>
            {
                opt.LoginPath = "/login";
                opt.AccessDeniedPath = "/";
                opt.ExpireTimeSpan = TimeSpan.FromDays(7);
                opt.SlidingExpiration = true;
                opt.Cookie.HttpOnly = true;
                opt.Cookie.SecurePolicy = environment.IsProduction()
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                opt.Cookie.SameSite = environment.IsDevelopment()
                    ? SameSiteMode.Lax
                    : SameSiteMode.Strict;
                opt.Events.OnSigningIn = VolunteerSession.AddStampAsync;
                opt.Events.OnValidatePrincipal = VolunteerSession.ValidateAsync;
                opt.Events.OnRedirectToLogin = ApiAuthStatus.Or(StatusCodes.Status401Unauthorized, opt.Events.OnRedirectToLogin);
                opt.Events.OnRedirectToAccessDenied = ApiAuthStatus.Or(StatusCodes.Status403Forbidden, opt.Events.OnRedirectToAccessDenied);
            });
        services.AddAuthorization(opts =>
            opts.AddPolicy("Manager", p => p.RequireRole(Roles.Manager)));

        // CSRF protection: double-submit header pattern. The SPA fetches a token from
        // GET /api/antiforgery/token and echoes it back in the X-XSRF-TOKEN header on every
        // mutating request; the antiforgery cookie itself stays HttpOnly (JS never reads it).
        services.AddAntiforgery(opts => opts.HeaderName = "X-XSRF-TOKEN");

        // Throttle credential-guessing attempts against auth endpoints, per client IP.
        // Configurable so integration tests (many logins per run, one shared factory) can raise the limit.
        var authRateLimitPermits = configuration.GetValue("Auth:RateLimitPermitLimit", 5);
        var authRateLimitWindow = TimeSpan.FromSeconds(configuration.GetValue("Auth:RateLimitWindowSeconds", 60));
        services.AddRateLimiter(opts =>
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

        return services;
    }
}