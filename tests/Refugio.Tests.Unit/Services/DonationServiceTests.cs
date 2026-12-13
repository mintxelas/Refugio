using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class DonationServiceTests : ServiceTestBase
{
    private Task<T> Svc<T>(Func<IDonationService, Task<T>> action) => WithServiceAsync(action);

    private Task<Donation> SeedDonation(string donor = "Alice", decimal amount = 100m,
        DonationCategory category = DonationCategory.OneTime, DateTime? date = null, DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var donation = Donation.Record(donor, amount, category, date: date);
            donation.DeletedAt = deletedAt;
            db.Donations.Add(donation);
            return donation;
        });

    [Fact]
    public async Task GetDonations_ReturnsEmpty_WhenNone()
    {
        Assert.Empty(await Svc(s => s.GetDonationsAsync()));
    }

    [Fact]
    public async Task GetDonations_ReturnsAll()
    {
        await SeedDonation("Alice");
        await SeedDonation("Bob", 50m, DonationCategory.Monthly);
        Assert.Equal(2, (await Svc(s => s.GetDonationsAsync())).Count);
    }

    [Fact]
    public async Task GetDonation_ReturnsDonation_WhenFound()
    {
        var seeded = await SeedDonation("Alice", 200m, DonationCategory.Corporate);
        var result = await Svc(s => s.GetDonationAsync(seeded.Id));
        Assert.NotNull(result);
        Assert.Equal("Alice", result.DonorName);
    }

    [Fact]
    public async Task RecordDonation_CreatesAndReturns()
    {
        var result = await Svc(s => s.RecordDonationAsync(
            new CreateDonationRequest("Corp", 500m, DonationCategory.Corporate, "annual donation")));
        Assert.Equal("Corp", result.DonorName);
        Assert.Equal(500m, result.Amount);
        Assert.Equal(DonationCategory.Corporate, result.Category);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task UpdateDonation_UpdatesFields_WhenFound()
    {
        var seeded = await SeedDonation("Old", 10m);
        var result = await Svc(s => s.UpdateDonationAsync(
            new UpdateDonationRequest(seeded.Id, "New", 999m, DonationCategory.InKind, "updated")));
        Assert.NotNull(result);
        Assert.Equal("New", result.DonorName);
        Assert.Equal(999m, result.Amount);
    }

    [Fact]
    public async Task UpdateDonation_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.UpdateDonationAsync(
            new UpdateDonationRequest(99999, "X", 1m, DonationCategory.OneTime, null))));
    }

    [Fact]
    public async Task DeleteDonation_ReturnsTrue_WhenFound()
    {
        var seeded = await SeedDonation("Del", 1m);
        Assert.True(await Svc(s => s.DeleteDonationAsync(seeded.Id)));
    }

    [Fact]
    public async Task DeleteDonation_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.DeleteDonationAsync(99999)));
    }

    [Fact]
    public async Task GetDeletedDonations_ReturnsOnlyDeleted()
    {
        await SeedDonation("Live", 10m);
        await SeedDonation("Gone", 5m, DonationCategory.Monthly, deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedDonationsAsync());
        Assert.Single(deleted);
        Assert.Equal("Gone", deleted[0].DonorName);
    }

    [Fact]
    public async Task RestoreDonation_ReturnsTrue_AndAppearsInActiveQuery()
    {
        var seeded = await SeedDonation("Revive", 99m, DonationCategory.InKind, deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.RestoreDonationAsync(seeded.Id)));
        var donation = await Svc(s => s.GetDonationAsync(seeded.Id));
        Assert.NotNull(donation);
        Assert.Null(donation.DeletedAt);
    }

    [Fact]
    public async Task RestoreDonation_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.RestoreDonationAsync(99999)));
    }

    [Fact]
    public async Task PurgeDonation_RemovesRow_OnlyWhenSoftDeleted()
    {
        var live = await SeedDonation("Live");
        var gone = await SeedDonation("Gone", deletedAt: DateTime.UtcNow);
        Assert.False(await Svc(s => s.PurgeDonationAsync(live.Id)));
        Assert.True(await Svc(s => s.PurgeDonationAsync(gone.Id)));
        Assert.Null(await ReadDirectAsync<Donation>(gone.Id));
    }

    private static readonly DateTime Past = new(2025, 4, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2025, 5, 20, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RecordDonation_KeepsTheGivenDate()
    {
        var donation = await Svc(s => s.RecordDonationAsync(new CreateDonationRequest("Dated", 10m, DonationCategory.OneTime, null, Date: Past)));
        Assert.Equal(Past, donation.Date);
    }

    [Fact]
    public async Task UpdateDonation_ChangesTheDate_WhenGiven()
    {
        var seeded = await SeedDonation(date: Past);
        var updated = await Svc(s => s.UpdateDonationAsync(new UpdateDonationRequest(seeded.Id, "A", 10m, DonationCategory.OneTime, null, Date: Later)));
        Assert.Equal(Later, updated!.Date);
    }

    [Fact]
    public async Task UpdateDonation_KeepsTheOldDate_WhenNoneGiven()
    {
        var seeded = await SeedDonation(date: Past);
        var updated = await Svc(s => s.UpdateDonationAsync(new UpdateDonationRequest(seeded.Id, "A", 10m, DonationCategory.OneTime, null)));
        Assert.Equal(Past, updated!.Date);
    }
}