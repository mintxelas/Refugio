namespace Refugio.Actors.Messages;

// Goal-area actor messages. Create/Update are application commands.
public sealed record GetGoals;
public sealed record GetGoal(int Id);
public sealed record DeleteGoal(int Id);
public sealed record RestoreGoal(int Id);
public sealed record PurgeGoal(int Id);
public sealed record GetDeletedGoals;
public sealed record GetDeletedGoal(int Id);