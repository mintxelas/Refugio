using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes medical-record operations to IMedicalRecordService.</summary>
public sealed class MedicalRecordActor : ShelterActorBase<IMedicalRecordService>
{
    public MedicalRecordActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetMedicalRecords>(async (s, m) => await s.GetMedicalRecordsAsync(m.DogId));
        Query<GetMedicalRecord>(async (s, m) => await s.GetMedicalRecordAsync(m.Id));
        Query<GetDeletedMedicalRecords>(async (s, _) => await s.GetDeletedMedicalRecordsAsync());
        Query<GetDeletedMedicalRecord>(async (s, m) => await s.GetDeletedMedicalRecordAsync(m.Id));
        Command<AddMedicalRecord>(async (s, m) => await s.AddMedicalRecordAsync(m));
        Command<UpdateMedicalRecord>(async (s, m) => await s.UpdateMedicalRecordAsync(m));
        Command<DeleteMedicalRecord>(async (s, m) => await s.DeleteMedicalRecordAsync(m.Id));
        Command<RestoreMedicalRecord>(async (s, m) => await s.RestoreMedicalRecordAsync(m.Id));
        Command<PurgeMedicalRecord>(async (s, m) => await s.PurgeMedicalRecordAsync(m.Id));
    }
}