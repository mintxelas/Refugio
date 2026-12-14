using Microsoft.Extensions.DependencyInjection;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

/// <summary>
/// A hard delete applies to the entity it was asked for, not to the whole save:
/// a soft delete in the same unit of work stays a soft delete.
/// </summary>
public class HardDeleteScopeTests : ServiceTestBase
{
    [Fact]
    public async Task PurgeAndSoftDelete_InOneSave_OnlyPurgeIsPermanent()
    {
        var live = await SeedAsync(db => { var d = Donation.Record("Live", 10m, DonationCategory.OneTime); db.Donations.Add(d); return d; });
        var trashed = await SeedAsync(db =>
        {
            var d = Donation.Record("Trashed", 5m, DonationCategory.OneTime);
            d.DeletedAt = DateTime.UtcNow;
            db.Donations.Add(d);
            return d;
        });

        using (var scope = ScopeFactory.CreateScope())
        {
            var donations = scope.ServiceProvider.GetRequiredService<IDonationRepository>();
            donations.RemovePermanently((await donations.GetDeletedByIdAsync(trashed.Id))!);
            donations.Remove((await donations.GetAsync(live.Id))!);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        Assert.Null(await ReadDirectAsync<Donation>(trashed.Id));
        Assert.NotNull((await ReadDirectAsync<Donation>(live.Id))!.DeletedAt);
    }
}