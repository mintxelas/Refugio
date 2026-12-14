using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

/// <summary>Dog aggregate: dashboard reads, reports and dog CRUD. Photos live in <see cref="DogPhotoEndpoints"/>.</summary>
public static class DogEndpoints
{
    public static RouteGroupBuilder MapDogEndpoints(this RouteGroupBuilder api)
    {
        // Dashboard: donation figures and urgent medications are for logged-in users only.
        api.MapGet("/dashboard", async (IDashboardQueries dashboard) =>
            Results.Ok(await dashboard.GetStatsAsync())).RequireAuthorization();

        // Upcoming vet visits (used by the Health page in the React SPA)
        api.MapGet("/reports/upcoming-visits", async (int? daysAhead, IMedicalQueries medicalQueries) =>
            Results.Ok(await medicalQueries.GetUpcomingVisitsAsync(daysAhead ?? 7)))
            .RequireAuthorization();

        // Dogs needing urgent medication attention (used by the Health page's urgent-meds drill-down)
        api.MapGet("/reports/urgent-medications", async (IDashboardQueries dashboard) =>
            Results.Ok(await dashboard.GetUrgentMedicationsAsync()))
            .RequireAuthorization();

        // Dogs
        api.MapGet("/dogs", async (string? search, DogStatus? status, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<DogActor>().AskRequired<List<DogDto>>(new GetDogs(search, status), ct))).AllowAnonymous();

        api.MapGet("/dogs/paged", async (string? search, DogStatus? status, int? page, int? pageSize, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<DogActor>().AskRequired<Page<DogDto>>(new GetDogsPaged(search, status, page ?? 1, pageSize ?? 20), ct))).AllowAnonymous();

        api.MapGet("/dogs/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<DogActor>().AskRequired<List<DogDto>>(new GetDeletedDogs(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/dogs/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<DogActor>().AskFor<DogDto>(new GetDeletedDog(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/dogs/{id:int}", async (int id, HttpContext ctx, IActorRegistry actors, CancellationToken ct) =>
        {
            var dog = await actors.Get<DogActor>().AskFor<DogDto>(new GetDog(id), ct);
            if (dog is null) return Results.NotFound();
            // Public catalog: anonymous callers never see medical history.
            return ctx.User.Identity?.IsAuthenticated == true
                ? Results.Ok(dog)
                : Results.Ok(dog with { MedicalRecords = null, Medications = null });
        }).AllowAnonymous();

        api.MapPost("/dogs", async (CreateDogRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var dog = await actors.Get<DogActor>().AskRequired<DogDto>(CheckInDog.From(request), ct);
            return Results.Created($"/api/dogs/{dog.Id}", dog);
        });

        api.MapPut("/dogs/{id:int}", async (int id, UpdateDogRequest request, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<DogActor>().AskFor<DogDto>(UpdateDog.From(id, request), ct)));

        api.MapDelete("/dogs/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DogActor>(new DeleteDog(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/dogs/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DogActor>(new RestoreDog(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/dogs/{id:int}/purge", async (int id, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            var urls = await actors.Get<DogActor>().AskFor<List<string>>(new PurgeDog(id), ct);
            if (urls is null) return Results.NotFound();
            foreach (var url in urls) PhotoFiles.DeleteByUrl(env, url);
            return Results.NoContent();
        }).RequireAuthorization("Manager");

        return api;
    }
}