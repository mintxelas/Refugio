using System.Security.Claims;
using System.Text;
using Akka.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Domain.Entities;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

/// <summary>ToString masks the password, so a logged request never carries it.</summary>
public record LoginRequest(string Email, string Password)
{
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Email = {Email}, Password = ***");
        return true;
    }
}

/// <summary>ToString masks all three passwords, so a logged request never carries them.</summary>
public record ChangePasswordJsonRequest(string CurrentPassword, string NewPassword, string ConfirmPassword)
{
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append("CurrentPassword = ***, NewPassword = ***, ConfirmPassword = ***");
        return true;
    }
}

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapApiAuthEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", async (LoginRequest body, HttpContext ctx, IActorRegistry actors, CancellationToken ct) =>
        {
            var v = await actors.Get<VolunteerActor>().AskFor<VolunteerDto>(new Login(body.Email, body.Password), ct);
            if (v is null) return Results.Unauthorized();
            var role = VolunteerSession.RoleClaimFor(v.Role);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, v.Id.ToString()),
                new(ClaimTypes.Name, v.Name),
                new(ClaimTypes.Email, v.Email),
                new(ClaimTypes.Role, role),
            };
            await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
            return Results.Ok(new { id = v.Id, name = v.Name, email = v.Email, role });
        }).AllowAnonymous().RequireRateLimiting("auth");

        api.MapGet("/auth/me", (HttpContext ctx) =>
        {
            if (ctx.User.Identity?.IsAuthenticated != true) return Results.Unauthorized();
            return Results.Ok(new
            {
                id = int.Parse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)!),
                name = ctx.User.FindFirstValue(ClaimTypes.Name),
                email = ctx.User.FindFirstValue(ClaimTypes.Email),
                role = ctx.User.FindFirstValue(ClaimTypes.Role),
            });
        }).RequireAuthorization();

        api.MapPost("/auth/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Ok();
        }).AllowAnonymous();

        api.MapPost("/auth/change-password", async (ChangePasswordJsonRequest body, HttpContext ctx, IActorRegistry actors, CancellationToken ct) =>
        {
            var id = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (id is null) return Results.Unauthorized();
            if (string.IsNullOrEmpty(body.NewPassword) || body.NewPassword.Length < Volunteer.MinPasswordLength || body.NewPassword != body.ConfirmPassword)
                return Results.BadRequest(new { error = "invalid" });
            var ok = await actors.Get<VolunteerActor>().AskRequired<bool>(
                new ChangePassword(int.Parse(id), body.CurrentPassword, body.NewPassword), ct);
            if (!ok) return Results.BadRequest(new { error = "wrong_current" });
            // The password stamp changed; re-issue the cookie so this session stays valid (others die).
            await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, ctx.User);
            return Results.Ok(new { success = true });
        }).RequireAuthorization().RequireRateLimiting("auth");

        return api;
    }
}
