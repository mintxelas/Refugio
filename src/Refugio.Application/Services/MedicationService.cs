using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>Use cases for the Medication aggregate. A course needs a live dog to be added or restored.</summary>
public interface IMedicationService
{
    Task<List<MedicationDto>> GetMedicationsAsync(int dogId);
    Task<MedicationDto?> GetMedicationAsync(int id);
    Task<MedicationDto?> AddMedicationAsync(AddMedication command);
    Task<MedicationDto?> UpdateMedicationAsync(UpdateMedication command);
    Task<bool> DeactivateMedicationAsync(int id);
    Task<bool> DeleteMedicationAsync(int id);
    Task<bool> RestoreMedicationAsync(int id);
    Task<bool> PurgeMedicationAsync(int id);
    Task<List<MedicationDto>> GetDeletedMedicationsAsync();
    Task<MedicationDto?> GetDeletedMedicationAsync(int id);
}

public class MedicationService(IMedicationRepository medications, IDogRepository dogs, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IMedicationService
{
    public async Task<List<MedicationDto>> GetMedicationsAsync(int dogId)
        => (await medications.GetForDogAsync(dogId)).Select(m => m.ToDtoWithoutDog()).ToList();

    public async Task<MedicationDto?> GetMedicationAsync(int id)
        => (await medications.GetAsync(id))?.ToDtoWithoutDog();

    public async Task<MedicationDto?> AddMedicationAsync(AddMedication command)
    {
        if (!await dogs.IsLiveAsync(command.DogId)) return null;
        var medication = Medication.Create(
            command.DogId, command.Name, command.Dosage, command.Frequency,
            command.StartDate, command.EndDate);
        medications.Add(medication);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDtoWithoutDog();
    }

    public async Task<MedicationDto?> UpdateMedicationAsync(UpdateMedication command)
    {
        var medication = await medications.GetAsync(command.Id);
        if (medication is null) return null;
        medication.Update(command.Name, command.Dosage, command.Frequency,
            command.StartDate, command.EndDate, command.IsActive);
        await UnitOfWork.SaveChangesAsync();
        return medication.ToDtoWithoutDog();
    }

    public async Task<bool> DeactivateMedicationAsync(int id)
    {
        var medication = await medications.GetAsync(id);
        if (medication is null) return false;
        medication.Deactivate();
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    public Task<bool> DeleteMedicationAsync(int id)
        => SoftDeleteAsync(() => medications.GetAsync(id), medications.Remove);

    /// <summary>Same parent-dog liveness rule as medical records.</summary>
    public Task<bool> RestoreMedicationAsync(int id)
        => RestoreAsync(() => medications.GetDeletedByIdAsync(id),
            m => EnsureAsync(() => dogs.IsLiveAsync(m.DogId), $"Medication {m.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicationAsync(int id)
        => PurgeAsync(() => medications.GetDeletedByIdAsync(id), medications.RemovePermanently);

    public async Task<List<MedicationDto>> GetDeletedMedicationsAsync()
        => (await medications.GetDeletedAsync()).Select(m => m.ToDto()).ToList();

    public async Task<MedicationDto?> GetDeletedMedicationAsync(int id)
        => (await medications.GetDeletedByIdAsync(id))?.ToDto();
}