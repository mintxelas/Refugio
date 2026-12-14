using Refugio.Application.Commands;
using Refugio.Domain.Common;
using Refugio.Application.Contracts;
using Refugio.Application.Services;
using Refugio.Domain.Entities;
using Refugio.Tests.Helpers;

namespace Refugio.Tests.Services;

public class DogServiceTests : DogAggregateTestBase
{
    private Task<T> Svc<T>(Func<IDogService, Task<T>> action) => WithServiceAsync(action);

    // ── Dogs ───────────────────────────────────────────────────

    [Fact]
    public async Task GetDogs_ReturnsEmptyList_WhenNoneExist()
    {
        var dogs = await Svc(s => s.GetDogsAsync());
        Assert.Empty(dogs);
    }

    [Fact]
    public async Task GetDogs_ReturnsAll_WhenDogsExist()
    {
        await SeedDog("Rex");
        await SeedDog("Buddy", "Poodle");
        var dogs = await Svc(s => s.GetDogsAsync());
        Assert.Equal(2, dogs.Count);
    }

    [Fact]
    public async Task GetDogs_FiltersByName_Search()
    {
        await SeedDog("Rex");
        await SeedDog("Buddy", "Poodle");
        var dogs = await Svc(s => s.GetDogsAsync("Rex"));
        Assert.Single(dogs);
        Assert.Equal("Rex", dogs[0].Name);
    }

    [Fact]
    public async Task GetDogs_FiltersByBreed_Search()
    {
        await SeedDog("Rex", "Labrador");
        await SeedDog("Buddy", "Poodle");
        var dogs = await Svc(s => s.GetDogsAsync("Poodle"));
        Assert.Single(dogs);
        Assert.Equal("Buddy", dogs[0].Name);
    }

    [Fact]
    public async Task GetDogs_FiltersByStatus()
    {
        await SeedDog("Available", status: DogStatus.Available);
        await SeedDog("Adopted", status: DogStatus.Adopted);
        var dogs = await Svc(s => s.GetDogsAsync(status: DogStatus.Available));
        Assert.Single(dogs);
        Assert.Equal("Available", dogs[0].Name);
    }

    [Fact]
    public async Task GetDogsPaged_ReturnsRequestedPage_WithTotals()
    {
        for (var i = 1; i <= 7; i++) await SeedDog($"Dog{i:D2}");
        var page = await Svc(s => s.GetDogsPagedAsync(null, null, page: 2, pageSize: 3));
        Assert.Equal(7, page.TotalCount);
        Assert.Equal(3, page.Items.Count);
        Assert.Equal(2, page.PageNumber);
        Assert.Equal("Dog04", page.Items[0].Name);
    }

    // F26: page 0 behaves as page 1; page size is clamped to 1..100.
    [Theory]
    [InlineData(0, 3, 1, 3)]
    [InlineData(-4, 3, 1, 3)]
    [InlineData(1, 0, 1, 1)]
    [InlineData(1, 1000, 1, 100)]
    public async Task GetDogsPaged_ClampsPageAndPageSize(int page, int pageSize, int expectedPage, int expectedSize)
    {
        for (var i = 1; i <= 4; i++) await SeedDog($"Dog{i:D2}");
        var result = await Svc(s => s.GetDogsPagedAsync(null, null, page, pageSize));
        Assert.Equal(expectedPage, result.PageNumber);
        Assert.Equal(expectedSize, result.PageSize);
        Assert.Equal("Dog01", result.Items[0].Name);
    }

    [Fact]
    public async Task GetDog_ReturnsDog_WhenFound()
    {
        var seeded = await SeedDog("Max", "Husky");
        var dog = await Svc(s => s.GetDogAsync(seeded.Id));
        Assert.NotNull(dog);
        Assert.Equal("Max", dog.Name);
    }

    [Fact]
    public async Task GetDog_IncludesMedicalHistory()
    {
        var seeded = await SeedDog("Sick");
        await SeedMedicalRecord(seeded.Id, "Dr. House");
        await SeedMedication(seeded.Id, "Aspirin");
        var dog = await Svc(s => s.GetDogAsync(seeded.Id));
        Assert.NotNull(dog);
        Assert.Single(dog.MedicalRecords!);
        Assert.Single(dog.Medications!);
    }

    [Fact]
    public async Task CheckInDog_CreatesAndReturns()
    {
        var dog = await Svc(s => s.CheckInDogAsync(new CheckInDog("Bella", "Beagle", 18, "Female", 10.5m, null, null, null, DateTime.UtcNow)));
        Assert.Equal("Bella", dog.Name);
        Assert.Equal("Beagle", dog.Breed);
        Assert.True(dog.Id > 0);
        Assert.Equal(DogStatus.Available, dog.Status);
    }

    [Fact]
    public async Task CheckInDog_PersistsAllFields()
    {
        var dog = await Svc(s => s.CheckInDogAsync(
            new CheckInDog("Rocky", "Bulldog", 24, "Male", 20m, "http://photo.jpg", "friendly,calm", "needs exercise", DateTime.UtcNow)));
        Assert.Equal("Rocky", dog.Name);
        Assert.Equal("Bulldog", dog.Breed);
        Assert.Equal(24, dog.AgeMonths);
        Assert.Equal("Male", dog.Gender);
        Assert.Equal(20m, dog.WeightKg);
        Assert.Equal("http://photo.jpg", dog.PhotoUrl);
        Assert.Equal("friendly,calm", dog.Traits);
        Assert.Equal("needs exercise", dog.Notes);
    }

    [Fact]
    public async Task CheckInDog_PersistsArrivalDate()
    {
        var arrival = new DateTime(2025, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var dog = await Svc(s => s.CheckInDogAsync(
            new CheckInDog("Dater", "Lab", 6, "Male", 8m, null, null, null, arrival)));
        Assert.Equal(arrival, dog.ArrivalDate);
    }

    [Fact]
    public async Task UpdateDog_UpdatesArrivalDate()
    {
        var seeded = await SeedDog("DateEdit");
        var newArrival = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var dog = await Svc(s => s.UpdateDogAsync(
            new UpdateDog(seeded.Id, seeded.Name, seeded.Breed, seeded.AgeMonths,
                seeded.Gender, seeded.Status, seeded.WeightKg, null, null, newArrival)));
        Assert.NotNull(dog);
        Assert.Equal(newArrival, dog.ArrivalDate);
    }

    [Fact]
    public async Task UpdateDog_UpdatesDog_WhenFound()
    {
        var seeded = await SeedDog("Old");
        var dog = await Svc(s => s.UpdateDogAsync(
            new UpdateDog(seeded.Id, "New", "Husky", 24, "M", DogStatus.Adopted, 30m, null, null, DateTime.UtcNow)));
        Assert.NotNull(dog);
        Assert.Equal("New", dog.Name);
        Assert.Equal(DogStatus.Adopted, dog.Status);
        Assert.Equal(30m, dog.WeightKg);
    }

    [Fact]
    public async Task UpdateDog_ReturnsNull_WhenNotFound()
    {
        var dog = await Svc(s => s.UpdateDogAsync(
            new UpdateDog(99999, "X", "Y", 1, "M", DogStatus.Available, 1m, null, null, DateTime.UtcNow)));
        Assert.Null(dog);
    }

    [Fact]
    public async Task DeleteDog_ReturnsTrue_WhenFound()
    {
        var seeded = await SeedDog("ToDelete");
        Assert.True(await Svc(s => s.DeleteDogAsync(seeded.Id)));
    }

    [Fact]
    public async Task DeleteDog_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.DeleteDogAsync(99999)));
    }

    [Fact]
    public async Task DeleteDog_SoftDeletes_ExcludedFromSubsequentQueries()
    {
        var seeded = await SeedDog("GoneGirl");
        await Svc(s => s.DeleteDogAsync(seeded.Id));
        var dogs = await Svc(s => s.GetDogsAsync());
        Assert.Empty(dogs);
        var direct = await ReadDirectAsync<Dog>(seeded.Id);
        Assert.NotNull(direct!.DeletedAt);
    }

    // ── Deleted dogs / restore / purge ─────────────────────────

    [Fact]
    public async Task GetDeletedDogs_ReturnsEmpty_WhenNoneDeleted()
    {
        await SeedDog("Alive");
        Assert.Empty(await Svc(s => s.GetDeletedDogsAsync()));
    }

    [Fact]
    public async Task GetDeletedDogs_ReturnsOnlyDeleted()
    {
        await SeedDog("Active");
        await SeedDog("Gone", deletedAt: DateTime.UtcNow);
        var deleted = await Svc(s => s.GetDeletedDogsAsync());
        Assert.Single(deleted);
        Assert.Equal("Gone", deleted[0].Name);
    }

    [Fact]
    public async Task RestoreDog_ReturnsTrue_AndAppearsInActiveQuery()
    {
        var seeded = await SeedDog("Revive", deletedAt: DateTime.UtcNow);
        Assert.True(await Svc(s => s.RestoreDogAsync(seeded.Id)));
        var dog = await Svc(s => s.GetDogAsync(seeded.Id));
        Assert.NotNull(dog);
        Assert.Null(dog.DeletedAt);
    }

    [Fact]
    public async Task RestoreDog_ReturnsFalse_WhenNotFound()
    {
        Assert.False(await Svc(s => s.RestoreDogAsync(99999)));
    }

    [Fact]
    public async Task PurgeDog_ReturnsPhotoUrls_AndRecordGoneFromGetDeleted()
    {
        var seeded = await SeedDog("Purge", deletedAt: DateTime.UtcNow);
        Assert.NotNull(await Svc(s => s.PurgeDogAsync(seeded.Id)));
        Assert.Empty(await Svc(s => s.GetDeletedDogsAsync()));
        Assert.Null(await ReadDirectAsync<Dog>(seeded.Id));
    }

    [Fact]
    public async Task PurgeDog_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.PurgeDogAsync(99999)));
    }

    [Fact]
    public async Task PurgeDog_ReturnsNull_WhenRecordIsLive()
    {
        var seeded = await SeedDog("LiveDog");
        Assert.Null(await Svc(s => s.PurgeDogAsync(seeded.Id)));
        Assert.NotNull(await Svc(s => s.GetDogAsync(seeded.Id)));
    }

    [Fact]
    public async Task GetDeletedDog_ReturnsDog_WhenDeleted()
    {
        var seeded = await SeedDog("ByIdDeleted", "Poodle", deletedAt: DateTime.UtcNow);
        var dog = await Svc(s => s.GetDeletedDogAsync(seeded.Id));
        Assert.NotNull(dog);
        Assert.Equal("ByIdDeleted", dog.Name);
    }

    [Fact]
    public async Task GetDeletedDog_ReturnsNull_WhenLive()
    {
        var seeded = await SeedDog("StillAlive");
        Assert.Null(await Svc(s => s.GetDeletedDogAsync(seeded.Id)));
    }

    [Fact]
    public async Task GetDeletedDog_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.GetDeletedDogAsync(99999)));
    }

    // ── Photo gallery ──────────────────────────────────────────

    [Fact]
    public async Task AddDogPhoto_FirstPhoto_BecomesDefault_AndSetsDogPhotoUrl()
    {
        var dog = await SeedDog("Gallery1");
        var photo = await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/a.jpg"));
        Assert.NotNull(photo);
        Assert.True(photo.IsDefault);
        var refreshed = await Svc(s => s.GetDogAsync(dog.Id));
        Assert.Equal("/dogs/a.jpg", refreshed!.PhotoUrl);
    }

    [Fact]
    public async Task AddDogPhoto_SecondPhoto_NotDefault()
    {
        var dog = await SeedDog("Gallery2");
        await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/a.jpg"));
        var second = await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/b.jpg"));
        Assert.False(second!.IsDefault);
        var photos = await Svc(s => s.GetDogPhotosAsync(dog.Id));
        Assert.Equal(2, photos.Count);
        Assert.Single(photos, p => p.IsDefault);
    }

    [Fact]
    public async Task AddDogPhoto_ReturnsNull_WhenDogMissing()
    {
        Assert.Null(await Svc(s => s.AddDogPhotoAsync(99999, "/dogs/x.jpg")));
    }

    [Fact]
    public async Task SetDefaultDogPhoto_SwitchesDefault_AndUpdatesDogPhotoUrl()
    {
        var dog = await SeedDog("Gallery3");
        await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/a.jpg"));
        var second = await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/b.jpg"));

        Assert.True(await Svc(s => s.SetDefaultDogPhotoAsync(second!.Id)));

        var photos = await Svc(s => s.GetDogPhotosAsync(dog.Id));
        Assert.True(photos.Single(p => p.Id == second!.Id).IsDefault);
        Assert.Single(photos, p => p.IsDefault);
        var refreshed = await Svc(s => s.GetDogAsync(dog.Id));
        Assert.Equal("/dogs/b.jpg", refreshed!.PhotoUrl);
    }

    [Fact]
    public async Task SetDefaultDogPhoto_ReturnsFalse_WhenPhotoNotFound()
    {
        // Missing photos return false/null like every other service method — never throw.
        Assert.False(await Svc(s => s.SetDefaultDogPhotoAsync(99999)));
    }

    [Fact]
    public async Task RemoveDogPhoto_PromotesAnotherPhoto_WhenDefaultDeleted()
    {
        var dog = await SeedDog("Gallery4");
        var first = await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/a.jpg"));
        await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/b.jpg"));

        var deletedUrl = await Svc(s => s.RemoveDogPhotoAsync(first!.Id));
        Assert.Equal("/dogs/a.jpg", deletedUrl);

        var photos = await Svc(s => s.GetDogPhotosAsync(dog.Id));
        Assert.Single(photos);
        Assert.True(photos[0].IsDefault);
        var refreshed = await Svc(s => s.GetDogAsync(dog.Id));
        Assert.Equal("/dogs/b.jpg", refreshed!.PhotoUrl);
    }

    [Fact]
    public async Task RemoveDogPhoto_LastPhoto_ClearsDogPhotoUrl()
    {
        var dog = await SeedDog("Gallery5");
        var only = await Svc(s => s.AddDogPhotoAsync(dog.Id, "/dogs/a.jpg"));

        var deletedUrl = await Svc(s => s.RemoveDogPhotoAsync(only!.Id));
        Assert.Equal("/dogs/a.jpg", deletedUrl);

        Assert.Empty(await Svc(s => s.GetDogPhotosAsync(dog.Id)));
        var refreshed = await Svc(s => s.GetDogAsync(dog.Id));
        Assert.Null(refreshed!.PhotoUrl);
    }

    [Fact]
    public async Task RemoveDogPhoto_ReturnsNull_WhenNotFound()
    {
        Assert.Null(await Svc(s => s.RemoveDogPhotoAsync(99999)));
    }

    private Task<Adoption> SeedAdoptionFor(int dogId, DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var adoption = Adoption.Submit(dogId, "Ana", null, null, AdoptionType.Adoption, null);
            adoption.DeletedAt = deletedAt;
            db.Adoptions.Add(adoption);
            return adoption;
        });

    [Theory]
    [InlineData("adoption")]
    [InlineData("medical record")]
    [InlineData("medication")]
    public async Task DeleteDog_Throws_WhenDogHasALiveDependent(string dependent)
    {
        var dog = await SeedDog("Busy");
        switch (dependent)
        {
            case "adoption": await SeedAdoptionFor(dog.Id); break;
            case "medical record": await SeedMedicalRecord(dog.Id); break;
            default: await SeedMedication(dog.Id); break;
        }

        await Assert.ThrowsAsync<DomainRuleViolation>(() => Svc(s => s.DeleteDogAsync(dog.Id)));
        Assert.Null((await ReadDirectAsync<Dog>(dog.Id))!.DeletedAt);
    }

    [Fact]
    public async Task DeleteDog_Succeeds_WithOnlyPhotos()
    {
        var dog = await SeedDog("Photogenic");
        await SeedAsync(db => { var p = DogPhoto.Create(dog.Id, "/photos/a.jpg"); db.DogPhotos.Add(p); return p; });

        Assert.True(await Svc(s => s.DeleteDogAsync(dog.Id)));
    }

    [Fact]
    public async Task DeleteDog_Succeeds_OnceDependentsAreSoftDeleted()
    {
        var dog = await SeedDog("Cleared");
        await SeedAdoptionFor(dog.Id, deletedAt: DateTime.UtcNow);
        await SeedMedicalRecord(dog.Id, deletedAt: DateTime.UtcNow);
        await SeedMedication(dog.Id, deletedAt: DateTime.UtcNow);

        Assert.True(await Svc(s => s.DeleteDogAsync(dog.Id)));
    }

    [Fact]
    public async Task UpdateDog_KeepsPhotoUrl()
    {
        var dog = await SeedDog("Pictured", photoUrl: "/photos/main.jpg");

        await Svc(s => s.UpdateDogAsync(new UpdateDog(
            dog.Id, "Renamed", "Lab", 12, "M", DogStatus.Available, 10m, null, null, DateTime.UtcNow)));

        Assert.Equal("/photos/main.jpg", (await ReadDirectAsync<Dog>(dog.Id))!.PhotoUrl);
    }

    [Fact]
    public async Task PurgeDog_ReturnsDogPhotoAndMainPhotoUrls()
    {
        var dog = await SeedDog("Everything", deletedAt: DateTime.UtcNow, photoUrl: "/photos/main.jpg");
        await SeedAsync(db =>
        {
            db.DogPhotos.Add(DogPhoto.Create(dog.Id, "/photos/dog.jpg"));
            return dog;
        });

        var urls = await Svc(s => s.PurgeDogAsync(dog.Id));

        Assert.Equivalent(new[] { "/photos/main.jpg", "/photos/dog.jpg" }, urls);
    }
}
