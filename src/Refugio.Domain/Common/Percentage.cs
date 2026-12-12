namespace Refugio.Domain.Common;

/// <summary>
/// A rate between 0 and 100 percent, such as an IVA rate. Converts implicitly to and from
/// <c>decimal</c> so the column stays a plain decimal; this only centralizes the validation.
/// </summary>
public readonly record struct Percentage
{
    public decimal Value { get; }

    public Percentage(decimal value)
    {
        if (value is < 0 or > 100)
            throw new ArgumentException($"A percentage must be between 0 and 100, got {value}.", nameof(value));
        Value = value;
    }

    public static implicit operator decimal(Percentage percentage) => percentage.Value;
    public static implicit operator Percentage(decimal value) => new(value);
}
