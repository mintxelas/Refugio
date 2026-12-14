using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

public static class TaskEndpoints
{
    public static RouteGroupBuilder MapTaskEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/tasks", async (bool? includeCompleted, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<TaskActor>().AskRequired<List<ShelterTaskDto>>(new GetTasks(includeCompleted ?? false), ct)));

        api.MapPost("/tasks", async (CreateTaskRequest request, IActorRegistry actors, CancellationToken ct) =>
        {
            var task = await actors.Get<TaskActor>().AskRequired<ShelterTaskDto>(CreateTask.From(request), ct);
            return Results.Created($"/api/tasks/{task.Id}", task);
        });

        api.MapPut("/tasks/{id:int}/complete", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<TaskActor>(new CompleteTask(id), ct));

        api.MapDelete("/tasks/{id:int}", async (int id, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<TaskActor>(new DeleteTask(id), ct))
            .RequireAuthorization("Manager");

        return api;
    }
}
