using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

/// <summary>Medical record aggregate. Records are listed per dog; single-record routes are flat, like medications.</summary>
public static class MedicalRecordEndpoints
{
    public static RouteGroupBuilder MapMedicalRecordEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/dogs/{id:int}/medical", async (int id, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<MedicalRecordActor>().AskRequired<List<MedicalRecordDto>>(new GetMedicalRecords(id), ct)));

        api.MapPost("/dogs/{id:int}/medical", async (int id, CreateMedicalRecordRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var record = await actors.Get<MedicalRecordActor>().AskFor<MedicalRecordDto>(AddMedicalRecord.From(id, request), ct);
            return record is null
                ? Results.NotFound()
                : Results.Created($"/api/dogs/{id}/medical/{record.Id}", record);
        });

        api.MapGet("/medical/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<MedicalRecordActor>().AskRequired<List<MedicalRecordDto>>(new GetDeletedMedicalRecords(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/medical/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicalRecordActor>().AskFor<MedicalRecordDto>(new GetDeletedMedicalRecord(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/medical/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicalRecordActor>().AskFor<MedicalRecordDto>(new GetMedicalRecord(id), ct)));

        api.MapPut("/medical/{id:int}", async (int id, UpdateMedicalRecordRequest request, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<MedicalRecordActor>().AskFor<MedicalRecordDto>(UpdateMedicalRecord.From(id, request), ct)));

        api.MapDelete("/medical/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicalRecordActor>(new DeleteMedicalRecord(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/medical/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicalRecordActor>(new RestoreMedicalRecord(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/medical/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<MedicalRecordActor>(new PurgeMedicalRecord(id), ct))
            .RequireAuthorization("Manager");

        return api;
    }
}