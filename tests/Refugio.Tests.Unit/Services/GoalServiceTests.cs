using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class GoalServiceTests : ServiceTestBase
{
    private Task<T> Svc<T>(Func<IGoalService, Task<T>> action) => WithServiceAsync(action);

    private Task<Goal> SeedGoal(string title = "Goal", decimal target = 100m, decimal current = 0m,
        DateTime? deadline = null, DateTime? createdAt = null, DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var goal = Goal.Create(title, null, target, current, deadline, createdAt);
            goal.DeletedAt = deletedAt;
            db.Goals.Add(goal);
            return goal;
        });

    [Fact]
    public async Task GetGoals_ReturnsEmpty_WhenNone()
    {
        Assert.Empty(await Svc(s => s.GetGoalsAsync()));
    }

    [Fact]
    public async Task GetGoals_OrdersDeadlineFirstThenCreatedDesc()
    {
        await SeedGoal("NoDeadline", createdAt: DateTime.UtcNow.AddDays(-1));
        await SeedGoal("HasDeadline", deadline: DateTime.UtcNow.AddMonths(3));
        var result = await Svc(s => s.GetGoalsAsync());
        Assert.Equal("HasDeadline", result[0].Title);
        Assert.Equal("NoDeadline", result[1].Title);
    }

    [Fact]
    public async Task GetGoal_ReturnsGoal_WhenFound()
    {
        var seeded = await SeedGoal("Rescue Van", 45000m, 15000m);
        var result = await Svc(s => s.GetGoalAsync(seeded.Id));
        Assert.NotNull(result);
        Assert.Equal("Rescue Van", result.Title);
        Assert.Equal(45000m, result.TargetAmount);
        Assert.Equal(15000m, result.CurrentAmount);
    }

    [Fact]
    public async Task GetGoal_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.GetGoalAsync(99999)));
    }

    [Fact]
    public async Task CreateGoal_CreatesAndReturns()
    {
        var deadline = new DateTime(2026, 12, 31);
        var result = await Svc(s => s.CreateGoalAsync(
            new CreateGoal("Emergency Fund", "Reserve for surgeries", 20000m, 5000m, deadline)));
        Assert.Equal("Emergency Fund", result.Title);
        Assert.Equal(20000m, result.TargetAmount);
        Assert.Equal(5000m, result.CurrentAmount);
        Assert.Equal(deadline, result.Deadline);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task UpdateGoal_UpdatesAllFields_AndCanClearDeadline()
    {
        var seeded = await SeedGoal("Old Title", 1000m, deadline: DateTime.UtcNow.AddMonths(1));
        var result = await Svc(s => s.UpdateGoalAsync(
            new UpdateGoal(seeded.Id, "New Title", "New desc", 9999m, 500m, null)));
        Assert.NotNull(result);
        Assert.Equal("New Title", result.Title);
        Assert.Equal(9999m, result.TargetAmount);
        Assert.Null(result.Deadline);
    }

    [Fact]
    public async Task UpdateGoal_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.UpdateGoalAsync(new UpdateGoal(99999, "X", null, 1m, 0m, null))));
    }

    [Fact]
    public async Task DeleteGoal_SoftDeletes_HiddenFromGetAll_AndSetsDeletedAt()
    {
        var seeded = await SeedGoal("SoftDel");
        Assert.True(await Svc(s => s.DeleteGoalAsync(seeded.Id)));
        Assert.Empty(await Svc(s => s.GetGoalsAsync()));
        var direct = await ReadDirectAsync<Goal>(seeded.Id);
        Assert.NotNull(direct!.DeletedAt);
    }

    [Fact]
    public async Task RestoreGoal_BringsBack_AndLeavesDeletedListEmpty()
    {
        var seeded = await SeedGoal("BackFromDead", 750m, deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.RestoreGoalAsync(seeded.Id)));
        Assert.Empty(await Svc(s => s.GetDeletedGoalsAsync()));
        Assert.NotNull(await Svc(s => s.GetGoalAsync(seeded.Id)));
    }

    [Fact]
    public async Task RestoreGoal_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.RestoreGoalAsync(99999)));
    }
}