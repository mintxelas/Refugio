using Refugio.Domain.Entities;

namespace Refugio.Domain.Repositories;

/// <summary>Medical records of dogs. The deleted reads carry the dog, which may itself be deleted.</summary>
public interface IMedicalRecordRepository : ISoftDeleteRepository<MedicalRecord>
{
    /// <summary>The dog's live records, newest visit first.</summary>
    Task<List<MedicalRecord>> GetForDogAsync(int dogId);
    Task<bool> AnyForDogAsync(int dogId);
}

/// <summary>Medication courses of dogs. The deleted reads carry the dog, which may itself be deleted.</summary>
public interface IMedicationRepository : ISoftDeleteRepository<Medication>
{
    /// <summary>The dog's live medications, latest start first.</summary>
    Task<List<Medication>> GetForDogAsync(int dogId);
    Task<bool> AnyForDogAsync(int dogId);
}