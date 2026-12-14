using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>Use cases for the MedicalRecord aggregate. A record needs a live dog to be added or restored.</summary>
public interface IMedicalRecordService
{
    Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId);
    Task<MedicalRecordDto?> GetMedicalRecordAsync(int id);
    Task<MedicalRecordDto?> AddMedicalRecordAsync(AddMedicalRecord command);
    Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecord command);
    Task<bool> DeleteMedicalRecordAsync(int id);
    Task<bool> RestoreMedicalRecordAsync(int id);
    Task<bool> PurgeMedicalRecordAsync(int id);
    Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync();
    Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id);
}

public class MedicalRecordService(IMedicalRecordRepository records, IDogRepository dogs, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IMedicalRecordService
{
    public async Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId)
        => (await records.GetForDogAsync(dogId)).Select(r => r.ToDtoWithoutDog()).ToList();

    public async Task<MedicalRecordDto?> GetMedicalRecordAsync(int id)
        => (await records.GetAsync(id))?.ToDtoWithoutDog();

    public async Task<MedicalRecordDto?> AddMedicalRecordAsync(AddMedicalRecord command)
    {
        if (!await dogs.IsLiveAsync(command.DogId)) return null;
        var record = MedicalRecord.Create(
            command.DogId, command.VetName, command.Diagnosis, command.Treatment,
            command.Notes, command.NextVisitDate, command.VisitDate);
        records.Add(record);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDtoWithoutDog();
    }

    public async Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecord command)
    {
        var record = await records.GetAsync(command.Id);
        if (record is null) return null;
        record.Update(command.VetName, command.Diagnosis, command.Treatment,
            command.Notes, command.VisitDate, command.NextVisitDate);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDtoWithoutDog();
    }

    public Task<bool> DeleteMedicalRecordAsync(int id)
        => SoftDeleteAsync(() => records.GetAsync(id), records.Remove);

    /// <summary>A medical record may only be restored while its parent dog is still alive.</summary>
    public Task<bool> RestoreMedicalRecordAsync(int id)
        => RestoreAsync(() => records.GetDeletedByIdAsync(id),
            r => EnsureAsync(() => dogs.IsLiveAsync(r.DogId), $"Medical record {r.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicalRecordAsync(int id)
        => PurgeAsync(() => records.GetDeletedByIdAsync(id), records.RemovePermanently);

    public async Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync()
        => (await records.GetDeletedAsync()).Select(r => r.ToDto()).ToList();

    public async Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id)
        => (await records.GetDeletedByIdAsync(id))?.ToDto();
}