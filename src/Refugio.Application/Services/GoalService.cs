using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>Use cases for the Goal aggregate (fundraising goals).</summary>
public interface IGoalService
{
    Task<List<GoalDto>> GetGoalsAsync();
    Task<GoalDto?> GetGoalAsync(int id);
    Task<GoalDto> CreateGoalAsync(CreateGoal command);
    Task<GoalDto?> UpdateGoalAsync(UpdateGoal command);
    Task<bool> DeleteGoalAsync(int id);
    Task<bool> RestoreGoalAsync(int id);
    Task<bool> PurgeGoalAsync(int id);
    Task<List<GoalDto>> GetDeletedGoalsAsync();
    Task<GoalDto?> GetDeletedGoalAsync(int id);
}

public class GoalService(IGoalRepository goals, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IGoalService
{
    public async Task<List<GoalDto>> GetGoalsAsync()
        => (await goals.GetAllAsync()).Select(g => g.ToDto()).ToList();

    public async Task<GoalDto?> GetGoalAsync(int id)
        => (await goals.GetAsync(id))?.ToDto();

    public async Task<GoalDto> CreateGoalAsync(CreateGoal command)
    {
        var goal = Goal.Create(command.Title, command.Description, command.TargetAmount,
            command.CurrentAmount, command.Deadline);
        goals.Add(goal);
        await UnitOfWork.SaveChangesAsync();
        return goal.ToDto();
    }

    public async Task<GoalDto?> UpdateGoalAsync(UpdateGoal command)
    {
        var goal = await goals.GetAsync(command.Id);
        if (goal is null) return null;
        goal.Update(command.Title, command.Description, command.TargetAmount,
            command.CurrentAmount, command.Deadline);
        await UnitOfWork.SaveChangesAsync();
        return goal.ToDto();
    }

    public Task<bool> DeleteGoalAsync(int id) => SoftDeleteAsync(() => goals.GetAsync(id), goals.Remove);
    public Task<bool> RestoreGoalAsync(int id) => RestoreAsync(() => goals.GetDeletedByIdAsync(id));
    public Task<bool> PurgeGoalAsync(int id) => PurgeAsync(() => goals.GetDeletedByIdAsync(id), goals.RemovePermanently);

    public async Task<List<GoalDto>> GetDeletedGoalsAsync()
        => (await goals.GetDeletedAsync()).Select(g => g.ToDto()).ToList();

    public async Task<GoalDto?> GetDeletedGoalAsync(int id)
        => (await goals.GetDeletedByIdAsync(id))?.ToDto();
}