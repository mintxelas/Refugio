using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Refugio.Domain.Helpers;

namespace Refugio.Infrastructure.Data;

public static class DatabaseInitializer
{
    /// <param name="seedManagerPassword">Password for the seed manager on a fresh database. Required only when seeding.</param>
    public static void Initialize(IServiceProvider services, string? seedManagerPassword = null)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShelterDbContext>();

        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
            db.Database.EnsureCreated();
        else
            db.Database.Migrate();

        SeedData.Seed(db, seedManagerPassword);
        NormalizeRoles(db);
    }

    /// <summary>
    /// One set-based statement instead of loading every volunteer: the legacy "Shelter Manager"
    /// maps to Manager, anything else maps to Volunteer. Only non-standard rows are touched.
    /// </summary>
    private static void NormalizeRoles(ShelterDbContext db) => db.Database.ExecuteSqlRaw(
        $"UPDATE Volunteers SET Role = CASE WHEN Role = 'Shelter Manager' THEN '{Roles.Manager}' ELSE '{Roles.Volunteer}' END " +
        $"WHERE Role NOT IN ('{Roles.Manager}', '{Roles.Volunteer}');");
}
