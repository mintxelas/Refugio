using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Shelter-event-area actor messages.
public sealed record GetShelterEvents(DateTime? From, DateTime? To);
public sealed record GetShelterEvent(int Id);
public sealed record DeleteShelterEvent(int Id);

public sealed record ScheduleShelterEvent(
    string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers)
{
    public static ScheduleShelterEvent From(CreateShelterEventRequest r) => new(
        r.Title, r.StartDateTime, r.EndDateTime, r.Location, r.Description, r.EventType, r.AssignedVolunteers);

    public CreateShelterEventRequest ToRequest() => new(
        Title, StartDateTime, EndDateTime, Location, Description, EventType, AssignedVolunteers);
}

public sealed record UpdateShelterEvent(
    int Id, string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateShelterEvent From(int id, UpdateShelterEventRequest r) => new(
        id, r.Title, r.StartDateTime, r.EndDateTime, r.Location, r.Description, r.EventType, r.AssignedVolunteers);

    public UpdateShelterEventRequest ToRequest() => new(
        Id, Title, StartDateTime, EndDateTime, Location, Description, EventType, AssignedVolunteers);
}