using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Dog-aggregate actor messages (dogs and photo gallery).
public sealed record GetDogs(string? Search, DogStatus? Status);
public sealed record GetDogsPaged(string? Search, DogStatus? Status, int Page, int PageSize);
public sealed record GetDog(int Id);
public sealed record DogIsLive(int Id);
public sealed record DeleteDog(int Id);
public sealed record RestoreDog(int Id);
public sealed record PurgeDog(int Id);
public sealed record GetDeletedDogs;
public sealed record GetDeletedDog(int Id);

public sealed record GetDogPhotos(int DogId);
public sealed record AddDogPhoto(int DogId, string Url);
public sealed record SetDefaultDogPhoto(int PhotoId);
public sealed record RemoveDogPhoto(int PhotoId);

public sealed record CheckInDog(
    string Name, string Breed, int AgeMonths, string Gender, decimal WeightKg,
    string? PhotoUrl, string? Traits, string? Notes, DateTime? ArrivalDate)
{
    public static CheckInDog From(CreateDogRequest r) => new(
        r.Name, r.Breed, r.AgeMonths, r.Gender, r.WeightKg, r.PhotoUrl, r.Traits, r.Notes, r.ArrivalDate);

    public CreateDogRequest ToRequest() => new(
        Name, Breed, AgeMonths, Gender, WeightKg, PhotoUrl, Traits, Notes, ArrivalDate);
}

/// <summary>The Default photo is not part of the edit: only the photo gallery changes it.</summary>
public sealed record UpdateDog(
    int Id, string Name, string Breed, int AgeMonths, string Gender, DogStatus Status,
    decimal WeightKg, string? Traits, string? Notes, DateTime? ArrivalDate)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateDog From(int id, UpdateDogRequest r) => new(
        id, r.Name, r.Breed, r.AgeMonths, r.Gender, r.Status, r.WeightKg, r.Traits, r.Notes, r.ArrivalDate);

    public UpdateDogRequest ToRequest() => new(
        Id, Name, Breed, AgeMonths, Gender, Status, WeightKg, Traits, Notes, ArrivalDate);
}