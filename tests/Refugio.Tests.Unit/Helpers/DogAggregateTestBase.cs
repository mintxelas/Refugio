using Refugio.Domain.Entities;

namespace Refugio.Tests.Helpers;

/// <summary>Seeding helpers shared by the Dog, MedicalRecord and Medication service tests.</summary>
public abstract class DogAggregateTestBase : ServiceTestBase
{
    protected Task<Dog> SeedDog(string name = "TestDog", string breed = "Lab",
        DogStatus status = DogStatus.Available, DateTime? deletedAt = null, string? photoUrl = null)
        => SeedAsync(db =>
        {
            var dog = Dog.CheckIn(name, breed, 12, "M", 10m, photoUrl: photoUrl, status: status, arrivalDate: DateTime.UtcNow);
            dog.DeletedAt = deletedAt;
            db.Dogs.Add(dog);
            return dog;
        });

    protected Task<MedicalRecord> SeedMedicalRecord(int dogId, string vetName = "Dr. Smith", DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var record = MedicalRecord.Create(dogId, vetName, "Cold", "Rest", null, null);
            record.DeletedAt = deletedAt;
            db.MedicalRecords.Add(record);
            return record;
        });

    protected Task<Medication> SeedMedication(int dogId, string name = "Pill", DateTime? deletedAt = null)
        => SeedAsync(db =>
        {
            var medication = Medication.Create(dogId, name, "1mg", "Daily", DateTime.UtcNow, null);
            medication.DeletedAt = deletedAt;
            db.Medications.Add(medication);
            return medication;
        });
}