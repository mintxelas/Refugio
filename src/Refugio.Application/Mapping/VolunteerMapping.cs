using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>Volunteer aggregate → DTO. Deliberately no PasswordHash on the wire.</summary>
public static class VolunteerMapping
{
    public static VolunteerDto ToDto(this Volunteer volunteer) => new(
        volunteer.Id, volunteer.Name, volunteer.Email, volunteer.Phone, volunteer.Role,
        volunteer.Status, volunteer.JoinDate, volunteer.Notes, volunteer.CanLogin,
        volunteer.PreferredLanguage, volunteer.DeletedAt);
}