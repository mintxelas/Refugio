using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes donation operations to IDonationService.</summary>
public sealed class DonationActor : ShelterActorBase<IDonationService>
{
    public DonationActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetDonations>(async (s, _) => await s.GetDonationsAsync());
        Query<GetDonationsPaged>(async (s, m) => await s.GetDonationsPagedAsync(m.Page, m.PageSize));
        Query<GetDonation>(async (s, m) => await s.GetDonationAsync(m.Id));
        Query<GetDeletedDonations>(async (s, _) => await s.GetDeletedDonationsAsync());
        Query<GetDeletedDonation>(async (s, m) => await s.GetDeletedDonationAsync(m.Id));
        Command<RecordDonation>(async (s, m) => await s.RecordDonationAsync(m));
        Command<UpdateDonation>(async (s, m) => await s.UpdateDonationAsync(m));
        Command<DeleteDonation>(async (s, m) => await s.DeleteDonationAsync(m.Id));
        Command<RestoreDonation>(async (s, m) => await s.RestoreDonationAsync(m.Id));
        Command<PurgeDonation>(async (s, m) => await s.PurgeDonationAsync(m.Id));
    }
}