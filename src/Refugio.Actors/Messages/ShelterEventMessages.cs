namespace Refugio.Actors.Messages;

// Shelter-event-area actor messages. Schedule/Update reuse the request records.
public sealed record GetShelterEvents(DateTime? From, DateTime? To);
public sealed record GetShelterEvent(int Id);
public sealed record DeleteShelterEvent(int Id);
