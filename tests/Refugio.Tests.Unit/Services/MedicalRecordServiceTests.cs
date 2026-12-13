using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class MedicalRecordServiceTests : DogAggregateTestBase
{
    private Task<T> Svc<T>(Func<IMedicalRecordService, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetMedicalRecords_ReturnsRecordsForDog()
    {
        var dog = await SeedDog("Sick");
        await SeedMedicalRecord(dog.Id, "Dr. Smith");
        var records = await Svc(s => s.GetMedicalRecordsAsync(dog.Id));
        Assert.Single(records);
        Assert.Equal("Dr. Smith", records[0].VetName);
    }

    [Fact]
    public async Task GetMedicalRecords_ReturnsEmpty_WhenNoRecords()
    {
        var dog = await SeedDog("Healthy");
        Assert.Empty(await Svc(s => s.GetMedicalRecordsAsync(dog.Id)));
    }

    [Fact]
    public async Task AddMedicalRecord_CreatesAndReturns()
    {
        var dog = await SeedDog("Doggo");
        var record = await Svc(s => s.AddMedicalRecordAsync(
            new CreateMedicalRecordRequest(dog.Id, "Dr. Jones", "Flu", "Meds", "notes", DateTime.UtcNow.AddDays(7))));
        Assert.NotNull(record);
        Assert.Equal(dog.Id, record.DogId);
        Assert.Equal("Dr. Jones", record.VetName);
        Assert.Equal("Flu", record.Diagnosis);
        Assert.True(record.Id > 0);
    }

    [Fact]
    public async Task AddMedicalRecord_ReturnsNull_WhenDogMissing()
    {
        var record = await Svc(s => s.AddMedicalRecordAsync(
            new CreateMedicalRecordRequest(99999, "Dr. Ghost", "X", "Y", null, null)));
        Assert.Null(record);
    }

    // F29: the visit date given at creation is the one stored.
    [Fact]
    public async Task AddMedicalRecord_KeepsTheGivenVisitDate()
    {
        var dog = await SeedDog("Visited");
        var visit = new DateTime(2025, 2, 3, 0, 0, 0, DateTimeKind.Utc);

        var record = await Svc(s => s.AddMedicalRecordAsync(
            new CreateMedicalRecordRequest(dog.Id, "Dr. Who", "Cough", "Rest", null, null, visit)));

        Assert.Equal(visit, record!.VisitDate);
    }

    [Fact]
    public async Task UpdateMedicalRecord_UpdatesFields_WhenFound()
    {
        var dog = await SeedDog("MedEdit");
        var seeded = await SeedMedicalRecord(dog.Id, "Dr. Old");
        var visitDate = new DateTime(2026, 1, 15);
        var record = await Svc(s => s.UpdateMedicalRecordAsync(
            new UpdateMedicalRecordRequest(seeded.Id, "Dr. New", "Updated", "Therapy", "note", visitDate, null)));
        Assert.NotNull(record);
        Assert.Equal("Dr. New", record.VetName);
        Assert.Equal("Updated", record.Diagnosis);
        Assert.Equal(visitDate, record.VisitDate);
    }

    [Fact]
    public async Task UpdateMedicalRecord_ReturnsNull_WhenNotFound()
    {
        var record = await Svc(s => s.UpdateMedicalRecordAsync(
            new UpdateMedicalRecordRequest(99999, "X", "Y", "Z", null, DateTime.UtcNow, null)));
        Assert.Null(record);
    }

    [Fact]
    public async Task DeleteMedicalRecord_SoftDeletes_ExcludedFromSubsequentQueries()
    {
        var dog = await SeedDog("D");
        var record = await SeedMedicalRecord(dog.Id, "Dr. X");
        await Svc(s => s.DeleteMedicalRecordAsync(record.Id));
        Assert.Empty(await Svc(s => s.GetMedicalRecordsAsync(dog.Id)));
    }

    [Fact]
    public async Task GetDeletedMedicalRecords_ReturnsOnlyDeleted()
    {
        var dog = await SeedDog("MedDog");
        await SeedMedicalRecord(dog.Id, "Dr.A");
        await SeedMedicalRecord(dog.Id, "Dr.B", deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedMedicalRecordsAsync());
        Assert.Single(deleted);
        Assert.Equal("Dr.B", deleted[0].VetName);
    }

    [Fact]
    public async Task GetDeletedMedicalRecords_IncludesParentDog_EvenWhenDogDeleted()
    {
        var dog = await SeedDog("DeadParent", deletedAt: DateTime.UtcNow);
        await SeedMedicalRecord(dog.Id, "Dr.Orphan", deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedMedicalRecordsAsync());
        Assert.Single(deleted);
        Assert.NotNull(deleted[0].Dog);
        Assert.NotNull(deleted[0].Dog!.DeletedAt);
    }

    // Live reads omit the parent dog (ToDtoWithoutDog); only the deleted list carries it.
    [Fact]
    public async Task GetMedicalRecords_OmitsParentDog()
    {
        var dog = await SeedDog("Parent");
        await SeedMedicalRecord(dog.Id);
        Assert.Null(Assert.Single(await Svc(s => s.GetMedicalRecordsAsync(dog.Id))).Dog);
    }

    [Fact]
    public async Task RestoreMedicalRecord_ReturnsTrue_WhenDogAlive()
    {
        var dog = await SeedDog("Alive");
        var record = await SeedMedicalRecord(dog.Id, deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.RestoreMedicalRecordAsync(record.Id)));
        Assert.Single(await Svc(s => s.GetMedicalRecordsAsync(dog.Id)));
    }

    [Fact]
    public async Task RestoreMedicalRecord_Throws_WhenDogDeleted()
    {
        var dog = await SeedDog("DeletedParent", deletedAt: DateTime.UtcNow);
        var record = await SeedMedicalRecord(dog.Id, deletedAt: DateTime.UtcNow);
        await Assert.ThrowsAsync<DomainRuleViolation>(() => Svc(s => s.RestoreMedicalRecordAsync(record.Id)));
        var direct = await ReadDirectAsync<MedicalRecord>(record.Id);
        Assert.NotNull(direct!.DeletedAt);
    }

    [Fact]
    public async Task RestoreMedicalRecord_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.RestoreMedicalRecordAsync(99999)));
    }

    [Fact]
    public async Task PurgeMedicalRecord_ReturnsTrue_AndGoneFromGetDeleted()
    {
        var dog = await SeedDog("PurgeMedDog");
        var record = await SeedMedicalRecord(dog.Id, "Dr.P", deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.PurgeMedicalRecordAsync(record.Id)));
        Assert.Empty(await Svc(s => s.GetDeletedMedicalRecordsAsync()));
    }

    [Fact]
    public async Task PurgeMedicalRecord_ReturnsFalse_WhenLive()
    {
        var dog = await SeedDog("LiveMedDog");
        var record = await SeedMedicalRecord(dog.Id, "Dr.L");
        Assert.False(await Svc(s => s.PurgeMedicalRecordAsync(record.Id)));
    }
}