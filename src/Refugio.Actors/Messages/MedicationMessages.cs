namespace Refugio.Actors.Messages;

// Medication actor messages. Add/Update are application commands.
public sealed record GetMedications(int DogId);
public sealed record GetMedication(int Id);
public sealed record DeactivateMedication(int Id);
public sealed record DeleteMedication(int Id);
public sealed record RestoreMedication(int Id);
public sealed record PurgeMedication(int Id);
public sealed record GetDeletedMedications;
public sealed record GetDeletedMedication(int Id);