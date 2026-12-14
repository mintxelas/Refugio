using Refugio.Domain.Common;

namespace Refugio.Tests.Domain;

public class MoneyTests
{
    [Fact]
    public void Ctor_RejectsNegativeValues() =>
        Assert.Throws<InvalidInputException>(() => new Money(-0.01m));

    [Theory]
    [InlineData(0)]
    [InlineData(0.01)]
    [InlineData(1000)]
    public void Ctor_AcceptsZeroAndPositiveValues(decimal value) =>
        Assert.Equal(value, new Money(value).Value);

    // Half-up, as Spanish invoicing (AEAT) rounds; the SPA uses the same rule.
    [Theory]
    [InlineData(21, 0.50, 0.11)]
    [InlineData(10, 0.35, 0.04)]
    [InlineData(10, 0.25, 0.03)]
    [InlineData(21, 100, 21)]
    [InlineData(0, 100, 0)]
    public void Percent_RoundsHalfUpToTheCent(decimal rate, decimal amount, decimal expected) =>
        Assert.Equal(expected, new Money(amount).Percent(Percentage.Of(rate)).Value);

    [Fact]
    public void Percent_RejectsANegativeRate() =>
        Assert.Throws<InvalidInputException>(() => new Money(100m).Percent(Percentage.Of(-1m)));

    [Fact]
    public void Of_CreatesFromDecimal_AndConvertsBackImplicitly()
    {
        Money money = Money.Of(42.5m);
        decimal value = money;
        Assert.Equal(42.5m, value);
    }
}
