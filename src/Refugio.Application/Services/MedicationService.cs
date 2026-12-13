using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>
/// Use cases for Medication, a Dependents of the Dog aggregate. It has no repository of
/// its own: medications are reached through <see cref="IDogRepository"/>.
/// </summary>
public interface IMedicationService
{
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

public class MedicationService(IDogRepository dogs, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IMedicationService
{
    public async Task<List<MedicationDto>> GetMedicationsAsync(int dogId)
        => (await dogs.GetMedicationsAsync(dogId)).Select(m => m.ToDtoWithoutDog()).ToList();

    public async Task<MedicationDto?> GetMedicationAsync(int id)
        => (await dogs.GetMedicationAsync(id))?.ToDtoWithoutDog();

    public async Task<MedicationDto?> AddMedicationAsync(CreateMedicationRequest request)
    {
        if (!await dogs.IsLiveAsync(request.DogId)) return null;
        var medication = Medication.Create(
            request.DogId, request.Name, request.Dosage, request.Frequency,
            request.StartDate, request.EndDate);
        dogs.AddMedication(medication);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDtoWithoutDog();
    }

    public async Task<MedicationDto?> UpdateMedicationAsync(UpdateMedicationRequest request)
    {
        var medication = await dogs.GetMedicationAsync(request.Id);
        if (medication is null) return null;
        medication.Update(request.Name, request.Dosage, request.Frequency,
            request.StartDate, request.EndDate, request.IsActive);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDtoWithoutDog();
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
            m => EnsureAsync(() => dogs.IsLiveAsync(m.DogId), $"Medication {m.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicationAsync(int id)
        => PurgeAsync(() => dogs.GetDeletedMedicationByIdAsync(id), dogs.RemoveMedicationPermanently);

    public async Task<List<MedicationDto>> GetDeletedMedicationsAsync()
        => (await dogs.GetDeletedMedicationsAsync()).Select(m => m.ToDto()).ToList();

    public async Task<MedicationDto?> GetDeletedMedicationAsync(int id)
        => (await dogs.GetDeletedMedicationByIdAsync(id))?.ToDto();
}