using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for a shelter expense, its receipt photos and its tax lines (Value Objects). The amount is the invoice total:
/// the sum of TaxBase + IvaAmount over its tax lines.
/// </summary>
public class Expense : SoftDeletableEntity, IAggregateRoot
{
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
        IEnumerable<(decimal IvaRate, decimal TaxBase, decimal IvaAmount)> taxLines,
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
        IEnumerable<(decimal IvaRate, decimal TaxBase, decimal IvaAmount)> taxLines, DateTime? date = null)
    {
        if (date is not null) Date = date.Value;
        Description = description;
        Amount = new Money(amount);
        Category = category;
        Notes = notes;
        SetTaxLines(taxLines);
    }

    public void SetTaxLines(IEnumerable<(decimal IvaRate, decimal TaxBase, decimal IvaAmount)> lines)
    {
        var list = lines.ToList();
        if (list.Count < 1 || list.Count > 5)
            throw new ArgumentException("An expense must have between 1 and 5 tax lines.");
        var built = list.Select(l => ExpenseTaxLine.Create(l.IvaRate, l.TaxBase, l.IvaAmount)).ToList();
        var total = built.Sum(l => l.TaxBase.Value + l.IvaAmount.Value);
        if (total != Amount)
            throw new ArgumentException($"The amount {Amount} must equal the sum of TaxBase + IvaAmount over the tax lines = {total}.");
        TaxLines.Clear();
        foreach (var line in built) TaxLines.Add(line);
    }
}

public enum ExpenseCategory { Medical, Food, Facilities, Supplies, Transport, Other }
