using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes fundraising-goal operations to IGoalService.</summary>
public sealed class GoalActor : ShelterActorBase<IGoalService>
{
    public GoalActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetGoals>(async (s, _) => await s.GetGoalsAsync());
        Query<GetGoal>(async (s, m) => await s.GetGoalAsync(m.Id));
        Query<GetDeletedGoals>(async (s, _) => await s.GetDeletedGoalsAsync());
        Query<GetDeletedGoal>(async (s, m) => await s.GetDeletedGoalAsync(m.Id));
        Command<CreateGoal>(async (s, m) => await s.CreateGoalAsync(m));
        Command<UpdateGoal>(async (s, m) => await s.UpdateGoalAsync(m));
        Command<DeleteGoal>(async (s, m) => await s.DeleteGoalAsync(m.Id));
        Command<RestoreGoal>(async (s, m) => await s.RestoreGoalAsync(m.Id));
        Command<PurgeGoal>(async (s, m) => await s.PurgeGoalAsync(m.Id));
    }
}