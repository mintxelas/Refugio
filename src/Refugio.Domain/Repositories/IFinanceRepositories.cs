using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Domain.Repositories;

public interface IDonationRepository : ISoftDeleteRepository<Donation>
{
    Task<List<Donation>> GetAllAsync();
    Task<Page<Donation>> GetPagedAsync(int page, int pageSize);
}

public interface IExpenseRepository : ISoftDeleteRepository<Expense>
{
    Task<List<Expense>> GetAllAsync();
    Task<Page<Expense>> GetPagedAsync(int page, int pageSize);
    /// <summary>True when the expense exists and is Live (not soft-deleted). A missing parent is a 400 for its Dependents and a 404 on its own route.</summary>
    Task<bool> IsLiveAsync(int expenseId);

    // Receipt photos (Parts)
    Task<List<ExpensePhoto>> GetPhotosAsync(int expenseId);
    Task<ExpensePhoto?> GetPhotoAsync(int photoId);
    void AddPhoto(ExpensePhoto photo);
    void RemovePhotoPermanently(ExpensePhoto photo);
}

public interface IGoalRepository : ISoftDeleteRepository<Goal>
{
    /// <summary>All goals: dated deadlines first (soonest first), then undated, newest created first.</summary>
    Task<List<Goal>> GetAllAsync();
}
