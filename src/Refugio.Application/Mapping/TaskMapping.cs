using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>ShelterTask aggregate → DTO.</summary>
public static class TaskMapping
{
    public static ShelterTaskDto ToDto(this ShelterTask task) => new(
        task.Id, task.Title, task.Notes, task.DueDateTime, task.IsCompleted,
        task.Location, task.AssignedVolunteerId, task.AssignedVolunteer?.ToAssigneeDto());

    private static AssigneeDto ToAssigneeDto(this Volunteer volunteer) => new(volunteer.Id, volunteer.Name);
}