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
    public decimal IvaPercent { get; private set; }
    public decimal Base { get; private set; }
    public decimal Importe { get; private set; }

    private ExpenseTaxLine() { }

    public static ExpenseTaxLine Create(int expenseId, decimal ivaPercent, decimal baseAmount, decimal importe)
    {
        if (baseAmount <= 0) throw new ArgumentException($"Base must be greater than zero, got {baseAmount}.");
        if (ivaPercent < 0) throw new ArgumentException($"IvaPercent cannot be negative, got {ivaPercent}.");
        // With Base > 0 and IVA >= 0, a matching Importe is never negative.
        // Half-up, as Spanish invoicing (AEAT) rounds; the SPA uses the same rule.
        var expected = Math.Round(ivaPercent / 100m * baseAmount, 2, MidpointRounding.AwayFromZero);
        if (expected != importe)
            throw new ArgumentException($"Importe {importe} does not match IvaPercent {ivaPercent}% × Base {baseAmount} = {expected}.");
        return new ExpenseTaxLine { ExpenseId = expenseId, IvaPercent = ivaPercent, Base = baseAmount, Importe = importe };
    }
}
