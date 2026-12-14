namespace Refugio.Actors.Messages;

// Task-area actor messages. CreateTask is an application command.
public sealed record GetTasks(bool IncludeCompleted);
public sealed record CompleteTask(int Id);
public sealed record DeleteTask(int Id);