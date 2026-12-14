namespace Refugio.Domain.Common;

/// <summary>
/// A non-negative monetary amount. Guards the "amount can't be negative" invariant shared by
/// donations, expenses and fundraising goals. Create one with <see cref="Of"/> (or the ctor);
/// it converts implicitly to <c>decimal</c> so entities keep storing a plain decimal column.
/// The decimal → Money direction is deliberately NOT implicit: validation must be visible
/// at the call site, not buried in an assignment.
/// </summary>
public readonly record struct Money
{
    public decimal Value { get; }

    public Money(decimal value)
    {
        if (value < 0)
            throw new InvalidInputException("Amount cannot be negative.", nameof(value));
        Value = value;
    }

    /// <summary>Explicit factory: the validated way to turn a decimal into a Money.</summary>
    public static Money Of(decimal value) => new(value);

    /// <summary>This share of the amount, rounded half-up to the cent (Spanish invoicing rule).</summary>
    public Money Percent(Percentage rate)
        => new(Math.Round(rate.Value / 100m * Value, 2, MidpointRounding.AwayFromZero));

    /// <summary>How much of <paramref name="target"/> this amount covers: a whole percent, capped at 100, 0 when there is no target.</summary>
    public int PercentOf(Money target)
        => target.Value == 0 ? 0 : (int)Math.Min(100m, Math.Round(Value / target.Value * 100m, 0, MidpointRounding.AwayFromZero));

    public static implicit operator decimal(Money money) => money.Value;
}
