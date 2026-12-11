using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

public interface IDogService
{
    Task<List<DogDto>> GetDogsAsync(string? search = null, DogStatus? status = null);
    Task<Page<DogDto>> GetDogsPagedAsync(string? search, DogStatus? status, int page, int pageSize = 20);
    Task<DogDto?> GetDogAsync(int id);
    Task<bool> DogExistsAsync(int id);
    Task<DogDto> CheckInDogAsync(CreateDogRequest request);
    Task<DogDto?> UpdateDogAsync(UpdateDogRequest request);
    Task<bool> DeleteDogAsync(int id);
    Task<bool> RestoreDogAsync(int id);
    /// <summary>Purges a deleted dog and its children; returns the photo URLs whose files must go, or null.</summary>
    Task<List<string>?> PurgeDogAsync(int id);
    Task<List<DogDto>> GetDeletedDogsAsync();
    Task<DogDto?> GetDeletedDogAsync(int id);

    Task<bool> SetDogPhotoAsync(int id, string? photoUrl);
    Task<List<DogPhotoDto>> GetDogPhotosAsync(int dogId);
    Task<DogPhotoDto?> AddDogPhotoAsync(int dogId, string url);
    Task<bool> SetDefaultDogPhotoAsync(int photoId);
    Task<string?> RemoveDogPhotoAsync(int photoId);

    Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId);
    Task<MedicalRecordDto?> GetMedicalRecordAsync(int id);
    Task<MedicalRecordDto?> AddMedicalRecordAsync(CreateMedicalRecordRequest request);
    Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecordRequest request);
    Task<bool> DeleteMedicalRecordAsync(int id);
    Task<bool> RestoreMedicalRecordAsync(int id);
    Task<bool> PurgeMedicalRecordAsync(int id);
    Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync();
    Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id);

    Task<List<MedicationDto>> GetMedicationsAsync(int dogId);
    Task<MedicationDto?> GetMedicationAsync(int id);
    Task<MedicationDto?> AddMedicationAsync(CreateMedicationRequest request);
    Task<MedicationDto?> UpdateMedicationAsync(UpdateMedicationRequest request);
    Task<bool> DeactivateMedicationAsync(int id);
    Task<bool> DeleteMedicationAsync(int id);
    Task<bool> RestoreMedicationAsync(int id);
    Task<bool> PurgeMedicationAsync(int id);
    Task<List<MedicationDto>> GetDeletedMedicationsAsync();
    Task<MedicationDto?> GetDeletedMedicationAsync(int id);
}

/// <summary>Use cases for the Dog aggregate (dogs, medical records, medications, photo gallery).</summary>
public class DogService(IDogRepository dogs, IAdoptionRepository adoptions, IUnitOfWork unitOfWork) : ShelterServiceBase(unitOfWork), IDogService
{
    public async Task<List<DogDto>> GetDogsAsync(string? search = null, DogStatus? status = null)
        => (await dogs.SearchAsync(search, status)).Select(d => d.ToDto()).ToList();

    public async Task<Page<DogDto>> GetDogsPagedAsync(string? search, DogStatus? status, int page, int pageSize = 20)
        => (await dogs.SearchPagedAsync(search, status, page, pageSize)).ToDto(d => d.ToDto());

    public async Task<DogDto?> GetDogAsync(int id)
        => (await dogs.GetWithMedicalHistoryAsync(id))?.ToDto();

    public Task<bool> DogExistsAsync(int id) => dogs.ExistsAsync(id);

    public async Task<DogDto> CheckInDogAsync(CreateDogRequest request)
    {
        var dog = Dog.CheckIn(
            request.Name, request.Breed, request.AgeMonths, request.Gender, request.WeightKg,
            request.PhotoUrl, request.Traits, request.Notes, arrivalDate: request.ArrivalDate);
        dogs.Add(dog);
        await UnitOfWork.SaveChangesAsync();
        return dog.ToDto();
    }

    public async Task<DogDto?> UpdateDogAsync(UpdateDogRequest request)
    {
        var dog = await dogs.GetAsync(request.Id);
        if (dog is null) return null;
        dog.UpdateDetails(
            request.Name, request.Breed, request.AgeMonths, request.Gender, request.Status,
            request.WeightKg, request.Traits, request.Notes, request.ArrivalDate);
        await UnitOfWork.SaveChangesAsync();
        return dog.ToDto();
    }

    /// <summary>Delete dependents first: a dog with live adoptions, medical records or medications is refused.</summary>
    public Task<bool> DeleteDogAsync(int id)
        => SoftDeleteAsync(() => dogs.GetAsync(id), dogs.Remove, d => EnsureNoLiveDependentsAsync(d.Id));

    private async Task EnsureNoLiveDependentsAsync(int dogId)
    {
        if (await adoptions.AnyForDogAsync(dogId) || await dogs.HasLiveMedicalDependentsAsync(dogId))
            throw new DomainRuleViolation($"Dog {dogId} still has adoptions, medical records or medications. Delete them first.");
    }

    public Task<bool> RestoreDogAsync(int id) => RestoreAsync(() => dogs.GetDeletedByIdAsync(id));

    /// <summary>
    /// The database cascades the purge to the dog's photos, medical records, medications and
    /// adoptions (with their photos). The caller removes the returned files.
    /// </summary>
    public async Task<List<string>?> PurgeDogAsync(int id)
    {
        var dog = await dogs.GetDeletedByIdAsync(id);
        if (dog is null) return null;
        var urls = (await dogs.GetPhotoUrlsAsync(id)).Concat(await adoptions.GetPhotoUrlsForDogAsync(id)).Distinct().ToList();
        dogs.RemovePermanently(dog);
        await UnitOfWork.SaveChangesAsync();
        return urls;
    }

    public async Task<List<DogDto>> GetDeletedDogsAsync()
        => (await dogs.GetDeletedAsync()).Select(d => d.ToDto()).ToList();

    public async Task<DogDto?> GetDeletedDogAsync(int id)
        => (await dogs.GetDeletedByIdAsync(id))?.ToDto();

    // --- Photos ---

    public async Task<bool> SetDogPhotoAsync(int id, string? photoUrl)
    {
        var dog = await dogs.GetAsync(id);
        if (dog is null) return false;
        dog.SetPhotoUrl(photoUrl);
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<List<DogPhotoDto>> GetDogPhotosAsync(int dogId)
        => (await dogs.GetPhotosAsync(dogId)).Select(p => p.ToDto()).ToList();

    public async Task<DogPhotoDto?> AddDogPhotoAsync(int dogId, string url)
    {
        var dog = await dogs.GetAsync(dogId);
        if (dog is null) return null;
        var isFirst = !await dogs.HasPhotosAsync(dogId);
        var photo = DogPhoto.Create(dogId, url, isDefault: isFirst);
        dogs.AddPhoto(photo);
        if (isFirst) dog.SetPhotoUrl(url);
        await UnitOfWork.SaveChangesAsync();
        return photo.ToDto();
    }

    public async Task<bool> SetDefaultDogPhotoAsync(int photoId)
    {
        var photo = await dogs.GetPhotoAsync(photoId);
        if (photo is null) return false;
        var siblings = await dogs.GetPhotosAsync(photo.DogId);
        foreach (var sibling in siblings) sibling.SetDefault(sibling.Id == photo.Id);
        var dog = await dogs.GetAsync(photo.DogId);
        dog?.SetPhotoUrl(photo.Url);
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    /// <summary>Hard-deletes the photo row; returns its URL so the caller can remove the file.</summary>
    public async Task<string?> RemoveDogPhotoAsync(int photoId)
    {
        var photo = await dogs.GetPhotoAsync(photoId);
        if (photo is null) return null;
        var url = photo.Url;
        dogs.RemovePhotoPermanently(photo);
        if (photo.IsDefault)
        {
            // Promote the next most-recent remaining photo (if any) to default, in the same save.
            var next = await dogs.GetLatestPhotoAsync(photo.DogId, exceptPhotoId: photo.Id);
            next?.SetDefault(true);
            (await dogs.GetAsync(photo.DogId))?.SetPhotoUrl(next?.Url);
        }
        await UnitOfWork.SaveChangesAsync();
        return url;
    }

    // --- Medical records ---

    public async Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId)
        => (await dogs.GetMedicalRecordsAsync(dogId)).Select(r => r.ToDto(includeDog: false)).ToList();

    public async Task<MedicalRecordDto?> GetMedicalRecordAsync(int id)
        => (await dogs.GetMedicalRecordAsync(id))?.ToDto(includeDog: false);

    public async Task<MedicalRecordDto?> AddMedicalRecordAsync(CreateMedicalRecordRequest request)
    {
        if (!await dogs.ExistsAsync(request.DogId)) return null;
        var record = MedicalRecord.Create(
            request.DogId, request.VetName, request.Diagnosis, request.Treatment,
            request.Notes, request.NextVisitDate, request.VisitDate);
        dogs.AddMedicalRecord(record);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDto(includeDog: false);
    }

    public async Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecordRequest request)
    {
        var record = await dogs.GetMedicalRecordAsync(request.Id);
        if (record is null) return null;
        record.Update(request.VetName, request.Diagnosis, request.Treatment,
            request.Notes, request.VisitDate, request.NextVisitDate);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDto(includeDog: false);
    }

    public Task<bool> DeleteMedicalRecordAsync(int id)
        => SoftDeleteAsync(() => dogs.GetMedicalRecordAsync(id), dogs.RemoveMedicalRecord);

    /// <summary>A medical record may only be restored while its parent dog is still alive.</summary>
    public Task<bool> RestoreMedicalRecordAsync(int id)
        => RestoreAsync(() => dogs.GetDeletedMedicalRecordByIdAsync(id),
            r => EnsureAsync(dogs.ExistsAsync(r.DogId), $"Medical record {r.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicalRecordAsync(int id)
        => PurgeAsync(() => dogs.GetDeletedMedicalRecordByIdAsync(id), dogs.RemoveMedicalRecordPermanently);

    public async Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync()
        => (await dogs.GetDeletedMedicalRecordsAsync()).Select(r => r.ToDto()).ToList();

    public async Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id)
        => (await dogs.GetDeletedMedicalRecordByIdAsync(id))?.ToDto();

    // --- Medications ---

    public async Task<List<MedicationDto>> GetMedicationsAsync(int dogId)
        => (await dogs.GetMedicationsAsync(dogId)).Select(m => m.ToDto(includeDog: false)).ToList();

    public async Task<MedicationDto?> GetMedicationAsync(int id)
        => (await dogs.GetMedicationAsync(id))?.ToDto(includeDog: false);

    public async Task<MedicationDto?> AddMedicationAsync(CreateMedicationRequest request)
    {
        if (!await dogs.ExistsAsync(request.DogId)) return null;
        var medication = Medication.Create(
            request.DogId, request.Name, request.Dosage, request.Frequency,
            request.StartDate, request.EndDate);
        dogs.AddMedication(medication);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDto(includeDog: false);
    }

    public async Task<MedicationDto?> UpdateMedicationAsync(UpdateMedicationRequest request)
    {
        var medication = await dogs.GetMedicationAsync(request.Id);
        if (medication is null) return null;
        medication.Update(request.Name, request.Dosage, request.Frequency,
            request.StartDate, request.EndDate, request.IsActive);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDto(includeDog: false);
    }

    public async Task<bool> DeactivateMedicationAsync(int id)
    {
        var medication = await dogs.GetMedicationAsync(id);
        if (medication is null) return false;
        medication.Deactivate();
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    public Task<bool> DeleteMedicationAsync(int id)
        => SoftDeleteAsync(() => dogs.GetMedicationAsync(id), dogs.RemoveMedication);

    /// <summary>Same parent-dog liveness rule as medical records.</summary>
    public Task<bool> RestoreMedicationAsync(int id)
        => RestoreAsync(() => dogs.GetDeletedMedicationByIdAsync(id),
            m => EnsureAsync(dogs.ExistsAsync(m.DogId), $"Medication {m.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicationAsync(int id)
        => PurgeAsync(() => dogs.GetDeletedMedicationByIdAsync(id), dogs.RemoveMedicationPermanently);

    public async Task<List<MedicationDto>> GetDeletedMedicationsAsync()
        => (await dogs.GetDeletedMedicationsAsync()).Select(m => m.ToDto()).ToList();

    public async Task<MedicationDto?> GetDeletedMedicationAsync(int id)
        => (await dogs.GetDeletedMedicationByIdAsync(id))?.ToDto();
}
