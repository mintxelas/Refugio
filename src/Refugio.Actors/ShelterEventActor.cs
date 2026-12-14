using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes calendar/event operations to IShelterEventService.</summary>
public sealed class ShelterEventActor : ShelterActorBase<IShelterEventService>
{
    public ShelterEventActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetShelterEvents>(async (s, m) => await s.GetShelterEventsAsync(m.From, m.To));
        Query<GetShelterEvent>(async (s, m) => await s.GetShelterEventAsync(m.Id));
        Command<ScheduleShelterEvent>(async (s, m) => await s.ScheduleAsync(m));
        Command<UpdateShelterEvent>(async (s, m) => await s.UpdateAsync(m));
        Command<DeleteShelterEvent>(async (s, m) => await s.DeleteAsync(m.Id));
    }
}
