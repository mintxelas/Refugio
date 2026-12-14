using Refugio.Domain.Entities;

using Refugio.Infrastructure.Security;

namespace Refugio.Tests.Domain;

/// <summary>The "may hold a session" rule has one definition, shared by login and session validation.</summary>
public class LoginEligibleSpecificationTests
{
    [Theory]
    [InlineData(VolunteerStatus.Active, true, true)]
    [InlineData(VolunteerStatus.Inactive, true, false)]
    [InlineData(VolunteerStatus.Pending, true, false)]
    [InlineData(VolunteerStatus.Active, false, false)]
    public void Specification_RequiresLoginAndActiveStatus(VolunteerStatus status, bool canLogin, bool expected)
    {
        var volunteer = Volunteer.Register(new Pbkdf2PasswordHasher(), "Eve", "eve@t.com", null, "Volunteer", null, canLogin: canLogin, password: canLogin ? "secret123" : null);
        volunteer.ChangeStatus(status);

        Assert.Equal(expected, LoginEligibleSpecification.IsSatisfiedBy(volunteer));
    }
}