using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Goal-area actor messages.
public sealed record GetGoals;
public sealed record GetGoal(int Id);
public sealed record DeleteGoal(int Id);
public sealed record RestoreGoal(int Id);
public sealed record PurgeGoal(int Id);
public sealed record GetDeletedGoals;
public sealed record GetDeletedGoal(int Id);

public sealed record CreateGoal(string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline)
{
    public static CreateGoal From(CreateGoalRequest r) => new(r.Title, r.Description, r.TargetAmount, r.CurrentAmount, r.Deadline);
    public CreateGoalRequest ToRequest() => new(Title, Description, TargetAmount, CurrentAmount, Deadline);
}

public sealed record UpdateGoal(int Id, string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateGoal From(int id, UpdateGoalRequest r) => new(id, r.Title, r.Description, r.TargetAmount, r.CurrentAmount, r.Deadline);
    public UpdateGoalRequest ToRequest() => new(Id, Title, Description, TargetAmount, CurrentAmount, Deadline);
}