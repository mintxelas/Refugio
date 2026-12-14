using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes medication operations to IMedicationService.</summary>
public sealed class MedicationActor : ShelterActorBase<IMedicationService>
{
    public MedicationActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        Query<GetMedications>(async (s, m) => await s.GetMedicationsAsync(m.DogId));
        Query<GetMedication>(async (s, m) => await s.GetMedicationAsync(m.Id));
        Query<GetDeletedMedications>(async (s, _) => await s.GetDeletedMedicationsAsync());
        Query<GetDeletedMedication>(async (s, m) => await s.GetDeletedMedicationAsync(m.Id));
        Command<AddMedication>(async (s, m) => await s.AddMedicationAsync(m));
        Command<UpdateMedication>(async (s, m) => await s.UpdateMedicationAsync(m));
        Command<DeactivateMedication>(async (s, m) => await s.DeactivateMedicationAsync(m.Id));
        Command<DeleteMedication>(async (s, m) => await s.DeleteMedicationAsync(m.Id));
        Command<RestoreMedication>(async (s, m) => await s.RestoreMedicationAsync(m.Id));
        Command<PurgeMedication>(async (s, m) => await s.PurgeMedicationAsync(m.Id));
    }
}