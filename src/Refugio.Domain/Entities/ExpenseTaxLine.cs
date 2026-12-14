using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Value Object owned by the Expense: one IVA rate of an invoice. It has no identity; two lines
/// with the same values are equal, and an edit replaces the lines as a whole.
/// </summary>
public sealed record ExpenseTaxLine
{
    public Percentage IvaRate { get; private init; }
    public Money TaxBase { get; private init; }
    public Money IvaAmount { get; private init; }

    private ExpenseTaxLine() { }

    public static ExpenseTaxLine Create(decimal ivaRate, decimal taxBase, decimal ivaAmount)
    {
        if (taxBase <= 0) throw new InvalidInputException($"Tax base must be greater than zero, got {taxBase}.");
        var rate = new Percentage(ivaRate);
        var expected = new Money(taxBase).Percent(rate);
        if (expected.Value != ivaAmount)
            throw new InvalidInputException($"IvaAmount {ivaAmount} does not match IvaRate {ivaRate}% × TaxBase {taxBase} = {expected.Value}.");
        return new ExpenseTaxLine { IvaRate = rate, TaxBase = new Money(taxBase), IvaAmount = expected };
    }
}
