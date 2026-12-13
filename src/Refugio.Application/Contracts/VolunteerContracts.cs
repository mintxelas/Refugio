using System.Text;
using Refugio.Domain.Entities;

namespace Refugio.Application.Contracts;

/// <summary>Volunteer as exposed by the API. Never carries the password hash.</summary>
public record VolunteerDto(
    int Id, string Name, string Email, string? Phone, string Role, VolunteerStatus Status,
    DateTime JoinDate, string? Notes, bool CanLogin, string? PreferredLanguage,
    DateTime? DeletedAt);

/// <summary>ToString masks the password, so a logged request never carries it.</summary>
public record CreateVolunteerRequest(
    string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin = false, string? Password = null, string? PreferredLanguage = null)
{
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Password = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}

/// <summary>ToString masks the new password, so a logged request never carries it.</summary>
public record UpdateVolunteerRequest(
    int Id, string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin, VolunteerStatus Status, string? NewPassword = null, string? PreferredLanguage = null)
{
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}, Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Status = {Status}, NewPassword = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}

public record UpdateVolunteerStatusRequest(int Id, VolunteerStatus Status);
