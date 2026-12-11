using System.Linq.Expressions;
using Refugio.Domain.Helpers;

namespace Refugio.Domain.Entities;

/// <summary>
/// Specification: a manager who can act (Manager role, Active status, allowed to log in).
/// One definition for the entity check and the repository query behind the Manager quorum.
/// </summary>
public static class ActiveManagerSpecification
{
    public static readonly Expression<Func<Volunteer, bool>> Expression =
        v => v.Role == Roles.Manager && v.Status == VolunteerStatus.Active && v.CanLogin;

    private static readonly Func<Volunteer, bool> Compiled = Expression.Compile();

    public static bool IsSatisfiedBy(Volunteer volunteer) => Compiled(volunteer);
}
