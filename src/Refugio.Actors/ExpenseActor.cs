using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes expense operations (expenses, tax lines, receipt photos) to IExpenseService.</summary>
public sealed class ExpenseActor : ShelterActorBase<IExpenseService>
{
    public ExpenseActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetExpenses>(async (s, _) => await s.GetExpensesAsync());
        Query<GetExpensesPaged>(async (s, m) => await s.GetExpensesPagedAsync(m.Page, m.PageSize));
        Query<GetExpense>(async (s, m) => await s.GetExpenseAsync(m.Id));
        Query<ExpenseIsLive>(async (s, m) => await s.ExpenseIsLiveAsync(m.Id));
        Query<GetDeletedExpenses>(async (s, _) => await s.GetDeletedExpensesAsync());
        Query<GetDeletedExpense>(async (s, m) => await s.GetDeletedExpenseAsync(m.Id));
        Command<RecordExpense>(async (s, m) => await s.RecordExpenseAsync(m));
        Command<UpdateExpense>(async (s, m) => await s.UpdateExpenseAsync(m));
        Command<DeleteExpense>(async (s, m) => await s.DeleteExpenseAsync(m.Id));
        Command<RestoreExpense>(async (s, m) => await s.RestoreExpenseAsync(m.Id));
        Command<PurgeExpense>(async (s, m) => await s.PurgeExpenseAsync(m.Id));
        Query<GetExpensePhotos>(async (s, m) => await s.GetExpensePhotosAsync(m.ExpenseId));
        Command<AddExpensePhoto>(async (s, m) => await s.AddExpensePhotoAsync(m.ExpenseId, m.Url));
        Command<RemoveExpensePhoto>(async (s, m) => await s.RemoveExpensePhotoAsync(m.PhotoId));
    }
}