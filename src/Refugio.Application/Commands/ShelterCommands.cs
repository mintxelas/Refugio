using Refugio.Application.Contracts;

namespace Refugio.Application.Commands;

public sealed record ScheduleShelterEvent(
    string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers)
{
    public static ScheduleShelterEvent From(CreateShelterEventRequest r) => new(
        r.Title, r.StartDateTime, r.EndDateTime, r.Location, r.Description, r.EventType, r.AssignedVolunteers);
}

public sealed record UpdateShelterEvent(
    int Id, string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateShelterEvent From(int id, UpdateShelterEventRequest r) => new(
        id, r.Title, r.StartDateTime, r.EndDateTime, r.Location, r.Description, r.EventType, r.AssignedVolunteers);
}

public sealed record CreateTask(string Title, DateTime DueDateTime, string? Notes, int? AssignedVolunteerId, string? Location)
{
    public static CreateTask From(CreateTaskRequest r) => new(r.Title, r.DueDateTime, r.Notes, r.AssignedVolunteerId, r.Location);
}

public sealed record UpdateSettings(string Name, string? Phrase)
{
    public static UpdateSettings From(UpdateSettingsRequest r) => new(r.Name, r.Phrase);
}