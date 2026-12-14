using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Commands;

// Use-case inputs. The HTTP request records (Contracts) are mapped into these once, at the
// endpoint, via From(...); the services and actors only ever see the command.

public sealed record CheckInDog(
    string Name, string Breed, int AgeMonths, string Gender, decimal WeightKg,
    string? PhotoUrl, string? Traits, string? Notes, DateTime? ArrivalDate)
{
    public static CheckInDog From(CreateDogRequest r) => new(
        r.Name, r.Breed, r.AgeMonths, r.Gender, r.WeightKg, r.PhotoUrl, r.Traits, r.Notes, r.ArrivalDate);
}

/// <summary>The Default photo is not part of the edit: only the photo gallery changes it.</summary>
public sealed record UpdateDog(
    int Id, string Name, string Breed, int AgeMonths, string Gender, DogStatus Status,
    decimal WeightKg, string? Traits, string? Notes, DateTime? ArrivalDate)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateDog From(int id, UpdateDogRequest r) => new(
        id, r.Name, r.Breed, r.AgeMonths, r.Gender, r.Status, r.WeightKg, r.Traits, r.Notes, r.ArrivalDate);
}

public sealed record AddMedicalRecord(
    int DogId, string VetName, string Diagnosis, string Treatment, string? Notes,
    DateTime? NextVisitDate, DateTime? VisitDate = null)
{
    /// <summary>The dog comes from the route, not the body.</summary>
    public static AddMedicalRecord From(int dogId, CreateMedicalRecordRequest r) => new(
        dogId, r.VetName, r.Diagnosis, r.Treatment, r.Notes, r.NextVisitDate, r.VisitDate);
}

public sealed record UpdateMedicalRecord(
    int Id, string VetName, string Diagnosis, string Treatment, string? Notes,
    DateTime VisitDate, DateTime? NextVisitDate)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateMedicalRecord From(int id, UpdateMedicalRecordRequest r) => new(
        id, r.VetName, r.Diagnosis, r.Treatment, r.Notes, r.VisitDate, r.NextVisitDate);
}

public sealed record AddMedication(
    int DogId, string Name, string Dosage, string Frequency, DateTime StartDate, DateTime? EndDate)
{
    /// <summary>The dog comes from the route, not the body.</summary>
    public static AddMedication From(int dogId, CreateMedicationRequest r) => new(
        dogId, r.Name, r.Dosage, r.Frequency, r.StartDate, r.EndDate);
}

public sealed record UpdateMedication(
    int Id, string Name, string Dosage, string Frequency, DateTime StartDate, DateTime? EndDate, bool IsActive)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateMedication From(int id, UpdateMedicationRequest r) => new(
        id, r.Name, r.Dosage, r.Frequency, r.StartDate, r.EndDate, r.IsActive);
}