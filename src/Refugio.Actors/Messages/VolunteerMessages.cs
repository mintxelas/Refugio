using System.Text;
using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Volunteer-area actor messages. Records holding a password override PrintMembers so
// ToString (and so any log line that prints the message) shows "***" instead.
public sealed record GetVolunteers(VolunteerStatus? Status);
public sealed record GetVolunteersPaged(VolunteerStatus? Status, int Page, int PageSize);
public sealed record GetVolunteer(int Id);
public sealed record ChangeVolunteerStatus(int Id, VolunteerStatus Status);

public sealed record Login(string Email, string Password)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Email = {Email}, Password = ***");
        return true;
    }
}

public sealed record ChangePassword(int Id, string CurrentPassword, string NewPassword)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}, CurrentPassword = ***, NewPassword = ***");
        return true;
    }
}
public sealed record DeleteVolunteer(int Id);
public sealed record RestoreVolunteer(int Id);
public sealed record PurgeVolunteer(int Id);
public sealed record GetDeletedVolunteers;
public sealed record GetDeletedVolunteer(int Id);

public sealed record RegisterVolunteer(
    string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin, string? Password, string? PreferredLanguage)
{
    public static RegisterVolunteer From(CreateVolunteerRequest r) => new(
        r.Name, r.Email, r.Phone, r.Role, r.Notes, r.CanLogin, r.Password, r.PreferredLanguage);

    public CreateVolunteerRequest ToRequest() => new(
        Name, Email, Phone, Role, Notes, CanLogin, Password, PreferredLanguage);

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Password = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}

public sealed record UpdateVolunteer(
    int Id, string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin, VolunteerStatus Status, string? NewPassword, string? PreferredLanguage)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateVolunteer From(int id, UpdateVolunteerRequest r) => new(
        id, r.Name, r.Email, r.Phone, r.Role, r.Notes, r.CanLogin, r.Status, r.NewPassword, r.PreferredLanguage);

    public UpdateVolunteerRequest ToRequest() => new(
        Id, Name, Email, Phone, Role, Notes, CanLogin, Status, NewPassword, PreferredLanguage);

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}, Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Status = {Status}, NewPassword = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}