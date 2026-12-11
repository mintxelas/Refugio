using System.Security.Claims;
using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Helpers;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class VolunteerEndpoints
{
    public static RouteGroupBuilder MapVolunteerEndpoints(this RouteGroupBuilder api)
    {
        // Volunteers
        api.MapGet("/volunteers", async (VolunteerStatus? status, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<VolunteerActor>().AskRequired<List<VolunteerDto>>(new GetVolunteers(status), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/volunteers/paged", async (VolunteerStatus? status, int? page, int? pageSize, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<VolunteerActor>().AskRequired<Page<VolunteerDto>>(new GetVolunteersPaged(status, page ?? 1, pageSize ?? 25), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/volunteers/counts", async (IVolunteerQueries volunteerQueries) =>
            Results.Ok(await volunteerQueries.GetCountsAsync()));

        api.MapGet("/volunteers/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<VolunteerActor>().AskRequired<List<VolunteerDto>>(new GetDeletedVolunteers(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/volunteers/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var volunteer = await actors.Get<VolunteerActor>().AskFor<VolunteerDto>(new GetDeletedVolunteer(id), ct);
            return volunteer is null ? Results.NotFound() : Results.Ok(volunteer);
        }).RequireAuthorization("Manager");

        api.MapGet("/volunteers/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var volunteer = await actors.Get<VolunteerActor>().AskFor<VolunteerDto>(new GetVolunteer(id), ct);
            return volunteer is null ? Results.NotFound() : Results.Ok(volunteer);
        }).RequireAuthorization("Manager");

        api.MapPut("/volunteers/{id:int}", async (int id, UpdateVolunteerRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var volunteer = await actors.Get<VolunteerActor>().AskFor<VolunteerDto>(request with { Id = id }, ct);
            return volunteer is null ? Results.NotFound() : Results.Ok(volunteer);
        }).RequireAuthorization("Manager");

        api.MapPost("/volunteers", async (CreateVolunteerRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var volunteer = await actors.Get<VolunteerActor>().AskRequired<VolunteerDto>(request, ct);
            return Results.Created($"/api/volunteers/{volunteer.Id}", volunteer);
        }).RequireAuthorization("Manager");

        api.MapPut("/volunteers/{id:int}/status", async (int id, UpdateVolunteerStatusRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var volunteer = await actors.Get<VolunteerActor>().AskFor<VolunteerDto>(new ChangeVolunteerStatus(id, request.Status), ct);
            return volunteer is null ? Results.NotFound() : Results.Ok(volunteer);
        }).RequireAuthorization("Manager");

        api.MapDelete("/volunteers/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<VolunteerActor>(new DeleteVolunteer(id), ct)).RequireAuthorization("Manager");

        api.MapPost("/volunteers/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<VolunteerActor>(new RestoreVolunteer(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/volunteers/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<VolunteerActor>(new PurgeVolunteer(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/volunteers/{id:int}/photo", async (int id, HttpContext ctx, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            if (!IsSelfOrManager(ctx, id)) return Results.Forbid();
            var dir = Path.Combine(env.WebRootPath, "photos", "volunteer", id.ToString());
            var url = await PhotoFiles.SavePrimaryPhoto(ctx.Request.Form.Files.GetFile("Photo"), dir, $"/photos/volunteer/{id}");
            if (url is not null)
                await actors.Get<VolunteerActor>().AskRequired<bool>(new SetVolunteerPhoto(id, url), ct);
            return Results.Redirect($"/volunteers/{id}");
        }).RequireAuthorization();

        api.MapPost("/volunteers/{id:int}/photo/delete", async (int id, HttpContext ctx, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            if (!IsSelfOrManager(ctx, id)) return Results.Forbid();
            await actors.Get<VolunteerActor>().AskRequired<bool>(new SetVolunteerPhoto(id, null), ct);
            var dir = Path.Combine(env.WebRootPath, "photos", "volunteer", id.ToString());
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, "primary.*")) File.Delete(f);
            return Results.Redirect($"/volunteers/{id}");
        }).RequireAuthorization();

        return api;
    }

    private static bool IsSelfOrManager(HttpContext ctx, int volunteerId) =>
        ctx.User.IsInRole(Roles.Manager) ||
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) == volunteerId.ToString();
}
