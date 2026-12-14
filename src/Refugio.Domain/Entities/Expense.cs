using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for a shelter expense, its receipt photos and its tax lines (Value Objects). The amount is the invoice total:
/// the sum of TaxBase + IvaAmount over its tax lines.
/// </summary>
public class Expense : SoftDeletableEntity, IAggregateRoot
{
    /// <summary>An invoice carries between one and five IVA lines (Spanish invoicing rule).</summary>
    public const int MinTaxLines = 1;
    public const int MaxTaxLines = 5;

    public string Description { get; private set; } = "";
    public decimal Amount { get; private set; }
    public DateTime Date { get; private set; } = DateTime.UtcNow;
    public ExpenseCategory Category { get; private set; } = ExpenseCategory.Other;
    public string? Notes { get; private set; }

    public ICollection<ExpensePhoto> Photos { get; } = [];
    public ICollection<ExpenseTaxLine> TaxLines { get; private set; } = [];

    private Expense() { }

    public static Expense Record(
        string description, decimal amount, ExpenseCategory category,
        IEnumerable<TaxLineInput> taxLines,
        string? notes = null, DateTime? date = null)
    {
        var expense = new Expense
        {
            Description = description,
            Amount = new Money(amount),
            Category = category,
            Notes = notes,
            Date = date ?? DateTime.UtcNow
        };
        expense.SetTaxLines(taxLines);
        return expense;
    }

    public void Update(string description, decimal amount, ExpenseCategory category, string? notes,
        IEnumerable<TaxLineInput> taxLines, DateTime? date = null)
    {
        if (date is not null) Date = date.Value;
        Description = description;
        Amount = new Money(amount);
        Category = category;
        Notes = notes;
        SetTaxLines(taxLines);
    }

    /// <summary>Replaces the tax lines as a whole and re-checks the amount invariant.</summary>
    private void SetTaxLines(IEnumerable<TaxLineInput> lines)
    {
        var list = lines.ToList();
        if (list.Count is < MinTaxLines or > MaxTaxLines)
            throw new InvalidInputException($"An expense must have between {MinTaxLines} and {MaxTaxLines} tax lines.");
        var built = list.Select(l => ExpenseTaxLine.Create(l.IvaRate, l.TaxBase, l.IvaAmount)).ToList();
        var total = built.Sum(l => l.TaxBase.Value + l.IvaAmount.Value);
        if (total != Amount)
            throw new InvalidInputException($"The amount {Amount} must equal the sum of TaxBase + IvaAmount over the tax lines = {total}.");
        TaxLines.Clear();
        foreach (var line in built) TaxLines.Add(line);
    }
}

/// <summary>One tax line as supplied by a caller: the three values an <see cref="ExpenseTaxLine"/> is built from.</summary>
public sealed record TaxLineInput(decimal IvaRate, decimal TaxBase, decimal IvaAmount);

public enum ExpenseCategory { Medical, Food, Facilities, Supplies, Transport, Other }