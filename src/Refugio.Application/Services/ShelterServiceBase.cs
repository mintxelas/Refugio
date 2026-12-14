using Refugio.Domain.Common;

namespace Refugio.Application.Services;

/// <summary>
/// Shared command shapes for soft delete, restore and purge. Restore and purge only
/// accept entities that are currently soft-deleted (the loader must come from a
/// GetDeleted* repository method).
/// </summary>
public abstract class ShelterServiceBase(IUnitOfWork unitOfWork)
{
    protected IUnitOfWork UnitOfWork => unitOfWork;

    /// <summary>
    /// Deletes the loaded entity for good: it has no deleted state to restore from.
    /// Named HardDelete to contrast with <see cref="SoftDeleteAsync"/>, which the
    /// services expose as their plain "Delete".
    /// </summary>
    protected async Task<bool> HardDeleteAsync<T>(Func<Task<T?>> load, Action<T> remove) where T : Entity
    {
        var entity = await load();
        if (entity is null) return false;
        remove(entity);
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Soft-deletes the loaded entity. <paramref name="ensure"/> runs after the load, so a missing
    /// id answers "not found" first, and throws <see cref="DomainRuleViolation"/> to refuse.
    /// </summary>
    protected async Task<bool> SoftDeleteAsync<T>(Func<Task<T?>> load, Action<T> remove, Func<T, Task>? ensure = null) where T : SoftDeletableEntity
    {
        var entity = await load();
        if (entity is null) return false;
        if (ensure is not null) await ensure(entity);
        remove(entity);
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>Restores the loaded entity. <paramref name="ensure"/> may refuse, like in <see cref="SoftDeleteAsync{T}"/>.</summary>
    protected async Task<bool> RestoreAsync<T>(Func<Task<T?>> loadDeleted, Func<T, Task>? ensure = null) where T : SoftDeletableEntity
    {
        var entity = await loadDeleted();
        if (entity is null) return false;
        if (ensure is not null) await ensure(entity);
        entity.Restore();
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>A guard for <c>ensure</c>: refuses with a <see cref="DomainRuleViolation"/> unless the condition holds.</summary>
    protected static async Task EnsureAsync(Func<Task<bool>> holds, string refusal)
    {
        if (!await holds()) throw new DomainRuleViolation(refusal);
    }

    /// <summary>
    /// Permanently removes the loaded (soft-deleted) entity: no trash, no restore. The loader
    /// must come from a GetDeleted* repository method, like in <see cref="RestoreAsync{T}"/>.
    /// </summary>
    protected async Task<bool> PurgeAsync<T>(Func<Task<T?>> loadDeleted, Action<T> removePermanently) where T : SoftDeletableEntity
    {
        var entity = await loadDeleted();
        if (entity is null) return false;
        removePermanently(entity);
        await unitOfWork.SaveChangesAsync();
        return true;
    }
}
