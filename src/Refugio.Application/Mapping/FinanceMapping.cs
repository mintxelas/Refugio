using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>Finance aggregates (donation, expense with its tax lines and photo, goal) → DTO.</summary>
public static class FinanceMapping
{
    public static DonationDto ToDto(this Donation donation) => new(
        donation.Id, donation.DonorName, donation.Amount, donation.Date,
        donation.Category, donation.Notes, donation.DeletedAt, donation.TaxId);

    public static ExpenseTaxLineDto ToDto(this ExpenseTaxLine line)
        => new(line.IvaRate, line.TaxBase, line.IvaAmount);

    public static ExpenseDto ToDto(this Expense expense) => new(
        expense.Id, expense.Description, expense.Amount, expense.Date,
        expense.Category, expense.Notes, expense.DeletedAt,
        expense.TaxLines.Select(t => t.ToDto()).ToList());

    public static ExpensePhotoDto ToDto(this ExpensePhoto photo)
        => new(photo.Id, photo.ExpenseId, photo.Url, photo.UploadedAt);

    public static GoalDto ToDto(this Goal goal) => new(
        goal.Id, goal.Title, goal.Description, goal.TargetAmount, goal.CurrentAmount,
        goal.Deadline, goal.CreatedAt, goal.DeletedAt, goal.ProgressPercent);
}