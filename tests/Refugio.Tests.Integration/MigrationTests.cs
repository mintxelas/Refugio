using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Refugio.Infrastructure.Data;

namespace Refugio.Tests.Integration;

/// <summary>Data migrations run against a private in-memory SQLite database seeded at the previous migration.</summary>
public sealed class MigrationTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ShelterDbContext _db;

    public MigrationTests()
    {
        _connection.Open();
        _db = new ShelterDbContext(new DbContextOptionsBuilder<ShelterDbContext>().UseSqlite(_connection).Options);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private void MigrateTo(string migration) => _db.GetService<IMigrator>().Migrate(migration);

    private void Sql(string sql) => _db.Database.ExecuteSqlRaw(sql);

    private T Scalar<T>(string sql) => _db.Database.SqlQueryRaw<T>(sql).AsEnumerable().Single();

    private void InsertVolunteer(string email) => Sql(
        "INSERT INTO Volunteers (CanLogin, Email, JoinDate, Name, Role, Status) " +
        $"VALUES (0, '{email}', '2026-01-01', 'V', 'Volunteer', 'Active')");

    private void InsertExpense(int id, string? deletedAt) => Sql(
        "INSERT INTO Expenses (Id, Amount, Category, Date, DeletedAt, Description) " +
        $"VALUES ({id}, 121, 'Other', '2026-01-01 00:00:00', {Quote(deletedAt)}, 'E{id}')");

    private void InsertTaxLine(int id, int expenseId, string? deletedAt) => Sql(
        "INSERT INTO ExpenseTaxLines (Id, Base, ExpenseId, Importe, IvaPercent, DeletedAt) " +
        $"VALUES ({id}, 100, {expenseId}, 21, 21, {Quote(deletedAt)})");

    private static string Quote(string? value) => value is null ? "NULL" : $"'{value}'";

    [Fact]
    public void ExpenseTaxLinesNotSoftDeletable_KeepsLinesDeletedWithTheirExpense_DropsEditLeftovers()
    {
        MigrateTo("UniqueVolunteerEmail");
        // Expense 1 was soft-deleted; the interceptor stamped its lines a few ticks apart from it.
        InsertExpense(1, "2026-03-01 10:00:00.1000000");
        InsertTaxLine(11, 1, "2026-03-01 10:00:00.1000042");
        InsertTaxLine(12, 1, "2026-02-01 09:00:00.0000000"); // replaced by an earlier edit
        // Expense 2 is live: one current line, one left behind by an edit.
        InsertExpense(2, null);
        InsertTaxLine(21, 2, null);
        InsertTaxLine(22, 2, "2026-02-15 12:00:00.0000000");

        MigrateTo("ExpenseTaxLinesNotSoftDeletable");

        var ids = _db.Database.SqlQueryRaw<int>("SELECT Id AS Value FROM ExpenseTaxLines ORDER BY Id").ToList();
        Assert.Equal([11, 21], ids);
    }

    private void InsertDog(int id, string? deletedAt) => Sql(
        "INSERT INTO Dogs (Id, AgeMonths, ArrivalDate, Breed, DeletedAt, Gender, Name, Status, WeightKg) " +
        $"VALUES ({id}, 12, '2026-01-01 00:00:00', 'Mix', {Quote(deletedAt)}, 'Male', 'D{id}', 'Available', 10)");

    private void InsertDogChildren(int dogId, string? childDeletedAt = null)
    {
        Sql("INSERT INTO MedicalRecords (DogId, Diagnosis, Treatment, VetName, VisitDate, DeletedAt) " +
            $"VALUES ({dogId}, 'Dx', 'Tx', 'Vet', '2026-01-02 00:00:00', {Quote(childDeletedAt)})");
        Sql("INSERT INTO Medications (DogId, Dosage, Frequency, Name, StartDate, IsActive, DeletedAt) " +
            $"VALUES ({dogId}, '1', 'daily', 'Pill', '2026-01-02 00:00:00', 1, {Quote(childDeletedAt)})");
        Sql("INSERT INTO Adoptions (DogId, ApplicantName, Status, Type, CreatedAt, PreAdoptionFeeCharged, AdoptionFeeCharged, DeletedAt) " +
            $"VALUES ({dogId}, 'Ana', 'Applied', 'Adoption', '2026-01-02 00:00:00', 0, 0, {Quote(childDeletedAt)})");
    }

    private List<string?> ChildDeletedAts(int dogId) => _db.Database.SqlQueryRaw<string?>(
        $"SELECT DeletedAt AS Value FROM MedicalRecords WHERE DogId = {dogId} " +
        $"UNION ALL SELECT DeletedAt FROM Medications WHERE DogId = {dogId} " +
        $"UNION ALL SELECT DeletedAt FROM Adoptions WHERE DogId = {dogId}").ToList();

    [Fact]
    public void SoftDeleteChildrenOfDeletedDogs_StampsLiveChildrenWithTheDogsDeletedAt()
    {
        MigrateTo("ExpenseTaxLinesNotSoftDeletable");
        InsertDog(1, "2026-03-01 10:00:00");
        InsertDogChildren(1);
        InsertDog(2, "2026-03-01 10:00:00");
        InsertDogChildren(2, childDeletedAt: "2026-02-01 08:00:00");
        InsertDog(3, null);
        InsertDogChildren(3);

        MigrateTo("SoftDeleteChildrenOfDeletedDogs");

        Assert.All(ChildDeletedAts(1), d => Assert.Equal("2026-03-01 10:00:00", d));
        Assert.All(ChildDeletedAts(2), d => Assert.Equal("2026-02-01 08:00:00", d));
        Assert.All(ChildDeletedAts(3), Assert.Null);
        Assert.Equal(3, ChildDeletedAts(1).Count);
    }

    private void InsertAdoption(int id, string status, string? adoptionDate, string? updatedAt) => Sql(
        "INSERT INTO Adoptions (Id, DogId, ApplicantName, Status, Type, CreatedAt, AdoptionDate, UpdatedAt, PreAdoptionFeeCharged, AdoptionFeeCharged) " +
        $"VALUES ({id}, 1, 'A{id}', '{status}', 'Adoption', '2026-01-02 00:00:00', {Quote(adoptionDate)}, {Quote(updatedAt)}, 0, 0)");

    [Fact]
    public void AdoptionFinalizedAt_BackfillsFromAdoptionDate_ElseUpdatedAt_ElseCreatedAt()
    {
        MigrateTo("SoftDeleteChildrenOfDeletedDogs");
        InsertDog(1, null);
        InsertAdoption(1, "Finalized", "2026-03-05 00:00:00", "2026-06-01 00:00:00");
        InsertAdoption(2, "Finalized", null, "2026-06-01 00:00:00");
        InsertAdoption(3, "Finalized", null, null);
        InsertAdoption(4, "Approved", "2026-03-05 00:00:00", "2026-06-01 00:00:00");

        MigrateTo("AdoptionFinalizedAt");

        var finalizedAts = _db.Database.SqlQueryRaw<string?>("SELECT FinalizedAt AS Value FROM Adoptions ORDER BY Id").ToList();
        Assert.Equal(["2026-03-05 00:00:00", "2026-06-01 00:00:00", "2026-01-02 00:00:00", null], finalizedAts);
    }

    [Fact]
    public void UniqueVolunteerEmail_LowerCasesExistingEmails()
    {
        MigrateTo("AdoptionFeePaymentMethod");
        InsertVolunteer("Mixed@Case.org");

        MigrateTo("UniqueVolunteerEmail");

        Assert.Equal("mixed@case.org", Scalar<string>("SELECT Email AS Value FROM Volunteers"));
    }

    [Fact]
    public void UniqueVolunteerEmail_AbortsWithClearMessage_WhenEmailsCollide()
    {
        MigrateTo("AdoptionFeePaymentMethod");
        InsertVolunteer("twin@x.org");
        InsertVolunteer("TWIN@x.org");

        var error = Assert.ThrowsAny<Exception>(() => MigrateTo("UniqueVolunteerEmail"));

        Assert.Contains("duplicate volunteer emails", error.Message);
        Assert.Equal(2L, Scalar<long>("SELECT COUNT(*) AS Value FROM Volunteers WHERE lower(Email) = 'twin@x.org'"));
    }
}
