namespace Refugio.Application.Contracts;

/// <summary>Who a task is assigned to. Carries no contact data: every signed-in user sees tasks.</summary>
public record AssigneeDto(int Id, string Name);

public record ShelterTaskDto(
    int Id, string Title, string? Notes, DateTime DueDateTime, bool IsCompleted,
    string? Location, int? AssignedVolunteerId, AssigneeDto? AssignedVolunteer = null);

public record CreateTaskRequest(
    string Title, DateTime DueDateTime, string? Notes, int? AssignedVolunteerId, string? Location);

public record ShelterEventDto(
    int Id, string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers);

public record CreateShelterEventRequest(
    string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers);

public record UpdateShelterEventRequest(
    int Id, string Title, DateTime StartDateTime, DateTime EndDateTime,
    string? Location, string? Description, string EventType, int? AssignedVolunteers);
