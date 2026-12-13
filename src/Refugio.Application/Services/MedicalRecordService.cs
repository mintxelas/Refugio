using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>
/// Use cases for MedicalRecord, a Dependents of the Dog aggregate. It has no repository of
/// its own: medical records are reached through <see cref="IDogRepository"/>.
/// </summary>
public interface IMedicalRecordService
{
    Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId);
    Task<MedicalRecordDto?> GetMedicalRecordAsync(int id);
    Task<MedicalRecordDto?> AddMedicalRecordAsync(CreateMedicalRecordRequest request);
    Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecordRequest request);
    Task<bool> DeleteMedicalRecordAsync(int id);
    Task<bool> RestoreMedicalRecordAsync(int id);
    Task<bool> PurgeMedicalRecordAsync(int id);
    Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync();
    Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id);
}

public class MedicalRecordService(IDogRepository dogs, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IMedicalRecordService
{
    public async Task<List<MedicalRecordDto>> GetMedicalRecordsAsync(int dogId)
        => (await dogs.GetMedicalRecordsAsync(dogId)).Select(r => r.ToDtoWithoutDog()).ToList();

    public async Task<MedicalRecordDto?> GetMedicalRecordAsync(int id)
        => (await dogs.GetMedicalRecordAsync(id))?.ToDtoWithoutDog();

    public async Task<MedicalRecordDto?> AddMedicalRecordAsync(CreateMedicalRecordRequest request)
    {
        if (!await dogs.IsLiveAsync(request.DogId)) return null;
        var record = MedicalRecord.Create(
            request.DogId, request.VetName, request.Diagnosis, request.Treatment,
            request.Notes, request.NextVisitDate, request.VisitDate);
        dogs.AddMedicalRecord(record);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDtoWithoutDog();
    }

    public async Task<MedicalRecordDto?> UpdateMedicalRecordAsync(UpdateMedicalRecordRequest request)
    {
        var record = await dogs.GetMedicalRecordAsync(request.Id);
        if (record is null) return null;
        record.Update(request.VetName, request.Diagnosis, request.Treatment,
            request.Notes, request.VisitDate, request.NextVisitDate);
        await UnitOfWork.SaveChangesAsync();
        return record.ToDtoWithoutDog();
    }

    public Task<bool> DeleteMedicalRecordAsync(int id)
        => SoftDeleteAsync(() => dogs.GetMedicalRecordAsync(id), dogs.RemoveMedicalRecord);

    /// <summary>A medical record may only be restored while its parent dog is still alive.</summary>
    public Task<bool> RestoreMedicalRecordAsync(int id)
        => RestoreAsync(() => dogs.GetDeletedMedicalRecordByIdAsync(id),
            r => EnsureAsync(() => dogs.IsLiveAsync(r.DogId), $"Medical record {r.Id} cannot be restored while its dog is deleted."));

    public Task<bool> PurgeMedicalRecordAsync(int id)
        => PurgeAsync(() => dogs.GetDeletedMedicalRecordByIdAsync(id), dogs.RemoveMedicalRecordPermanently);

    public async Task<List<MedicalRecordDto>> GetDeletedMedicalRecordsAsync()
        => (await dogs.GetDeletedMedicalRecordsAsync()).Select(r => r.ToDto()).ToList();

    public async Task<MedicalRecordDto?> GetDeletedMedicalRecordAsync(int id)
        => (await dogs.GetDeletedMedicalRecordByIdAsync(id))?.ToDto();
}