using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Part of the Expense aggregate (design decision D5): not soft-deletable. It lives and dies
/// with its expense, and replaced lines are deleted for real.
/// </summary>
public class ExpenseTaxLine
{
    public int Id { get; private set; }
    public int ExpenseId { get; private set; }
    public Expense? Expense { get; private set; }
    public Percentage IvaRate { get; private set; }
    public Money TaxBase { get; private set; }
    public Money IvaAmount { get; private set; }

    private ExpenseTaxLine() { }

    public static ExpenseTaxLine Create(int expenseId, decimal ivaRate, decimal taxBase, decimal ivaAmount)
    {
        if (taxBase <= 0) throw new ArgumentException($"Tax base must be greater than zero, got {taxBase}.");
        var rate = new Percentage(ivaRate);
        var expected = new Money(taxBase).Percent(rate);
        if (expected.Value != ivaAmount)
            throw new ArgumentException($"IvaAmount {ivaAmount} does not match IvaRate {ivaRate}% × TaxBase {taxBase} = {expected.Value}.");
        return new ExpenseTaxLine { ExpenseId = expenseId, IvaRate = rate, TaxBase = new Money(taxBase), IvaAmount = expected };
    }
}
