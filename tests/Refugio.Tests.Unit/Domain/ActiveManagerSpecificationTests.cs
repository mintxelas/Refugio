using Refugio.Domain.Entities;

using Refugio.Infrastructure.Security;

namespace Refugio.Tests.Domain;

/// <summary>The active manager rule has one definition, shared by the entity and the repository query.</summary>
public class ActiveManagerSpecificationTests
{
    private static Volunteer Make(string role, VolunteerStatus status, bool canLogin)
    {
        var v = Volunteer.Register(new Pbkdf2PasswordHasher(), "Eve", "eve@t.com", null, role, null, canLogin: canLogin, password: canLogin ? "secret123" : null);
        v.ChangeStatus(status);
        return v;
    }

    [Theory]
    [InlineData("Manager", VolunteerStatus.Active, true, true)]
    [InlineData("Manager", VolunteerStatus.Inactive, true, false)]
    [InlineData("Manager", VolunteerStatus.Pending, true, false)]
    [InlineData("Manager", VolunteerStatus.Active, false, false)]
    [InlineData("Volunteer", VolunteerStatus.Active, true, false)]
    public void Specification_And_Entity_Agree(string role, VolunteerStatus status, bool canLogin, bool expected)
    {
        var volunteer = Make(role, status, canLogin);

        Assert.Equal(expected, ActiveManagerSpecification.IsSatisfiedBy(volunteer));
        Assert.Equal(expected, volunteer.IsActiveManager());
        Assert.Equal(expected, ActiveManagerSpecification.Expression.Compile()(volunteer));
    }
}
