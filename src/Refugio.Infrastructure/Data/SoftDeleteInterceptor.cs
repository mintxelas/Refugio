using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Refugio.Domain.Common;

namespace Refugio.Infrastructure.Data;

/// <summary>
/// Turns a hard <c>Remove()</c> of any <see cref="ISoftDeletable"/> entity into a
/// soft delete (sets <see cref="ISoftDeletable.DeletedAt"/>). Parts that are not soft-deletable
/// are kept when their owner is soft-deleted. This makes soft delete
/// the default policy at the persistence layer, so callers express intent with
/// <c>db.X.Remove(e)</c> and never set the timestamp by hand.
/// </summary>
public sealed class SoftDeleteInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Apply(DbContext? context)
    {
        if (context is not ShelterDbContext db) return;
        var softDeleted = new HashSet<object>();
        foreach (var entry in db.ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State != EntityState.Deleted || IsHardDelete(db, entry)) continue;
            entry.State = EntityState.Modified;
            entry.Entity.DeletedAt = DateTime.UtcNow;
            softDeleted.Add(entry.Entity);
        }
        db.ClearHardDeletes();
        KeepPartsOfSoftDeletedOwners(db, softDeleted);
    }

    /// <summary>Asked for by HardDelete, or cascaded from an owner that was (a purged dog's records).</summary>
    private static bool IsHardDelete(ShelterDbContext db, EntityEntry entry)
        => db.IsMarkedForHardDelete(entry.Entity)
           || entry.References.Any(r => r.CurrentValue is not null && db.IsMarkedForHardDelete(r.CurrentValue));

    /// <summary>
    /// Removing an owner cascades to its tracked parts. A part that is not soft-deletable
    /// (an expense's tax lines) must survive when its owner is only soft-deleted.
    /// </summary>
    private static void KeepPartsOfSoftDeletedOwners(DbContext context, HashSet<object> softDeleted)
    {
        var cascaded = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Deleted && e.Entity is not ISoftDeletable)
            .Where(e => e.References.Any(r => r.CurrentValue is not null && softDeleted.Contains(r.CurrentValue)))
            .ToList();
        foreach (var entry in cascaded) entry.State = EntityState.Unchanged;
        KeepOwnedValuesOfSoftDeletedOwners(context, softDeleted);
    }

    /// <summary>
    /// Owned Value Objects (an expense's tax lines) have no back reference to their owner, so they
    /// are found through the owner's collections.
    /// </summary>
    private static void KeepOwnedValuesOfSoftDeletedOwners(DbContext context, HashSet<object> softDeleted)
    {
        foreach (var owner in softDeleted)
            foreach (var collection in context.Entry(owner).Collections)
                foreach (var item in collection.CurrentValue?.Cast<object>() ?? [])
                {
                    var entry = context.Entry(item);
                    if (entry.Metadata.IsOwned() && entry.State == EntityState.Deleted) entry.State = EntityState.Unchanged;
                }
    }
}
