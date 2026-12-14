using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>Dog aggregate and its Dependents (medical records, medications) → DTO.</summary>
public static class DogMapping
{
    public static DogDto ToDto(this Dog dog) => new(
        dog.Id, dog.Name, dog.Breed, dog.AgeMonths, dog.Gender, dog.Status,
        dog.PhotoUrl, dog.Traits, dog.Notes, dog.ArrivalDate, dog.WeightKg, dog.DeletedAt,
        dog.MedicalRecords.Select(r => r.ToDtoWithoutDog()).ToList(),
        dog.Medications.Select(m => m.ToDtoWithoutDog()).ToList());

    public static DogPhotoDto ToDto(this DogPhoto photo)
        => new(photo.Id, photo.DogId, photo.Url, photo.IsDefault, photo.UploadedAt);

    /// <summary>Includes the parent dog — used by the deleted-records lists, where the dog may itself be deleted.</summary>
    public static MedicalRecordDto ToDto(this MedicalRecord record) => new(
        record.Id, record.DogId, record.VisitDate, record.VetName, record.Diagnosis,
        record.Treatment, record.Notes, record.NextVisitDate, record.DeletedAt,
        record.Dog is not null ? record.Dog.ToDto() : null);

    /// <summary>Omits the parent dog — the default for reads that already know the dog.</summary>
    public static MedicalRecordDto ToDtoWithoutDog(this MedicalRecord record) => new(
        record.Id, record.DogId, record.VisitDate, record.VetName, record.Diagnosis,
        record.Treatment, record.Notes, record.NextVisitDate, record.DeletedAt, null);

    /// <summary>Includes the parent dog — used by the deleted-records lists, where the dog may itself be deleted.</summary>
    public static MedicationDto ToDto(this Medication medication) => new(
        medication.Id, medication.DogId, medication.Name, medication.Dosage, medication.Frequency,
        medication.StartDate, medication.EndDate, medication.IsActive, medication.DeletedAt,
        medication.Dog is not null ? medication.Dog.ToDto() : null);

    /// <summary>Omits the parent dog — the default for reads that already know the dog.</summary>
    public static MedicationDto ToDtoWithoutDog(this Medication medication) => new(
        medication.Id, medication.DogId, medication.Name, medication.Dosage, medication.Frequency,
        medication.StartDate, medication.EndDate, medication.IsActive, medication.DeletedAt, null);
}