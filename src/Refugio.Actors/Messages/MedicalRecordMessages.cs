namespace Refugio.Actors.Messages;

// Medical-record actor messages. Add/Update are application commands.
public sealed record GetMedicalRecords(int DogId);
public sealed record GetMedicalRecord(int Id);
public sealed record DeleteMedicalRecord(int Id);
public sealed record RestoreMedicalRecord(int Id);
public sealed record PurgeMedicalRecord(int Id);
public sealed record GetDeletedMedicalRecords;
public sealed record GetDeletedMedicalRecord(int Id);