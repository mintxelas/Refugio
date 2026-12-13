using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Medication actor messages.
public sealed record GetMedications(int DogId);
public sealed record GetMedication(int Id);
public sealed record DeactivateMedication(int Id);
public sealed record DeleteMedication(int Id);
public sealed record RestoreMedication(int Id);
public sealed record PurgeMedication(int Id);
public sealed record GetDeletedMedications;
public sealed record GetDeletedMedication(int Id);

public sealed record AddMedication(
    int DogId, string Name, string Dosage, string Frequency, DateTime StartDate, DateTime? EndDate)
{
    /// <summary>The dog comes from the route, not the body.</summary>
    public static AddMedication From(int dogId, CreateMedicationRequest r) => new(
        dogId, r.Name, r.Dosage, r.Frequency, r.StartDate, r.EndDate);

    public CreateMedicationRequest ToRequest() => new(DogId, Name, Dosage, Frequency, StartDate, EndDate);
}

public sealed record UpdateMedication(
    int Id, string Name, string Dosage, string Frequency, DateTime StartDate, DateTime? EndDate, bool IsActive)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateMedication From(int id, UpdateMedicationRequest r) => new(
        id, r.Name, r.Dosage, r.Frequency, r.StartDate, r.EndDate, r.IsActive);

    public UpdateMedicationRequest ToRequest() => new(Id, Name, Dosage, Frequency, StartDate, EndDate, IsActive);
}