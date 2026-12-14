using System.Text;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Volunteer-area actor messages. Register/Update are application commands. Records holding a
// password override PrintMembers so ToString (and any log line that prints them) shows "***".
public sealed record GetVolunteers(VolunteerStatus? Status);
public sealed record GetVolunteersPaged(VolunteerStatus? Status, int Page, int PageSize);
public sealed record GetVolunteer(int Id);
public sealed record ChangeVolunteerStatus(int Id, VolunteerStatus Status);
public sealed record DeleteVolunteer(int Id);
public sealed record RestoreVolunteer(int Id);
public sealed record PurgeVolunteer(int Id);
public sealed record GetDeletedVolunteers;
public sealed record GetDeletedVolunteer(int Id);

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