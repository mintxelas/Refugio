using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

/// <summary>Medication aggregate. Medications are listed per dog; single-record routes are flat, like medical records.</summary>
public static class MedicationEndpoints
{
    public static RouteGroupBuilder MapMedicationEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/dogs/{id:int}/medications", async (int id, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<MedicationActor>().AskRequired<List<MedicationDto>>(new GetMedications(id), ct)));

        api.MapPost("/dogs/{id:int}/medications", async (int id, CreateMedicationRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var medication = await actors.Get<MedicationActor>().AskFor<MedicationDto>(AddMedication.From(id, request), ct);
            return medication is null
                ? Results.NotFound()
                : Results.Created($"/api/dogs/{id}/medications/{medication.Id}", medication);
        });

        api.MapGet("/medications/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<MedicationActor>().AskRequired<List<MedicationDto>>(new GetDeletedMedications(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/medications/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicationActor>().AskFor<MedicationDto>(new GetDeletedMedication(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/medications/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicationActor>().AskFor<MedicationDto>(new GetMedication(id), ct)));

        api.MapPut("/medications/{id:int}", async (int id, UpdateMedicationRequest request, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicationActor>().AskFor<MedicationDto>(UpdateMedication.From(id, request), ct)));

        api.MapPost("/medications/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicationActor>(new RestoreMedication(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/medications/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicationActor>(new PurgeMedication(id), ct))
            .RequireAuthorization("Manager");

        api.MapDelete("/medications/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicationActor>(new DeleteMedication(id), ct))
            .RequireAuthorization("Manager");

        // Ends the course without deleting the record.
        api.MapPost("/medications/{id:int}/deactivate", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicationActor>(new DeactivateMedication(id), ct));

        return api;
    }
}