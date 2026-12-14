using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>ShelterEvent aggregate → DTO.</summary>
public static class EventMapping
{
    public static ShelterEventDto ToDto(this ShelterEvent ev) => new(
        ev.Id, ev.Title, ev.StartDateTime, ev.EndDateTime,
        ev.Location, ev.Description, ev.EventType, ev.AssignedVolunteers);
}