using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class EventEndpoints
{
    public static RouteGroupBuilder MapEventEndpoints(this RouteGroupBuilder api)
    {
        // Events / Calendar
        api.MapGet("/events", async (DateTime? from, DateTime? to, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<EventActor>().AskRequired<List<ShelterEventDto>>(new GetEvents(from, to), ct)));

        api.MapGet("/events/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<EventActor>().AskFor<ShelterEventDto>(new GetEvent(id), ct);
            return shelterEvent is null ? Results.NotFound() : Results.Ok(shelterEvent);
        });

        api.MapPost("/events", async (CreateEventRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<EventActor>().AskRequired<ShelterEventDto>(request, ct);
            return Results.Created($"/api/events/{shelterEvent.Id}", shelterEvent);
        });

        api.MapPut("/events/{id:int}", async (int id, UpdateEventRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var shelterEvent = await actors.Get<EventActor>().AskFor<ShelterEventDto>(request with { Id = id }, ct);
            return shelterEvent is null ? Results.NotFound() : Results.Ok(shelterEvent);
        });

        api.MapDelete("/events/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<EventActor>(new DeleteEvent(id), ct)).RequireAuthorization("Manager");

        return api;
    }
}
