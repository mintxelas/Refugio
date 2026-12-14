using System.Text;
using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Commands;

// Both commands override PrintMembers so ToString (and any log line) shows the password as "***".

public sealed record RegisterVolunteer(
    string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin = false, string? Password = null, string? PreferredLanguage = null)
{
    public static RegisterVolunteer From(CreateVolunteerRequest r) => new(
        r.Name, r.Email, r.Phone, r.Role, r.Notes, r.CanLogin, r.Password, r.PreferredLanguage);

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Password = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}

public sealed record UpdateVolunteer(
    int Id, string Name, string Email, string? Phone, string Role, string? Notes,
    bool CanLogin, VolunteerStatus Status, string? NewPassword = null, string? PreferredLanguage = null)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateVolunteer From(int id, UpdateVolunteerRequest r) => new(
        id, r.Name, r.Email, r.Phone, r.Role, r.Notes, r.CanLogin, r.Status, r.NewPassword, r.PreferredLanguage);

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}, Name = {Name}, Email = {Email}, Phone = {Phone}, Role = {Role}, Notes = {Notes}, ");
        builder.Append($"CanLogin = {CanLogin}, Status = {Status}, NewPassword = ***, PreferredLanguage = {PreferredLanguage}");
        return true;
    }
}