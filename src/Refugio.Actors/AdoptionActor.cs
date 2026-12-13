using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>
/// Routes adoption-pipeline operations to IAdoptionService. Status changes stay inside
/// the service/aggregate: AdoptionStatusChanged is raised and dispatched after save.
/// </summary>
public sealed class AdoptionActor : ShelterActorBase<IAdoptionService>
{
    public AdoptionActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetAdoptions>(async (s, m) => await s.GetAdoptionsAsync(m.Status));
        Query<GetAdoptionsPaged>(async (s, m) => await s.GetAdoptionsPagedAsync(m.Status, m.Page, m.PageSize));
        Query<GetAdoption>(async (s, m) => await s.GetAdoptionAsync(m.Id));
        Query<GetDeletedAdoptions>(async (s, _) => await s.GetDeletedAsync());
        Query<GetDeletedAdoption>(async (s, m) => await s.GetDeletedByIdAsync(m.Id));
        Command<SubmitAdoption>(async (s, m) => await s.SubmitAsync(m.ToRequest()));
        Command<UpdateAdoption>(async (s, m) => await s.UpdateAsync(m.ToRequest()));
        Command<ChangeAdoptionStatus>(async (s, m) => await s.ChangeStatusAsync(m.ToRequest()));
        Command<AdvanceAdoption>(async (s, m) => await s.AdvanceAsync(m.Id));
        Command<DeleteAdoption>(async (s, m) => await s.DeleteAsync(m.Id));
        Command<RestoreAdoption>(async (s, m) => await s.RestoreAsync(m.Id));
        Command<PurgeAdoption>(async (s, m) => await s.PurgeAsync(m.Id));
    }
}
