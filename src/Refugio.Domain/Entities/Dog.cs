using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for the dog and its photo gallery. All state changes go through behavior
/// methods; EF rehydrates via the private ctor. MedicalRecords, Medications and Adoptions are
/// separate aggregates: these collections are read-only navigations for the dog detail view.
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
            : throw new InvalidInputException("ArrivalDate is required.");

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

    /// <summary>
    /// Adds a gallery photo. The first photo becomes the Default photo and <see cref="PhotoUrl"/> follows it.
    /// </summary>
    public DogPhoto AddPhoto(string url, DateTime? uploadedAt = null)
    {
        var photo = DogPhoto.Create(Id, url, isDefault: Photos.Count == 0, uploadedAt);
        Photos.Add(photo);
        if (photo.IsDefault) PhotoUrl = url;
        return photo;
    }

    /// <summary>Makes <paramref name="photo"/> the one Default photo of this dog.</summary>
    public void MakeDefault(DogPhoto photo)
    {
        if (!Photos.Contains(photo)) throw new InvalidInputException("The photo does not belong to this dog.", nameof(photo));
        foreach (var each in Photos) each.SetDefault(each == photo);
        PhotoUrl = photo.Url;
    }

    /// <summary>
    /// Takes <paramref name="photo"/> out of the gallery. Removing the Default photo promotes the newest
    /// remaining one; with none left, <see cref="PhotoUrl"/> is cleared.
    /// </summary>
    public void RemovePhoto(DogPhoto photo)
    {
        Photos.Remove(photo);
        if (!photo.IsDefault) return;
        var next = Photos.OrderByDescending(p => p.UploadedAt).FirstOrDefault();
        next?.SetDefault(true);
        PhotoUrl = next?.Url;
    }

    /// <summary>A finalized foster application fosters the dog; any other finalized one adopts it.</summary>
    public void Place(AdoptionType type) => Status = type == AdoptionType.Foster ? DogStatus.Foster : DogStatus.Adopted;
}

public enum DogStatus
{
    Available,
    Adopted,
    Foster,
    Medical,
    Quarantine
}
