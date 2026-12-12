using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class ShelterEventEndpoints
{
    public static RouteGroupBuilder MapShelterEventEndpoints(this RouteGroupBuilder api)
    {
        // Events / Calendar
        api.MapGet("/events", async (DateTime? from, DateTime? to, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<ShelterEventActor>().AskRequired<List<ShelterEventDto>>(new GetShelterEvents(from, to), ct)));

        api.MapGet("/events/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<ShelterEventActor>().AskFor<ShelterEventDto>(new GetShelterEvent(id), ct);
            return shelterEvent is null ? Results.NotFound() : Results.Ok(shelterEvent);
        });

        api.MapPost("/events", async (CreateShelterEventRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<ShelterEventActor>().AskRequired<ShelterEventDto>(request, ct);
            return Results.Created($"/api/events/{shelterEvent.Id}", shelterEvent);
        });

        api.MapPut("/events/{id:int}", async (int id, UpdateShelterEventRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<ShelterEventActor>().AskFor<ShelterEventDto>(request with { Id = id }, ct);
            return shelterEvent is null ? Results.NotFound() : Results.Ok(shelterEvent);
        });

        api.MapDelete("/events/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<ShelterEventActor>(new DeleteShelterEvent(id), ct)).RequireAuthorization("Manager");

        return api;
    }
}
