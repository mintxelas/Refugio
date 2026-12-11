using Refugio.Domain.Common;

namespace Refugio.Domain.Repositories;

/// <summary>
/// Base contract for aggregate-root repositories. Repositories never save — call
/// <see cref="IUnitOfWork.SaveChangesAsync"/> to commit (which also dispatches domain events).
/// <see cref="Remove"/> deletes the row on save; for a <see cref="SoftDeletableEntity"/> the
/// SoftDeleteInterceptor turns that into a soft delete (see <see cref="ISoftDeleteRepository{T}"/>).
/// </summary>
public interface IRepository<T> where T : Entity, IAggregateRoot
{
    Task<T?> GetAsync(int id);
    void Add(T entity);
    void Remove(T entity);
}

/// <summary>
/// Repository of a recoverable aggregate: <c>Remove</c> soft-deletes, the deleted rows can be listed,
/// and <see cref="RemovePermanently"/> hard-deletes a soft-deleted row.
/// </summary>
public interface ISoftDeleteRepository<T> : IRepository<T> where T : SoftDeletableEntity, IAggregateRoot
{
    void RemovePermanently(T entity);
    Task<List<T>> GetDeletedAsync();
    Task<T?> GetDeletedByIdAsync(int id);
}
