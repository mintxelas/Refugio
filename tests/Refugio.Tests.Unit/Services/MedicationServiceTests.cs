using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class MedicationServiceTests : DogAggregateTestBase
{
    private Task<T> Svc<T>(Func<IMedicationService, Task<T>> action) => WithServiceAsync(action);

    [Fact]
    public async Task GetMedications_ReturnsMedications()
    {
        var dog = await SeedDog("Medicated");
        await SeedMedication(dog.Id, "Aspirin");
        var meds = await Svc(s => s.GetMedicationsAsync(dog.Id));
        Assert.Single(meds);
        Assert.Equal("Aspirin", meds[0].Name);
    }

    [Fact]
    public async Task AddMedication_CreatesAndReturns()
    {
        var dog = await SeedDog("Dog2");
        var med = await Svc(s => s.AddMedicationAsync(
            new AddMedication(dog.Id, "Aspirin", "1mg", "Daily", DateTime.UtcNow, null)));
        Assert.NotNull(med);
        Assert.Equal("Aspirin", med.Name);
        Assert.Equal(dog.Id, med.DogId);
        Assert.True(med.IsActive);
        Assert.True(med.Id > 0);
    }

    [Fact]
    public async Task AddMedication_ReturnsNull_WhenDogMissing()
    {
        var med = await Svc(s => s.AddMedicationAsync(
            new AddMedication(99999, "Ghost", "1mg", "Daily", DateTime.UtcNow, null)));
        Assert.Null(med);
    }

    [Fact]
    public async Task UpdateMedication_UpdatesFields_WhenFound()
    {
        var dog = await SeedDog("MedUpd");
        var seeded = await SeedMedication(dog.Id, "Old");
        var med = await Svc(s => s.UpdateMedicationAsync(
            new UpdateMedication(seeded.Id, "New", "2mg", "Weekly", DateTime.UtcNow, null, false)));
        Assert.NotNull(med);
        Assert.Equal("New", med.Name);
        Assert.Equal("2mg", med.Dosage);
        Assert.False(med.IsActive);
    }

    [Fact]
    public async Task DeactivateMedication_ReturnsTrue_WhenFound()
    {
        var dog = await SeedDog("D");
        var med = await SeedMedication(dog.Id);
        Assert.True(await Svc(s => s.DeactivateMedicationAsync(med.Id)));
        var direct = await ReadDirectAsync<Medication>(med.Id);
        Assert.False(direct!.IsActive);
    }

    [Fact]
    public async Task DeactivateMedication_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.DeactivateMedicationAsync(99999)));
    }

    [Fact]
    public async Task DeleteMedication_SoftDeletes_ExcludedFromSubsequentQueries()
    {
        var dog = await SeedDog("D2");
        var med = await SeedMedication(dog.Id);
        await Svc(s => s.DeleteMedicationAsync(med.Id));
        Assert.Empty(await Svc(s => s.GetMedicationsAsync(dog.Id)));
    }

    [Fact]
    public async Task GetDeletedMedications_ReturnsOnlyDeleted()
    {
        var dog = await SeedDog("MedsDog");
        await SeedMedication(dog.Id, "Active");
        await SeedMedication(dog.Id, "OldPill", deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedMedicationsAsync());
        Assert.Single(deleted);
        Assert.Equal("OldPill", deleted[0].Name);
    }

    [Fact]
    public async Task GetDeletedMedication_ReturnsIt_WhenDeleted()
    {
        var dog = await SeedDog("ByIdDog");
        var med = await SeedMedication(dog.Id, "ByIdPill", deletedAt: DateTime.UtcNow);
        Assert.Equal("ByIdPill", (await Svc(s => s.GetDeletedMedicationAsync(med.Id)))!.Name);
    }

    [Fact]
    public async Task RestoreMedication_ReturnsTrue_WhenDogAlive()
    {
        var dog = await SeedDog("AliveMedDog");
        var med = await SeedMedication(dog.Id, deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.RestoreMedicationAsync(med.Id)));
    }

    [Fact]
    public async Task RestoreMedication_Throws_WhenDogDeleted()
    {
        var dog = await SeedDog("DeadMedDog", deletedAt: DateTime.UtcNow);
        var med = await SeedMedication(dog.Id, "OrphanPill", deletedAt: DateTime.UtcNow);
        await Assert.ThrowsAsync<DomainRuleViolation>(() => Svc(s => s.RestoreMedicationAsync(med.Id)));
    }

    [Fact]
    public async Task RestoreMedication_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.RestoreMedicationAsync(99999)));
    }

    [Fact]
    public async Task PurgeMedication_ReturnsTrue_AndGoneFromGetDeleted()
    {
        var dog = await SeedDog("PurgeMedsDog");
        var med = await SeedMedication(dog.Id, "PurgePill", deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.PurgeMedicationAsync(med.Id)));
        Assert.Empty(await Svc(s => s.GetDeletedMedicationsAsync()));
    }
}