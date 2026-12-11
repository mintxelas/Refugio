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
    public Percentage IvaPercent { get; private set; }
    public Money Base { get; private set; }
    public Money Importe { get; private set; }

    private ExpenseTaxLine() { }

    public static ExpenseTaxLine Create(int expenseId, decimal ivaPercent, decimal baseAmount, decimal importe)
    {
        if (baseAmount <= 0) throw new ArgumentException($"Base must be greater than zero, got {baseAmount}.");
        var rate = new Percentage(ivaPercent);
        var expected = new Money(baseAmount).Percent(rate);
        if (expected.Value != importe)
            throw new ArgumentException($"Importe {importe} does not match IvaPercent {ivaPercent}% × Base {baseAmount} = {expected.Value}.");
        return new ExpenseTaxLine { ExpenseId = expenseId, IvaPercent = rate, Base = new Money(baseAmount), Importe = expected };
    }
}
