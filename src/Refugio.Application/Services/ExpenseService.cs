using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>Use cases for the Expense aggregate: expenses, their tax lines and receipt photos.</summary>
public interface IExpenseService
{
    Task<List<ExpenseDto>> GetExpensesAsync();
    Task<Page<ExpenseDto>> GetExpensesPagedAsync(int page, int pageSize = 25);
    Task<ExpenseDto?> GetExpenseAsync(int id);
    Task<bool> ExpenseIsLiveAsync(int id);
    Task<ExpenseDto> RecordExpenseAsync(CreateExpenseRequest request);
    Task<ExpenseDto?> UpdateExpenseAsync(UpdateExpenseRequest request);
    Task<bool> DeleteExpenseAsync(int id);
    Task<bool> RestoreExpenseAsync(int id);
    Task<bool> PurgeExpenseAsync(int id);
    Task<List<ExpenseDto>> GetDeletedExpensesAsync();
    Task<ExpenseDto?> GetDeletedExpenseAsync(int id);
    Task<List<ExpensePhotoDto>> GetExpensePhotosAsync(int expenseId);
    Task<ExpensePhotoDto?> AddExpensePhotoAsync(int expenseId, string url);
    Task<string?> RemoveExpensePhotoAsync(int photoId);
}

public class ExpenseService(IExpenseRepository expenses, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IExpenseService
{
    public async Task<List<ExpenseDto>> GetExpensesAsync()
        => (await expenses.GetAllAsync()).Select(e => e.ToDto()).ToList();

    public async Task<Page<ExpenseDto>> GetExpensesPagedAsync(int page, int pageSize = 25)
        => (await expenses.GetPagedAsync(page, pageSize)).ToDto(e => e.ToDto());

    public Task<bool> ExpenseIsLiveAsync(int id) => expenses.IsLiveAsync(id);

    public async Task<ExpenseDto?> GetExpenseAsync(int id)
        => (await expenses.GetAsync(id))?.ToDto();

    public async Task<ExpenseDto> RecordExpenseAsync(CreateExpenseRequest request)
    {
        var expense = Expense.Record(request.Description, request.Amount, request.Category, ToTaxLines(request.TaxLines), request.Notes, request.Date);
        expenses.Add(expense);
        await UnitOfWork.SaveChangesAsync();
        return expense.ToDto();
    }

    public async Task<ExpenseDto?> UpdateExpenseAsync(UpdateExpenseRequest request)
    {
        var expense = await expenses.GetAsync(request.Id);
        if (expense is null) return null;
        expense.Update(request.Description, request.Amount, request.Category, request.Notes, ToTaxLines(request.TaxLines), request.Date);
        await UnitOfWork.SaveChangesAsync();
        return expense.ToDto();
    }

    private static IEnumerable<TaxLineInput> ToTaxLines(List<TaxLineRequest>? lines) =>
        lines?.Select(l => new TaxLineInput(l.IvaRate, l.TaxBase, l.IvaAmount))
        ?? throw new ArgumentException("Tax lines are required.");

    public Task<bool> DeleteExpenseAsync(int id) => SoftDeleteAsync(() => expenses.GetAsync(id), expenses.Remove);
    public Task<bool> RestoreExpenseAsync(int id) => RestoreAsync(() => expenses.GetDeletedByIdAsync(id));
    public Task<bool> PurgeExpenseAsync(int id) => PurgeAsync(() => expenses.GetDeletedByIdAsync(id), expenses.RemovePermanently);

    public async Task<List<ExpenseDto>> GetDeletedExpensesAsync()
        => (await expenses.GetDeletedAsync()).Select(e => e.ToDto()).ToList();

    public async Task<ExpenseDto?> GetDeletedExpenseAsync(int id)
        => (await expenses.GetDeletedByIdAsync(id))?.ToDto();

    public async Task<List<ExpensePhotoDto>> GetExpensePhotosAsync(int expenseId)
        => (await expenses.GetPhotosAsync(expenseId)).Select(p => p.ToDto()).ToList();

    public async Task<ExpensePhotoDto?> AddExpensePhotoAsync(int expenseId, string url)
    {
        if (!await expenses.IsLiveAsync(expenseId)) return null;
        var photo = ExpensePhoto.Create(expenseId, url);
        expenses.AddPhoto(photo);
        await UnitOfWork.SaveChangesAsync();
        return photo.ToDto();
    }

    /// <summary>Hard-deletes the receipt row; returns its URL so the caller can remove the file.</summary>
    public async Task<string?> RemoveExpensePhotoAsync(int photoId)
    {
        var photo = await expenses.GetPhotoAsync(photoId);
        if (photo is null) return null;
        var url = photo.Url;
        expenses.RemovePhotoPermanently(photo);
        await UnitOfWork.SaveChangesAsync();
        return url;
    }
}