using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Medical-record actor messages.
public sealed record GetMedicalRecords(int DogId);
public sealed record GetMedicalRecord(int Id);
public sealed record DeleteMedicalRecord(int Id);
public sealed record RestoreMedicalRecord(int Id);
public sealed record PurgeMedicalRecord(int Id);
public sealed record GetDeletedMedicalRecords;
public sealed record GetDeletedMedicalRecord(int Id);

public sealed record AddMedicalRecord(
    int DogId, string VetName, string Diagnosis, string Treatment, string? Notes,
    DateTime? NextVisitDate, DateTime? VisitDate)
{
    /// <summary>The dog comes from the route, not the body.</summary>
    public static AddMedicalRecord From(int dogId, CreateMedicalRecordRequest r) => new(
        dogId, r.VetName, r.Diagnosis, r.Treatment, r.Notes, r.NextVisitDate, r.VisitDate);

    public CreateMedicalRecordRequest ToRequest() => new(
        DogId, VetName, Diagnosis, Treatment, Notes, NextVisitDate, VisitDate);
}

public sealed record UpdateMedicalRecord(
    int Id, string VetName, string Diagnosis, string Treatment, string? Notes,
    DateTime VisitDate, DateTime? NextVisitDate)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateMedicalRecord From(int id, UpdateMedicalRecordRequest r) => new(
        id, r.VetName, r.Diagnosis, r.Treatment, r.Notes, r.VisitDate, r.NextVisitDate);

    public UpdateMedicalRecordRequest ToRequest() => new(
        Id, VetName, Diagnosis, Treatment, Notes, VisitDate, NextVisitDate);
}