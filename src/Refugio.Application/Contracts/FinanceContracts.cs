using Refugio.Domain.Entities;

namespace Refugio.Application.Contracts;

public record DonationDto(
    int Id, string DonorName, decimal Amount, DateTime Date,
    DonationCategory Category, string? Notes, DateTime? DeletedAt, string? TaxId = null);

public record ExpenseTaxLineDto(int Id, decimal IvaRate, decimal TaxBase, decimal IvaAmount);

public record ExpenseDto(
    int Id, string Description, decimal Amount, DateTime Date,
    ExpenseCategory Category, string? Notes, DateTime? DeletedAt,
    List<ExpenseTaxLineDto>? TaxLines = null);

public record ExpensePhotoDto(int Id, int ExpenseId, string Url, DateTime UploadedAt);

public record GoalDto(
    int Id, string Title, string? Description, decimal TargetAmount, decimal CurrentAmount,
    DateTime? Deadline, DateTime CreatedAt, DateTime? DeletedAt, int ProgressPercent);

public record TaxLineRequest(decimal IvaRate, decimal TaxBase, decimal IvaAmount);

public record CreateDonationRequest(string DonorName, decimal Amount, DonationCategory Category, string? Notes, string? TaxId = null, DateTime? Date = null);
public record UpdateDonationRequest(int Id, string DonorName, decimal Amount, DonationCategory Category, string? Notes, string? TaxId = null, DateTime? Date = null);

public record CreateExpenseRequest(string Description, decimal Amount, ExpenseCategory Category, string? Notes, List<TaxLineRequest>? TaxLines = null, DateTime? Date = null);
public record UpdateExpenseRequest(int Id, string Description, decimal Amount, ExpenseCategory Category, string? Notes, List<TaxLineRequest>? TaxLines = null, DateTime? Date = null);

public record CreateGoalRequest(string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline);
public record UpdateGoalRequest(int Id, string Title, string? Description, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline);
