using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>Aggregate root for a fundraising goal.</summary>
public class Goal : SoftDeletableEntity, IAggregateRoot
{
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
    public decimal TargetAmount { get; private set; }
    public decimal CurrentAmount { get; private set; }
    public DateTime? Deadline { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    /// <summary>Whole percent of the target raised so far, capped at 100.</summary>
    public int ProgressPercent => new Money(CurrentAmount).PercentOf(Money.Of(TargetAmount));

    private Goal() { }

    public static Goal Create(
        string title, string? description, decimal targetAmount, decimal currentAmount,
        DateTime? deadline = null, DateTime? createdAt = null)
    {
        var goal = new Goal { CreatedAt = createdAt ?? DateTime.UtcNow };
        goal.Update(title, description, targetAmount, currentAmount, deadline);
        return goal;
    }

    /// <summary>A goal runs from the day it was created; its deadline may fall on that day, not before.</summary>
    public void Update(string title, string? description, decimal targetAmount, decimal currentAmount, DateTime? deadline)
    {
        DateOrder.Ensure(CreatedAt.Date, deadline, "Goal");
        Title = title;
        Description = description;
        TargetAmount = new Money(targetAmount);
        CurrentAmount = new Money(currentAmount);
        Deadline = deadline;
    }
}
