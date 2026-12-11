using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class AdoptionEndpoints
{
    public static RouteGroupBuilder MapAdoptionEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/adoptions", async (AdoptionStatus? status, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<AdoptionActor>().AskRequired<List<AdoptionDto>>(new GetAdoptions(status), ct)));

        api.MapGet("/adoptions/paged", async (AdoptionStatus? status, int? page, int? pageSize, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<AdoptionActor>().AskRequired<Page<AdoptionDto>>(new GetAdoptionsPaged(status, page ?? 1, pageSize ?? 25), ct)));

        api.MapGet("/adoptions/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<AdoptionActor>().AskRequired<List<AdoptionDto>>(new GetDeletedAdoptions(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/adoptions/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(new GetDeletedAdoption(id), ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        }).RequireAuthorization("Manager");

        api.MapGet("/adoptions/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(new GetAdoption(id), ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        });

        api.MapPost("/adoptions", async (CreateAdoptionRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskRequired<AdoptionDto>(request, ct);
            return Results.Created($"/api/adoptions/{adoption.Id}", adoption);
        });

        api.MapPut("/adoptions/{id:int}", async (int id, UpdateAdoptionRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(request with { Id = id }, ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        }).RequireAuthorization("Manager");

        api.MapPut("/adoptions/{id:int}/status", async (int id, UpdateAdoptionStatusRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(request with { Id = id }, ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        }).RequireAuthorization("Manager");

        api.MapDelete("/adoptions/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<AdoptionActor>(new DeleteAdoption(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/adoptions/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<AdoptionActor>(new RestoreAdoption(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/adoptions/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<AdoptionActor>(new PurgeAdoption(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/adoptions/{id:int}/advance", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(new AdvanceAdoption(id), ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        }).RequireAuthorization("Manager");

        api.MapPost("/adoptions/{id:int}/reject", async (int id, IActorRegistry actors, CancellationToken ct) =>
        {
            var adoption = await actors.Get<AdoptionActor>().AskFor<AdoptionDto>(
                new UpdateAdoptionStatusRequest(id, AdoptionStatus.Rejected, null), ct);
            return adoption is null ? Results.NotFound() : Results.Ok(adoption);
        }).RequireAuthorization("Manager");

        // CSV export
        api.MapGet("/export/adoptions", async (IActorRegistry actors, CancellationToken ct) =>
        {
            var all = await actors.Get<AdoptionActor>().AskRequired<List<AdoptionDto>>(new GetAdoptions(null), ct);
            var rows = new List<string> { "ID,Applicant Name,Email,Phone,Type,Status,Dog Name,Created,Updated,Notes" };
            rows.AddRange(all.Select(a => string.Join(",",
                Csv.Field(a.Id),
                Csv.Field(a.ApplicantName),
                Csv.Field(a.ApplicantEmail),
                Csv.Field(a.ApplicantPhone),
                Csv.Field(a.Type.ToString()),
                Csv.Field(a.Status.ToString()),
                Csv.Field(a.Dog?.Name),
                Csv.Field(a.CreatedAt.ToString("yyyy-MM-dd")),
                Csv.Field(a.UpdatedAt?.ToString("yyyy-MM-dd")),
                Csv.Field(a.Notes))));
            return Results.File(Csv.Bytes(rows), "text/csv", $"adoptions-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }).RequireAuthorization("Manager");

        // Reports (sourced from adoption data) — CQRS read models stay direct.
        api.MapGet("/reports/adoption-conversion", async (int? year, IAdoptionQueries reports) =>
            Results.Ok(await reports.GetConversionStatsAsync(year ?? DateTime.UtcNow.Year)))
            .RequireAuthorization();

        api.MapGet("/reports/shelter-stay", async (IAdoptionQueries reports) =>
            Results.Ok(await reports.GetShelterStayStatsAsync()))
            .RequireAuthorization();

        return api;
    }
}
