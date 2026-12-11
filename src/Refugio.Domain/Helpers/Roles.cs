namespace Refugio.Domain.Helpers;

/// <summary>
/// Canonical role names. <see cref="Volunteer.Role"/> stores one of these; the
/// "Manager" authorization policy requires <see cref="Manager"/>. Treat as the
/// single source of truth — never inline the literal strings.
/// </summary>
public static class Roles
{
    /// <summary>The manager role: may run destructive operations and the shelter's settings.</summary>
    public const string Manager = "Manager";

    /// <summary>
    /// The volunteer role: a regular team member. Not the person, who is the
    /// <see cref="Entities.Volunteer"/> aggregate. The stored string stays "Volunteer".
    /// </summary>
    public const string Volunteer = "Volunteer";
}
