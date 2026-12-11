using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Domain.Repositories;

/// <summary>
/// Repository for the Dog aggregate. Its Parts (photos) and its Dependents' medical side
/// (medical records, medications) are reached through here — they have no repository of their own.
/// </summary>
public interface IDogRepository : ISoftDeleteRepository<Dog>
{
    Task<List<Dog>> SearchAsync(string? search, DogStatus? status);
    Task<Page<Dog>> SearchPagedAsync(string? search, DogStatus? status, int page, int pageSize);
    Task<Dog?> GetWithMedicalHistoryAsync(int id);
    /// <summary>True when the dog exists and is Live (not soft-deleted). A missing parent is a 400 for its Dependents and a 404 on its own route.</summary>
    Task<bool> IsLiveAsync(int dogId);
    /// <summary>Whether the dog still has live medical records or medications.</summary>
    Task<bool> HasLiveMedicalDependentsAsync(int dogId);
    /// <summary>The Default photo URL and every gallery photo URL of the dog, deleted rows included.</summary>
    Task<List<string>> GetPhotoUrlsAsync(int dogId);

    // Photos
    Task<List<DogPhoto>> GetPhotosAsync(int dogId);
    /// <summary>The live dog with its gallery, tracked. The Dog owns the Default photo rule.</summary>
    Task<Dog?> GetWithPhotosAsync(int dogId);
    /// <summary>The live dog that owns the photo, with its whole gallery, tracked.</summary>
    Task<Dog?> GetWithPhotoAsync(int photoId);
    /// <summary>Marks the photo for a real delete (no trash); the Dog has already updated its Default photo.</summary>
    void RemovePhotoPermanently(DogPhoto photo);

    // Medical records
    Task<List<MedicalRecord>> GetMedicalRecordsAsync(int dogId);
    Task<MedicalRecord?> GetMedicalRecordAsync(int id);
    void AddMedicalRecord(MedicalRecord record);
    void RemoveMedicalRecord(MedicalRecord record);
    void RemoveMedicalRecordPermanently(MedicalRecord record);
    Task<List<MedicalRecord>> GetDeletedMedicalRecordsAsync();
    Task<MedicalRecord?> GetDeletedMedicalRecordByIdAsync(int id);

    // Medications
    Task<List<Medication>> GetMedicationsAsync(int dogId);
    Task<Medication?> GetMedicationAsync(int id);
    void AddMedication(Medication medication);
    void RemoveMedication(Medication medication);
    void RemoveMedicationPermanently(Medication medication);
    Task<List<Medication>> GetDeletedMedicationsAsync();
    Task<Medication?> GetDeletedMedicationByIdAsync(int id);
}
