using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for the dog and its medical history, medications and photo gallery.
/// All state changes go through behavior methods; EF rehydrates via the private ctor.
/// </summary>
public class Dog : SoftDeletableEntity, IAggregateRoot
{
    public string Name { get; private set; } = "";
    public string Breed { get; private set; } = "";
    public int AgeMonths { get; private set; }
    public string Gender { get; private set; } = "";
    public DogStatus Status { get; private set; } = DogStatus.Available;
    public string? PhotoUrl { get; private set; }
    public string? Traits { get; private set; }
    public string? Notes { get; private set; }
    public DateTime ArrivalDate { get; private set; }
    public decimal WeightKg { get; private set; }

    public ICollection<MedicalRecord> MedicalRecords { get; } = [];
    public ICollection<Medication> Medications { get; } = [];
    public ICollection<Adoption> Adoptions { get; } = [];
    public ICollection<DogPhoto> Photos { get; } = [];

    private Dog() { }

    public static Dog CheckIn(
        string name, string breed, int ageMonths, string gender, decimal weightKg,
        string? photoUrl = null, string? traits = null, string? notes = null,
        DogStatus status = DogStatus.Available, DateTime? arrivalDate = null) => new()
    {
        ArrivalDate = RequireArrivalDate(arrivalDate),
        Name = name,
        Breed = breed,
        AgeMonths = ageMonths,
        Gender = gender,
        WeightKg = weightKg,
        PhotoUrl = photoUrl,
        Traits = traits,
        Notes = notes,
        Status = status
    };

    /// <summary>The arrival date is mandatory: a missing value must not become 0001-01-01 or today.</summary>
    private static DateTime RequireArrivalDate(DateTime? arrivalDate)
        => arrivalDate is { } date && date != default
            ? date
            : throw new ArgumentException("ArrivalDate is required.");

    public void UpdateDetails(
        string name, string breed, int ageMonths, string gender, DogStatus status,
        decimal weightKg, string? traits, string? notes, DateTime? arrivalDate)
    {
        var arrival = RequireArrivalDate(arrivalDate);
        Name = name;
        Breed = breed;
        AgeMonths = ageMonths;
        Gender = gender;
        Status = status;
        WeightKg = weightKg;
        Traits = traits;
        Notes = notes;
        ArrivalDate = arrival;
    }

    public void SetPhotoUrl(string? photoUrl) => PhotoUrl = photoUrl;

    /// <summary>A finalized foster application fosters the dog; any other finalized one adopts it.</summary>
    public void PlaceFor(AdoptionType type) => Status = type == AdoptionType.Foster ? DogStatus.Foster : DogStatus.Adopted;
}

public enum DogStatus
{
    Available,
    Adopted,
    Foster,
    Medical,
    Quarantine
}
