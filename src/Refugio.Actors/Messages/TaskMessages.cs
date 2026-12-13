using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Task-area actor messages.
public sealed record GetTasks(bool IncludeCompleted);
public sealed record CompleteTask(int Id);
public sealed record DeleteTask(int Id);

public sealed record CreateTask(string Title, DateTime DueDateTime, string? Notes, int? AssignedVolunteerId, string? Location)
{
    public static CreateTask From(CreateTaskRequest r) => new(r.Title, r.DueDateTime, r.Notes, r.AssignedVolunteerId, r.Location);
    public CreateTaskRequest ToRequest() => new(Title, DueDateTime, Notes, AssignedVolunteerId, Location);
}