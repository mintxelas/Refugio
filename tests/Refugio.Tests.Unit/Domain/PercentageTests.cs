using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Tests.Domain;

public class PercentageTests
{
    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Ctor_RejectsRatesOutsideZeroToHundred(decimal rate) =>
        Assert.Throws<InvalidInputException>(() => new Percentage(rate));

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    [InlineData(100)]
    public void Ctor_AcceptsRatesInRange(decimal rate) =>
        Assert.Equal(rate, new Percentage(rate).Value);

    [Fact]
    public void Of_CreatesFromDecimal_AndConvertsBackImplicitly()
    {
        Percentage rate = Percentage.Of(10m);
        decimal value = rate;
        Assert.Equal(10m, value);
    }
}

public class MoneyProgressTests
{
    [Theory]
    [InlineData(50, 200, 25)]
    [InlineData(1, 3, 33)]
    [InlineData(5, 8, 63)]
    [InlineData(300, 200, 100)]
    [InlineData(0, 200, 0)]
    [InlineData(1, 0, 0)]
    public void PercentOf_IsTheRoundedShareCappedAtOneHundred(decimal raised, decimal target, int expected) =>
        Assert.Equal(expected, new Money(raised).PercentOf(new Money(target)));

    [Fact]
    public void Goal_ProgressPercent_ComesFromItsAmounts()
    {
        var goal = Goal.Create("Roof", null, targetAmount: 800m, currentAmount: 200m);
        Assert.Equal(25, goal.ProgressPercent);
    }
}
