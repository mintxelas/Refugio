using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Commands;

public sealed record RecordDonation(
    string DonorName, decimal Amount, DonationCategory Category, string? Notes,
    string? TaxId = null, DateTime? Date = null)
{
    public static RecordDonation From(CreateDonationRequest r) => new(r.DonorName, r.Amount, r.Category, r.Notes, r.TaxId, r.Date);
}

public sealed record UpdateDonation(
    int Id, string DonorName, decimal Amount, DonationCategory Category, string? Notes,
    string? TaxId = null, DateTime? Date = null)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateDonation From(int id, UpdateDonationRequest r) => new(id, r.DonorName, r.Amount, r.Category, r.Notes, r.TaxId, r.Date);
}

/// <summary>Tax lines travel as the domain's TaxLineInput; null means "none sent", which the service refuses.</summary>
public sealed record RecordExpense(
    string Description, decimal Amount, ExpenseCategory Category, string? Notes,
    IReadOnlyList<TaxLineInput>? TaxLines = null, DateTime? Date = null)
{
    public static RecordExpense From(CreateExpenseRequest r) => new(
        r.Description, r.Amount, r.Category, r.Notes, TaxLineMapping.From(r.TaxLines), r.Date);
}

public sealed record UpdateExpense(
    int Id, string Description, decimal Amount, ExpenseCategory Category, string? Notes,
    IReadOnlyList<TaxLineInput>? TaxLines = null, DateTime? Date = null)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateExpense From(int id, UpdateExpenseRequest r) => new(
        id, r.Description, r.Amount, r.Category, r.Notes, TaxLineMapping.From(r.TaxLines), r.Date);
}

internal static class TaxLineMapping
{
    public static IReadOnlyList<TaxLineInput>? From(List<TaxLineRequest>? lines)
        => lines?.Select(l => new TaxLineInput(l.IvaRate, l.TaxBase, l.IvaAmount)).ToList();
}

public sealed record CreateGoal(string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline)
{
    public static CreateGoal From(CreateGoalRequest r) => new(r.Title, r.Description, r.TargetAmount, r.CurrentAmount, r.Deadline);
}

public sealed record UpdateGoal(int Id, string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateGoal From(int id, UpdateGoalRequest r) => new(id, r.Title, r.Description, r.TargetAmount, r.CurrentAmount, r.Deadline);
}