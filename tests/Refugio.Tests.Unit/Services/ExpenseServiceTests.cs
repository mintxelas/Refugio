using Microsoft.EntityFrameworkCore;
using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class ExpenseServiceTests : ServiceTestBase
{
    private Task<T> Svc<T>(Func<IExpenseService, Task<T>> action) => WithServiceAsync(action);

    private Task<Expense> SeedExpense(string description = "Food", decimal amount = 100m,
        ExpenseCategory category = ExpenseCategory.Supplies, DateTime? date = null, DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var expense = Expense.Record(description, amount, category, [new TaxLineInput(0m, amount, 0m)], date: date);
            expense.DeletedAt = deletedAt;
            db.Expenses.Add(expense);
            return expense;
        });

    [Fact]
    public async Task GetExpenses_ReturnsAll()
    {
        await SeedExpense("Food", 200m);
        await SeedExpense("Vet", 500m, ExpenseCategory.Medical);
        Assert.Equal(2, (await Svc(s => s.GetExpensesAsync())).Count);
    }

    private static List<TaxLineRequest> OneTaxLine() => [new TaxLineRequest(21m, 100m, 21m)];

    [Fact]
    public async Task RecordExpense_CreatesAndReturns()
    {
        var result = await Svc(s => s.RecordExpenseAsync(
            new CreateExpenseRequest("Kennel Cleaning", 121m, ExpenseCategory.Facilities, "monthly clean", OneTaxLine())));
        Assert.Equal("Kennel Cleaning", result.Description);
        Assert.Equal(121m, result.Amount);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task RecordExpense_TaxLinesRoundTrip()
    {
        var taxLines = new List<TaxLineRequest>
        {
            new(21m, 100m, 21m),
            new(10m, 200m, 20m),
        };
        var result = await Svc(s => s.RecordExpenseAsync(
            new CreateExpenseRequest("Multi Tax", 341m, ExpenseCategory.Medical, null, taxLines)));
        Assert.NotNull(result.TaxLines);
        Assert.Equal(2, result.TaxLines.Count);
        Assert.Contains(result.TaxLines, t => t.IvaRate == 21m && t.TaxBase == 100m && t.IvaAmount == 21m);
        Assert.Contains(result.TaxLines, t => t.IvaRate == 10m && t.TaxBase == 200m && t.IvaAmount == 20m);
    }

    [Fact]
    public async Task UpdateExpense_UpdatesFields_WhenFound()
    {
        var seeded = await SeedExpense("Old", 10m, ExpenseCategory.Other);
        var result = await Svc(s => s.UpdateExpenseAsync(
            new UpdateExpenseRequest(seeded.Id, "New Desc", 121m, ExpenseCategory.Medical, null, OneTaxLine())));
        Assert.NotNull(result);
        Assert.Equal("New Desc", result.Description);
        Assert.Equal(121m, result.Amount);
    }

    // F05: tax lines are parts of the Expense aggregate; an edit that replaces them leaves no extra rows.
    [Fact]
    public async Task UpdateExpense_ReplacingTaxLines_LeavesNoExtraRows()
    {
        var seeded = await SeedExpense("Lines", 121m, ExpenseCategory.Other);
        var twoLines = new List<TaxLineRequest> { new(21m, 100m, 21m), new(10m, 50m, 5m) };

        await Svc(s => s.UpdateExpenseAsync(
            new UpdateExpenseRequest(seeded.Id, "Lines", 176m, ExpenseCategory.Other, null, twoLines)));

        var rows = await SeedAsync(db => db.Expenses.AsNoTracking().IgnoreQueryFilters()
            .Where(e => e.Id == seeded.Id).SelectMany(e => e.TaxLines).ToList());
        Assert.Equal(2, rows.Count);
    }

    // F05: soft-deleting and restoring an expense keeps its tax lines.
    [Fact]
    public async Task DeleteThenRestoreExpense_KeepsTaxLines()
    {
        var seeded = await SeedExpense("Restore me", 121m, ExpenseCategory.Other);

        Assert.True(await Svc(s => s.DeleteExpenseAsync(seeded.Id)));
        Assert.True(await Svc(s => s.RestoreExpenseAsync(seeded.Id)));

        var expense = await Svc(s => s.GetExpenseAsync(seeded.Id));
        Assert.Single(expense!.TaxLines!);
    }

    [Fact]
    public async Task UpdateExpense_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.UpdateExpenseAsync(
            new UpdateExpenseRequest(99999, "X", 1m, ExpenseCategory.Other, null, OneTaxLine()))));
    }

    [Fact]
    public async Task DeleteExpense_SoftDeletes_AndRestoreBringsBack()
    {
        var seeded = await SeedExpense("Cycle", 42m);
        Assert.True(await Svc(s => s.DeleteExpenseAsync(seeded.Id)));
        Assert.Null(await Svc(s => s.GetExpenseAsync(seeded.Id)));
        Assert.True(await Svc(s => s.RestoreExpenseAsync(seeded.Id)));
        Assert.NotNull(await Svc(s => s.GetExpenseAsync(seeded.Id)));
    }

    [Fact]
    public async Task GetDeletedExpenses_ReturnsOnlyDeleted()
    {
        await SeedExpense("Live", 10m, ExpenseCategory.Other);
        await SeedExpense("Gone", 5m, ExpenseCategory.Food, deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedExpensesAsync());
        Assert.Single(deleted);
        Assert.Equal("Gone", deleted[0].Description);
    }

    // ── Expense receipt gallery ────────────────────────────────

    [Fact]
    public async Task AddExpensePhoto_AddsRow_AndReturnsPhoto()
    {
        var expense = await SeedExpense("Receipt1", 50m);
        var photo = await Svc(s => s.AddExpensePhotoAsync(expense.Id, "/expenses/a.jpg"));
        Assert.NotNull(photo);
        Assert.Equal("/expenses/a.jpg", photo.Url);
        Assert.Single(await Svc(s => s.GetExpensePhotosAsync(expense.Id)));
    }

    [Fact]
    public async Task AddExpensePhoto_ReturnsNull_WhenExpenseMissing()
    {
        Assert.Null(await Svc(s => s.AddExpensePhotoAsync(99999, "/expenses/x.jpg")));
    }

    [Fact]
    public async Task GetExpensePhotos_ReturnsAll()
    {
        var expense = await SeedExpense("Receipt2", 50m);
        await Svc(s => s.AddExpensePhotoAsync(expense.Id, "/expenses/a.jpg"));
        await Svc(s => s.AddExpensePhotoAsync(expense.Id, "/expenses/b.jpg"));
        Assert.Equal(2, (await Svc(s => s.GetExpensePhotosAsync(expense.Id))).Count);
    }

    [Fact]
    public async Task RemoveExpensePhoto_HardDeletes_AndReturnsUrl()
    {
        var expense = await SeedExpense("Receipt3", 50m);
        var photo = await Svc(s => s.AddExpensePhotoAsync(expense.Id, "/expenses/a.jpg"));
        var deletedUrl = await Svc(s => s.RemoveExpensePhotoAsync(photo!.Id));
        Assert.Equal("/expenses/a.jpg", deletedUrl);
        Assert.Empty(await Svc(s => s.GetExpensePhotosAsync(expense.Id)));
    }

    [Fact]
    public async Task RemoveExpensePhoto_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.RemoveExpensePhotoAsync(99999)));
    }

    private static readonly DateTime Past = new(2025, 4, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2025, 5, 20, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RecordExpense_KeepsTheGivenDate()
    {
        var expense = await Svc(s => s.RecordExpenseAsync(new CreateExpenseRequest("Dated", 121m, ExpenseCategory.Medical, null, OneTaxLine(), Past)));
        Assert.Equal(Past, expense.Date);
    }

    [Fact]
    public async Task UpdateExpense_ChangesTheDate_WhenGiven()
    {
        var seeded = await SeedExpense(date: Past);
        var updated = await Svc(s => s.UpdateExpenseAsync(new UpdateExpenseRequest(seeded.Id, "E", 121m, ExpenseCategory.Medical, null, OneTaxLine(), Later)));
        Assert.Equal(Later, updated!.Date);
    }

    [Fact]
    public async Task UpdateExpense_KeepsTheOldDate_WhenNoneGiven()
    {
        var seeded = await SeedExpense(date: Past);
        var updated = await Svc(s => s.UpdateExpenseAsync(new UpdateExpenseRequest(seeded.Id, "E", 121m, ExpenseCategory.Medical, null, OneTaxLine())));
        Assert.Equal(Past, updated!.Date);
    }

    // F31: a page of expenses carries each expense's tax lines, like the single-expense read.
    [Fact]
    public async Task GetExpensesPaged_IncludesTaxLines()
    {
        await SeedExpense("With lines");

        var page = await Svc(s => s.GetExpensesPagedAsync(1, 10));

        Assert.Single(Assert.Single(page.Items).TaxLines!);
    }
}