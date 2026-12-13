using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Expense-area actor messages (expenses, tax lines, receipt photos).
public sealed record GetExpenses;
public sealed record GetExpensesPaged(int Page, int PageSize);
public sealed record GetExpense(int Id);
public sealed record ExpenseIsLive(int Id);
public sealed record DeleteExpense(int Id);
public sealed record RestoreExpense(int Id);
public sealed record PurgeExpense(int Id);
public sealed record GetDeletedExpenses;
public sealed record GetDeletedExpense(int Id);
public sealed record GetExpensePhotos(int ExpenseId);
public sealed record AddExpensePhoto(int ExpenseId, string Url);
public sealed record RemoveExpensePhoto(int PhotoId);

/// <summary>Tax lines travel as the domain's <see cref="TaxLineInput"/>; null means "none sent", which the service refuses.</summary>
public sealed record RecordExpense(
    string Description, decimal Amount, ExpenseCategory Category, string? Notes,
    IReadOnlyList<TaxLineInput>? TaxLines, DateTime? Date)
{
    public static RecordExpense From(CreateExpenseRequest r) => new(
        r.Description, r.Amount, r.Category, r.Notes, ExpenseTaxLines.FromRequest(r.TaxLines), r.Date);

    public CreateExpenseRequest ToRequest() => new(
        Description, Amount, Category, Notes, ExpenseTaxLines.ToRequest(TaxLines), Date);
}

public sealed record UpdateExpense(
    int Id, string Description, decimal Amount, ExpenseCategory Category, string? Notes,
    IReadOnlyList<TaxLineInput>? TaxLines, DateTime? Date)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateExpense From(int id, UpdateExpenseRequest r) => new(
        id, r.Description, r.Amount, r.Category, r.Notes, ExpenseTaxLines.FromRequest(r.TaxLines), r.Date);

    public UpdateExpenseRequest ToRequest() => new(
        Id, Description, Amount, Category, Notes, ExpenseTaxLines.ToRequest(TaxLines), Date);
}

internal static class ExpenseTaxLines
{
    public static IReadOnlyList<TaxLineInput>? FromRequest(List<TaxLineRequest>? lines)
        => lines?.Select(l => new TaxLineInput(l.IvaRate, l.TaxBase, l.IvaAmount)).ToList();

    public static List<TaxLineRequest>? ToRequest(IReadOnlyList<TaxLineInput>? lines)
        => lines?.Select(l => new TaxLineRequest(l.IvaRate, l.TaxBase, l.IvaAmount)).ToList();
}