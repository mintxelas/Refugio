using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Entities;
using Refugio.Domain.Helpers;
using Refugio.Tests.Helpers;

using Refugio.Infrastructure.Security;

namespace Refugio.Tests.Services;

public class DashboardQueriesTests : ServiceTestBase
{
    private Task<T> Query<T>(Func<IDashboardQueries, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetStats_ReturnsZeroes_WhenEmpty()
    {
        var stats = await Query(q => q.GetStatsAsync());
        Assert.Equal(0, stats.TotalDogs);
        Assert.Equal(0, stats.NewAdoptions);
        Assert.Equal(0m, stats.GoalsRaised);
        Assert.Equal(0m, stats.GoalsTarget);
    }

    [Fact]
    public async Task GetStats_CountsDogs()
    {
        await SeedAsync(db => { var d = Dog.CheckIn("A", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow); db.Dogs.Add(d); return d; });
        var stats = await Query(q => q.GetStatsAsync());
        Assert.Equal(1, stats.TotalDogs);
    }

    // F37: the figures are the ones Funds shows for each goal, so only goals still running count.
    [Fact]
    public async Task GetStats_GoalFigures_CoverOnlyActiveGoals()
    {
        var past = DateTime.UtcNow.AddDays(-30);
        await SeedAsync(db =>
        {
            db.Goals.Add(Goal.Create("Van", null, 10000m, 400m, DateTime.UtcNow.AddDays(30)));
            db.Goals.Add(Goal.Create("Heating", null, 2000m, 500m));
            db.Goals.Add(Goal.Create("Old roof", null, 7000m, 7000m, past.AddDays(10), past));
            return db;
        });
        var stats = await Query(q => q.GetStatsAsync());
        Assert.Equal(900m, stats.GoalsRaised);
        Assert.Equal(12000m, stats.GoalsTarget);
        Assert.Equal(8, stats.GoalsPercent);
    }

    [Fact]
    public async Task GetUrgentMedications_ReturnsActiveMedsEndingWithinThreeDays()
    {
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("MedDog", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow); db.Dogs.Add(d); return d; });
        await SeedAsync(db =>
        {
            db.Medications.Add(Medication.Create(dog.Id, "Soon", "5mg", "Daily", DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(1)));
            db.Medications.Add(Medication.Create(dog.Id, "Later", "5mg", "Daily", DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(10)));
            return db;
        });

        var stats = await Query(q => q.GetStatsAsync());
        var urgent = await Query(q => q.GetUrgentMedicationsAsync());

        Assert.Equal(1, stats.UrgentMeds);
        Assert.Single(urgent);
        Assert.Equal("Soon", urgent[0].Name);
        Assert.Equal(dog.Id, urgent[0].DogId);
        Assert.Equal("MedDog", urgent[0].DogName);
    }

    // F34: "urgent" means ending within 3 days; a course that already ended is not urgent.
    [Fact]
    public async Task UrgentMeds_ExcludeCoursesThatAlreadyEnded()
    {
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("OldMeds", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow); db.Dogs.Add(d); return d; });
        await SeedAsync(db =>
        {
            db.Medications.Add(Medication.Create(dog.Id, "Ended", "5mg", "Daily", DateTime.UtcNow.AddDays(-60), DateTime.UtcNow.AddDays(-30)));
            db.Medications.Add(Medication.Create(dog.Id, "Soon", "5mg", "Daily", DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(1)));
            return db;
        });

        var stats = await Query(q => q.GetStatsAsync());
        var urgent = await Query(q => q.GetUrgentMedicationsAsync());

        Assert.Equal("Soon", Assert.Single(urgent).Name);
        Assert.Equal(1, stats.UrgentMeds);
    }

    // F21 (P24): a deleted dog's live medication counts neither in the stats nor in the list.
    [Fact]
    public async Task UrgentMeds_IgnoreMedicationsOfDeletedDogs()
    {
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("GoneDog", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow); db.Dogs.Add(d); return d; });
        await SeedAsync(db =>
        {
            db.Medications.Add(Medication.Create(dog.Id, "Soon", "5mg", "Daily", DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(1)));
            db.Dogs.Find(dog.Id)!.DeletedAt = DateTime.UtcNow;
            return db;
        });

        var stats = await Query(q => q.GetStatsAsync());
        var urgent = await Query(q => q.GetUrgentMedicationsAsync());

        Assert.Empty(urgent);
        Assert.Equal(0, stats.UrgentMeds);
    }
}

public class FinanceQueriesTests : ServiceTestBase
{
    private Task<T> Query<T>(Func<IFinanceQueries, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetSummary_ReturnsZeroes_WhenEmpty()
    {
        var result = await Query(q => q.GetSummaryAsync(2024));
        Assert.Equal(0m, result.TotalIncome);
        Assert.Equal(0m, result.TotalExpenses);
        Assert.Equal(12, result.Monthly.Count);
    }

    [Fact]
    public async Task GetSummary_SumsDonationsAndExpenses_ForYear()
    {
        await SeedAsync(db =>
        {
            db.Donations.Add(Donation.Record("A", 300m, DonationCategory.OneTime, date: new DateTime(2024, 3, 1)));
            db.Donations.Add(Donation.Record("B", 700m, DonationCategory.Monthly, date: new DateTime(2024, 6, 1)));
            db.Expenses.Add(Expense.Record("Food", 200m, ExpenseCategory.Supplies, [new TaxLineInput(0m, 200m, 0m)], date: new DateTime(2024, 3, 15)));
            return db;
        });
        var result = await Query(q => q.GetSummaryAsync(2024));
        Assert.Equal(1000m, result.TotalIncome);
        Assert.Equal(200m, result.TotalExpenses);
    }

    [Fact]
    public async Task GetSummary_IgnoresOtherYears()
    {
        await SeedAsync(db =>
        {
            db.Donations.Add(Donation.Record("A", 100m, DonationCategory.OneTime, date: new DateTime(2023, 1, 1)));
            return db;
        });
        var result = await Query(q => q.GetSummaryAsync(2024));
        Assert.Equal(0m, result.TotalIncome);
    }

    [Fact]
    public async Task GetSummary_BreaksDownByMonth()
    {
        await SeedAsync(db =>
        {
            db.Donations.Add(Donation.Record("X", 100m, DonationCategory.OneTime, date: new DateTime(2025, 5, 1)));
            db.Expenses.Add(Expense.Record("Y", 50m, ExpenseCategory.Other, [new TaxLineInput(0m, 50m, 0m)], date: new DateTime(2025, 5, 10)));
            return db;
        });
        var result = await Query(q => q.GetSummaryAsync(2025));
        var may = result.Monthly.First(m => m.Month == 5);
        Assert.Equal(100m, may.Income);
        Assert.Equal(50m, may.Expenses);
    }
}

public class AdoptionQueriesTests : ServiceTestBase
{
    private Task<T> Query<T>(Func<IAdoptionQueries, Task<T>> action) => WithServiceAsync(action);

    private Task<Dog> SeedDog(string name = "StatDog", string breed = "Lab", DateTime? arrivalDate = null)
        => SeedAsync(db =>
        {
            var dog = Dog.CheckIn(name, breed, 12, "M", 10m, arrivalDate: arrivalDate ?? DateTime.UtcNow);
            db.Dogs.Add(dog);
            return dog;
        });

    [Fact]
    public async Task GetConversionStats_ReturnsAllTwelveMonths()
    {
        var result = await Query(q => q.GetConversionStatsAsync(2025));
        Assert.Equal(12, result.Monthly.Count);
        Assert.Equal(0, result.TotalApplied);
        Assert.Equal(0, result.TotalFinalized);
    }

    [Fact]
    public async Task GetConversionStats_CountsAppliedAndFinalized()
    {
        var dog = await SeedDog();
        var year = DateTime.UtcNow.Year;
        await SeedAsync(db =>
        {
            db.Adoptions.Add(Adoption.Submit(dog.Id, "A1", null, null, AdoptionType.Adoption, null,
                createdAt: new DateTime(year, 3, 1)));
            var finalized = Adoption.Submit(dog.Id, "A2", null, null, AdoptionType.Adoption, null,
                createdAt: new DateTime(year, 3, 1));
            db.Adoptions.Add(finalized);
            return db;
        });
        // Finalize the second one through the domain (sets UpdatedAt)
        var all = await SeedAsync(db => db.Adoptions.Where(a => a.ApplicantName == "A2").ToList());
        await SeedAsync(db =>
        {
            var a = db.Adoptions.First(x => x.ApplicantName == "A2");
            a.ChangeStatus(AdoptionStatus.Finalized);
            return a;
        });

        var result = await Query(q => q.GetConversionStatsAsync(year));
        Assert.Equal(2, result.TotalApplied);
        Assert.Equal(1, result.TotalFinalized);
        var march = result.Monthly.First(m => m.Month == 3);
        Assert.Equal(2, march.Applied);
    }

    [Fact]
    public async Task GetShelterStayStats_ReturnsEmpty_WhenNoFinalizedAdoptions()
    {
        var dog = await SeedDog("StayDog");
        await SeedAsync(db =>
        {
            db.Adoptions.Add(Adoption.Submit(dog.Id, "App", null, null, AdoptionType.Adoption, null));
            return db;
        });
        var result = await Query(q => q.GetShelterStayStatsAsync());
        Assert.Empty(result.ByBreed);
    }

    [Fact]
    public async Task GetShelterStayStats_ComputesAvgStayByBreed()
    {
        var arrival = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var dog = await SeedDog("LabStay", "Labrador", arrivalDate: arrival);
        await SeedAsync(db =>
        {
            var adoption = Adoption.Submit(dog.Id, "Adopter", null, null, AdoptionType.Adoption, null);
            adoption.ChangeStatus(AdoptionStatus.Finalized);
            db.Adoptions.Add(adoption);
            return adoption;
        });

        var result = await Query(q => q.GetShelterStayStatsAsync());
        Assert.Single(result.ByBreed);
        Assert.Equal("Labrador", result.ByBreed[0].Breed);
        Assert.Equal(1, result.ByBreed[0].Count);
        Assert.True(result.ByBreed[0].AvgDays > 0);
    }
}

public class FinalizedAtQueriesTests : ServiceTestBase
{
    // F23: editing a finalized adoption moves it neither in the conversion report nor in "new adoptions".
    [Fact]
    public async Task EditingAFinalizedAdoption_KeepsItsReportMonth()
    {
        var finalizedAt = new DateTime(DateTime.UtcNow.Year - 1, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("Old", "Lab", 12, "M", 10m, arrivalDate: finalizedAt.AddDays(-10)); db.Dogs.Add(d); return d; });
        var adoption = await SeedAsync(db =>
        {
            var a = Adoption.Submit(dog.Id, "Past", null, null, AdoptionType.Adoption, null, status: AdoptionStatus.Finalized, createdAt: finalizedAt);
            db.Adoptions.Add(a);
            return a;
        });
        await SeedAsync(db =>
        {
            var a = db.Adoptions.Find(adoption.Id)!;
            a.UpdateDetails("Past", null, null, AdoptionType.Adoption, AdoptionStatus.Finalized, "late note", null);
            return a;
        });

        var stats = await WithServiceAsync<IDashboardQueries, DashboardStats>(q => q.GetStatsAsync());
        var lastYear = await WithServiceAsync<IAdoptionQueries, AdoptionConversionStats>(q => q.GetConversionStatsAsync(finalizedAt.Year));
        var stay = await WithServiceAsync<IAdoptionQueries, ShelterStayStats>(q => q.GetShelterStayStatsAsync());

        Assert.Equal(0, stats.NewAdoptions);
        Assert.Equal(1, lastYear.Monthly.First(m => m.Month == 3).Finalized);
        Assert.Equal(10, stay.ByBreed.Single().AvgDays, 3);
    }
}

public class FosterReportTests : ServiceTestBase
{
    // A foster placement is not an adoption, so the adoption reports leave it out.
    [Fact]
    public async Task AdoptionReports_IgnoreFosters()
    {
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("Rex", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow.AddDays(-30)); db.Dogs.Add(d); return d; });
        await SeedAsync(db =>
        {
            db.Adoptions.Add(Adoption.Submit(dog.Id, "Keeper", null, null, AdoptionType.Adoption, null, status: AdoptionStatus.Finalized));
            db.Adoptions.Add(Adoption.Submit(dog.Id, "Carer", null, null, AdoptionType.Foster, null, status: AdoptionStatus.Finalized));
            return db;
        });

        var stats = await WithServiceAsync<IDashboardQueries, DashboardStats>(q => q.GetStatsAsync());
        var conversion = await WithServiceAsync<IAdoptionQueries, AdoptionConversionStats>(q => q.GetConversionStatsAsync(DateTime.UtcNow.Year));
        var stay = await WithServiceAsync<IAdoptionQueries, ShelterStayStats>(q => q.GetShelterStayStatsAsync());

        Assert.Equal(1, stats.NewAdoptions);
        Assert.Equal(1, conversion.TotalApplied);
        Assert.Equal(1, conversion.TotalFinalized);
        Assert.Equal(1, stay.ByBreed.Single().Count);
    }
}

public class VolunteerQueriesTests : ServiceTestBase
{
    private Task<T> Query<T>(Func<IVolunteerQueries, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetCounts_CountsByStatus()
    {
        await SeedAsync(db =>
        {
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "A", "a@t.com", null, Roles.Volunteer, null));
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "B", "b@t.com", null, Roles.Volunteer, null, status: VolunteerStatus.Inactive));
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "C", "c@t.com", null, Roles.Volunteer, null, status: VolunteerStatus.Pending));
            return db;
        });
        var counts = await Query(q => q.GetCountsAsync());
        Assert.Equal(3, counts.Total);
        Assert.Equal(1, counts.Active);
        Assert.Equal(1, counts.Pending);
    }

    [Fact]
    public async Task GetManagerEmails_ReturnsOnlyActiveLoginEnabledManagers()
    {
        await SeedAsync(db =>
        {
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "M1", "m1@t.com", null, "Manager", null, canLogin: true, password: "x12345"));
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "M2", "m2@t.com", null, "Manager", null)); // no login
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "M3", "m3@t.com", null, "Manager", null, canLogin: true, password: "x12345", status: VolunteerStatus.Inactive));
            db.Volunteers.Add(Volunteer.Register(new Pbkdf2PasswordHasher(), "V1", "v1@t.com", null, "Volunteer", null, canLogin: true, password: "x12345"));
            return db;
        });
        var emails = await Query(q => q.GetManagerEmailsAsync());
        Assert.Single(emails);
        Assert.Equal("m1@t.com", emails[0]);
    }
}

public class MedicalQueriesTests : ServiceTestBase
{
    private Task<T> Query<T>(Func<IMedicalQueries, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetUpcomingVisits_ReturnsVisitsWithinHorizon()
    {
        var dog = await SeedAsync(db => { var d = Dog.CheckIn("VetDog", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow); db.Dogs.Add(d); return d; });
        await SeedAsync(db =>
        {
            db.MedicalRecords.Add(MedicalRecord.Create(dog.Id, "Dr.Soon", "Checkup", "None", null, DateTime.UtcNow.Date.AddDays(2)));
            db.MedicalRecords.Add(MedicalRecord.Create(dog.Id, "Dr.Far", "Checkup", "None", null, DateTime.UtcNow.Date.AddDays(10)));
            db.MedicalRecords.Add(MedicalRecord.Create(dog.Id, "Dr.Past", "Checkup", "None", null, DateTime.UtcNow.Date.AddDays(-1)));
            return db;
        });
        var visits = await Query(q => q.GetUpcomingVisitsAsync(3));
        Assert.Single(visits);
        Assert.Equal("Dr.Soon", visits[0].VetName);
        Assert.Equal("VetDog", visits[0].DogName);
    }
}
