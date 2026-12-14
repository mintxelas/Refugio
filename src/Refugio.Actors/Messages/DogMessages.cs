using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Dog-aggregate actor messages (dogs and photo gallery). Commands with a payload
// (CheckInDog, UpdateDog) are the application commands in Refugio.Application.Commands.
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