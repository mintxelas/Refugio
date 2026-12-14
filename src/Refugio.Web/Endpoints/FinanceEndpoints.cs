using System.Security.Claims;
using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Common;
using Refugio.Domain.Helpers;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class FinanceEndpoints
{
    public static RouteGroupBuilder MapFinanceEndpoints(this RouteGroupBuilder api)
    {
        // Donations
        api.MapGet("/donations", async (ClaimsPrincipal user, IActorRegistry actors, CancellationToken ct) =>
        {
            var donations = await actors.Get<DonationActor>().AskRequired<List<DonationDto>>(new GetDonations(), ct);
            return Results.Ok(donations.Select(d => d.VisibleTo(user)));
        });

        api.MapGet("/donations/paged", async (int? page, int? pageSize, ClaimsPrincipal user, IActorRegistry actors, CancellationToken ct) =>
        {
            var result = await actors.Get<DonationActor>().AskRequired<Page<DonationDto>>(new GetDonationsPaged(page ?? 1, pageSize ?? 25), ct);
            return Results.Ok(result with { Items = result.Items.Select(d => d.VisibleTo(user)).ToList() });
        });

        api.MapGet("/donations/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<DonationActor>().AskRequired<List<DonationDto>>(new GetDeletedDonations(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/donations/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<DonationActor>().AskFor<DonationDto>(new GetDeletedDonation(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/donations/{id:int}", async (int id, ClaimsPrincipal user, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound((await actors.Get<DonationActor>().AskFor<DonationDto>(new GetDonation(id), ct))?.VisibleTo(user)));

        api.MapPost("/donations", async (CreateDonationRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var donation = await actors.Get<DonationActor>().AskRequired<DonationDto>(RecordDonation.From(request), ct);
            return Results.Created($"/api/donations/{donation.Id}", donation);
        });

        api.MapPut("/donations/{id:int}", async (int id, UpdateDonationRequest request, ClaimsPrincipal user, IActorRegistry actors, CancellationToken ct) =>
        {
            var donations = actors.Get<DonationActor>();
            var update = UpdateDonation.From(id, request);
            // A volunteer never received the tax ID, so their edit keeps the stored one.
            if (!user.IsInRole(Roles.Manager))
                update = update with { TaxId = (await donations.AskFor<DonationDto>(new GetDonation(id), ct))?.TaxId };

            return ApiResults.OkOrNotFound((await donations.AskFor<DonationDto>(update, ct))?.VisibleTo(user));
        });

        api.MapDelete("/donations/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DonationActor>(new DeleteDonation(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/donations/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DonationActor>(new RestoreDonation(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/donations/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DonationActor>(new PurgeDonation(id), ct))
            .RequireAuthorization("Manager");

        // Expenses
        api.MapGet("/expenses", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<ExpenseActor>().AskRequired<List<ExpenseDto>>(new GetExpenses(), ct)));

        api.MapGet("/expenses/paged", async (int? page, int? pageSize, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<ExpenseActor>().AskRequired<Page<ExpenseDto>>(new GetExpensesPaged(page ?? 1, pageSize ?? 25), ct)));

        api.MapGet("/expenses/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<ExpenseActor>().AskRequired<List<ExpenseDto>>(new GetDeletedExpenses(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/expenses/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<ExpenseActor>().AskFor<ExpenseDto>(new GetDeletedExpense(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/expenses/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<ExpenseActor>().AskFor<ExpenseDto>(new GetExpense(id), ct)));

        api.MapPost("/expenses", async (CreateExpenseRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var expense = await actors.Get<ExpenseActor>().AskRequired<ExpenseDto>(RecordExpense.From(request), ct);
            return Results.Created($"/api/expenses/{expense.Id}", expense);
        });

        api.MapPut("/expenses/{id:int}", async (int id, UpdateExpenseRequest request, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<ExpenseActor>().AskFor<ExpenseDto>(UpdateExpense.From(id, request), ct)));

        api.MapDelete("/expenses/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<ExpenseActor>(new DeleteExpense(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/expenses/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<ExpenseActor>(new RestoreExpense(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/expenses/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<ExpenseActor>(new PurgeExpense(id), ct))
            .RequireAuthorization("Manager");

        // Expense receipt gallery — multiple images per expense, no default
        api.MapGet("/expenses/{id:int}/photos", async (int id, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<ExpenseActor>().AskRequired<List<ExpensePhotoDto>>(new GetExpensePhotos(id), ct)));

        // JSON upload variant for the React SPA.
        api.MapPost("/expenses/{id:int}/photos/upload", async (int id, HttpContext ctx, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            // Liveness is checked before saving files: a dead expense must not leave orphan photos on disk.
            if (!await actors.Get<ExpenseActor>().AskRequired<bool>(new ExpenseIsLive(id), ct)) return Results.NotFound();
            var dir = Path.Combine(env.WebRootPath, "photos", "finance", "expenses", id.ToString());
            var urls = await PhotoFiles.SaveGalleryUploads(ctx.Request.Form.Files, dir, $"/photos/finance/expenses/{id}");
            foreach (var url in urls)
                await actors.Get<ExpenseActor>().AskFor<ExpensePhotoDto>(new AddExpensePhoto(id, url), ct);
            return urls.Count == 0 ? Results.BadRequest(new { error = "no_valid_files" }) : Results.Ok(new { urls });
        }).RequireAuthorization();

        api.MapPost("/expenses/photos/{photoId:int}/delete", async (int photoId, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            var url = await actors.Get<ExpenseActor>().AskFor<string>(new RemoveExpensePhoto(photoId), ct);
            if (url is null) return Results.NotFound();
            PhotoFiles.DeleteByUrl(env, url);
            return Results.NoContent();
        }).RequireAuthorization("Manager");

        // Goals
        api.MapGet("/goals", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<GoalActor>().AskRequired<List<GoalDto>>(new GetGoals(), ct)));

        api.MapGet("/goals/deleted", async (IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<GoalActor>().AskRequired<List<GoalDto>>(new GetDeletedGoals(), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/goals/deleted/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<GoalActor>().AskFor<GoalDto>(new GetDeletedGoal(id), ct)))
            .RequireAuthorization("Manager");

        api.MapGet("/goals/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<GoalActor>().AskFor<GoalDto>(new GetGoal(id), ct)));

        api.MapPost("/goals", async (CreateGoalRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var goal = await actors.Get<GoalActor>().AskRequired<GoalDto>(CreateGoal.From(request), ct);
            return Results.Created($"/api/goals/{goal.Id}", goal);
        });

        api.MapPut("/goals/{id:int}", async (int id, UpdateGoalRequest request, IActorRegistry actors, CancellationToken ct) =>
            ApiResults.OkOrNotFound(await actors.Get<GoalActor>().AskFor<GoalDto>(UpdateGoal.From(id, request), ct)));

        api.MapDelete("/goals/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<GoalActor>(new DeleteGoal(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/goals/{id:int}/restore", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<GoalActor>(new RestoreGoal(id), ct))
            .RequireAuthorization("Manager");

        api.MapPost("/goals/{id:int}/purge", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<GoalActor>(new PurgeGoal(id), ct))
            .RequireAuthorization("Manager");

        // Finance summary — CQRS read model stays direct.
        api.MapGet("/finances/summary", async (int? year, IFinanceQueries financeQueries) =>
            Results.Ok(await financeQueries.GetSummaryAsync(year ?? DateTime.UtcNow.Year)));

        // CSV exports
        api.MapGet("/export/donations", async (IActorRegistry actors, CancellationToken ct) =>
        {
            var donations = await actors.Get<DonationActor>().AskRequired<List<DonationDto>>(new GetDonations(), ct);
            return Csv.Export($"donations-{DateTime.UtcNow:yyyy-MM-dd}.csv",
                ["Date", "Donor Name", "Category", "Amount", "Notes", "Tax ID"],
                donations,
                d => [d.Date.ToString("yyyy-MM-dd"), d.DonorName, d.Category.ToString(),
                      d.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), d.Notes, d.TaxId]);
        }).RequireAuthorization("Manager");

        api.MapGet("/export/expenses", async (IActorRegistry actors, CancellationToken ct) =>
        {
            var expenses = await actors.Get<ExpenseActor>().AskRequired<List<ExpenseDto>>(new GetExpenses(), ct);
            return Csv.Export($"expenses-{DateTime.UtcNow:yyyy-MM-dd}.csv",
                ["Date", "Description", "Category", "Amount", "Notes"],
                expenses,
                e => [e.Date.ToString("yyyy-MM-dd"), e.Description, e.Category.ToString(),
                      e.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), e.Notes]);
        }).RequireAuthorization("Manager");

        return api;
    }
}