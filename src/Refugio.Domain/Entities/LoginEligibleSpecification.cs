using System.Linq.Expressions;

namespace Refugio.Domain.Entities;

/// <summary>
/// Specification: a volunteer who may hold a session (allowed to log in and Active).
/// One definition for the login lookup and the per-request session check.
/// <see cref="ActiveManagerSpecification"/> is this rule plus the Manager role.
/// </summary>
public static class LoginEligibleSpecification
{
    public static readonly Expression<Func<Volunteer, bool>> Expression =
        v => v.CanLogin && v.Status == VolunteerStatus.Active;

    private static readonly Func<Volunteer, bool> Compiled = Expression.Compile();

    public static bool IsSatisfiedBy(Volunteer volunteer) => Compiled(volunteer);
}