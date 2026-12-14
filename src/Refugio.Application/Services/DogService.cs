using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>
/// Use cases for the Dog aggregate: the dog itself and its photo gallery. Medical records
/// and medications live in <see cref="IMedicalRecordService"/> and <see cref="IMedicationService"/>.
/// </summary>
public interface IDogService
{
    Task<List<DogDto>> GetDogsAsync(string? search = null, DogStatus? status = null);
    Task<Page<DogDto>> GetDogsPagedAsync(string? search, DogStatus? status, int page, int pageSize = 20);
    Task<DogDto?> GetDogAsync(int id);
    Task<bool> DogIsLiveAsync(int id);
    Task<DogDto> CheckInDogAsync(CheckInDog command);
    Task<DogDto?> UpdateDogAsync(UpdateDog command);
    Task<bool> DeleteDogAsync(int id);
    Task<bool> RestoreDogAsync(int id);
    /// <summary>Purges a deleted dog and its Dependents and Parts; returns the photo URLs whose files must go, or null.</summary>
    Task<List<string>?> PurgeDogAsync(int id);
    Task<List<DogDto>> GetDeletedDogsAsync();
    Task<DogDto?> GetDeletedDogAsync(int id);

    Task<List<DogPhotoDto>> GetDogPhotosAsync(int dogId);
    Task<DogPhotoDto?> AddDogPhotoAsync(int dogId, string url);
    Task<bool> SetDefaultDogPhotoAsync(int photoId);
    Task<string?> RemoveDogPhotoAsync(int photoId);
}

/// <summary>Use cases for the Dog aggregate (dogs and photo gallery).</summary>
public class DogService(
    IDogRepository dogs, IAdoptionRepository adoptions,
    IMedicalRecordRepository medicalRecords, IMedicationRepository medications,
    IUnitOfWork unitOfWork) : ShelterServiceBase(unitOfWork), IDogService
{
    public async Task<List<DogDto>> GetDogsAsync(string? search = null, DogStatus? status = null)
        => (await dogs.SearchAsync(search, status)).Select(d => d.ToDto()).ToList();

    public async Task<Page<DogDto>> GetDogsPagedAsync(string? search, DogStatus? status, int page, int pageSize = 20)
        => (await dogs.SearchPagedAsync(search, status, page, pageSize)).ToDto(d => d.ToDto());

    public async Task<DogDto?> GetDogAsync(int id)
        => (await dogs.GetWithMedicalHistoryAsync(id))?.ToDto();

    public Task<bool> DogIsLiveAsync(int id) => dogs.IsLiveAsync(id);

    public async Task<DogDto> CheckInDogAsync(CheckInDog command)
    {
        var dog = Dog.CheckIn(
            command.Name, command.Breed, command.AgeMonths, command.Gender, command.WeightKg,
            command.PhotoUrl, command.Traits, command.Notes, arrivalDate: command.ArrivalDate);
        dogs.Add(dog);
        await UnitOfWork.SaveChangesAsync();
        return dog.ToDto();
    }

    public async Task<DogDto?> UpdateDogAsync(UpdateDog command)
    {
        var dog = await dogs.GetAsync(command.Id);
        if (dog is null) return null;
        dog.UpdateDetails(
            command.Name, command.Breed, command.AgeMonths, command.Gender, command.Status,
            command.WeightKg, command.Traits, command.Notes, command.ArrivalDate);
        await UnitOfWork.SaveChangesAsync();
        return dog.ToDto();
    }

    /// <summary>Delete dependents first: a dog with live adoptions, medical records or medications is refused.</summary>
    public Task<bool> DeleteDogAsync(int id)
        => SoftDeleteAsync(() => dogs.GetAsync(id), dogs.Remove, d => EnsureNoLiveDependentsAsync(d.Id));

    private async Task EnsureNoLiveDependentsAsync(int dogId)
    {
        if (await adoptions.AnyForDogAsync(dogId)
            || await medicalRecords.AnyForDogAsync(dogId)
            || await medications.AnyForDogAsync(dogId))
            throw new DomainRuleViolation($"Dog {dogId} still has adoptions, medical records or medications. Delete them first.");
    }

    public Task<bool> RestoreDogAsync(int id) => RestoreAsync(() => dogs.GetDeletedByIdAsync(id));

    /// <summary>
    /// The database cascades the purge to the dog's photos, medical records, medications and
    /// adoptions. The caller removes the returned files.
    /// </summary>
    public async Task<List<string>?> PurgeDogAsync(int id)
    {
        var dog = await dogs.GetDeletedByIdAsync(id);
        if (dog is null) return null;
        var urls = await dogs.GetPhotoUrlsAsync(id);
        dogs.RemovePermanently(dog);
        await UnitOfWork.SaveChangesAsync();
        return urls;
    }

    public async Task<List<DogDto>> GetDeletedDogsAsync()
        => (await dogs.GetDeletedAsync()).Select(d => d.ToDto()).ToList();

    public async Task<DogDto?> GetDeletedDogAsync(int id)
        => (await dogs.GetDeletedByIdAsync(id))?.ToDto();

    // --- Photos ---

    public async Task<List<DogPhotoDto>> GetDogPhotosAsync(int dogId)
        => (await dogs.GetPhotosAsync(dogId)).Select(p => p.ToDto()).ToList();

    public async Task<DogPhotoDto?> AddDogPhotoAsync(int dogId, string url)
    {
        var dog = await dogs.GetWithPhotosAsync(dogId);
        if (dog is null) return null;
        var photo = dog.AddPhoto(url);
        await UnitOfWork.SaveChangesAsync();
        return photo.ToDto();
    }

    public async Task<bool> SetDefaultDogPhotoAsync(int photoId)
    {
        var dog = await dogs.GetWithPhotoAsync(photoId);
        var photo = dog?.Photos.SingleOrDefault(p => p.Id == photoId);
        if (dog is null || photo is null) return false;
        dog.MakeDefault(photo);
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>Hard-deletes the photo row; returns its URL so the caller can remove the file.</summary>
    public async Task<string?> RemoveDogPhotoAsync(int photoId)
    {
        var dog = await dogs.GetWithPhotoAsync(photoId);
        var photo = dog?.Photos.SingleOrDefault(p => p.Id == photoId);
        if (dog is null || photo is null) return null;
        dog.RemovePhoto(photo);
        dogs.RemovePhotoPermanently(photo);
        await UnitOfWork.SaveChangesAsync();
        return photo.Url;
    }
}