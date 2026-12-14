namespace Refugio.Actors.Messages;

// Expense-area actor messages (expenses, receipt photos). Record/Update are application commands.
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