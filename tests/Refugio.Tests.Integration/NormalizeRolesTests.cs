using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Refugio.Infrastructure.Data;

namespace Refugio.Tests.Integration;

/// <summary>
/// Startup role normalization: the legacy "Shelter Manager" maps to Manager,
/// unknown roles map to Volunteer, standard roles are untouched.
/// </summary>
public class NormalizeRolesTests(ShelterWebFactory factory) : IClassFixture<ShelterWebFactory>
{
    [Fact]
    public void Initialize_MapsLegacyAndUnknownRoles()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShelterDbContext>();
            db.Database.ExecuteSqlRaw(
                "INSERT INTO Volunteers (Name, Email, Role, Status, CanLogin, JoinDate) VALUES " +
                "('Legacy', 'legacy@x.org', 'Shelter Manager', 'Active', 0, '2026-01-01 00:00:00'), " +
                "('Odd', 'odd@x.org', 'Caretaker', 'Active', 0, '2026-01-01 00:00:00');");
        }

        DatabaseInitializer.Initialize(factory.Services);

        using var verify = factory.Services.CreateScope();
        var check = verify.ServiceProvider.GetRequiredService<ShelterDbContext>();
        var roles = check.Volunteers
            .Where(v => v.Email == "legacy@x.org" || v.Email == "odd@x.org")
            .ToDictionary(v => v.Email, v => v.Role);
        Assert.Equal("Manager", roles["legacy@x.org"]);
        Assert.Equal("Volunteer", roles["odd@x.org"]);
    }
}