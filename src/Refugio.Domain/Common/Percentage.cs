namespace Refugio.Domain.Common;

/// <summary>
/// A rate between 0 and 100 percent, such as an IVA rate. Create one with <see cref="Of"/> (or
/// the ctor); it converts implicitly to <c>decimal</c> so the column stays a plain decimal.
/// The decimal → Percentage direction is deliberately NOT implicit: validation must be visible
/// at the call site, not buried in an assignment.
/// </summary>
public readonly record struct Percentage
{
    public decimal Value { get; }

    public Percentage(decimal value)
    {
        if (value is < 0 or > 100)
            throw new InvalidInputException($"A percentage must be between 0 and 100, got {value}.", nameof(value));
        Value = value;
    }

    /// <summary>Explicit factory: the validated way to turn a decimal into a Percentage.</summary>
    public static Percentage Of(decimal value) => new(value);

    public static implicit operator decimal(Percentage percentage) => percentage.Value;
}
