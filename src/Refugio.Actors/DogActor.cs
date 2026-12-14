using Microsoft.Extensions.DependencyInjection;
using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Services;

namespace Refugio.Actors;

/// <summary>Routes dog and photo-gallery operations to IDogService. Medical records and medications have their own actors.</summary>
public sealed class DogActor : ShelterActorBase<IDogService>
{
    public DogActor(IServiceScopeFactory scopeFactory) : base(scopeFactory)
    {
        // Dogs
        Query<GetDogs>(async (s, m) => await s.GetDogsAsync(m.Search, m.Status));
        Query<GetDogsPaged>(async (s, m) => await s.GetDogsPagedAsync(m.Search, m.Status, m.Page, m.PageSize));
        Query<GetDog>(async (s, m) => await s.GetDogAsync(m.Id));
        Query<DogIsLive>(async (s, m) => await s.DogIsLiveAsync(m.Id));
        Query<GetDeletedDogs>(async (s, _) => await s.GetDeletedDogsAsync());
        Query<GetDeletedDog>(async (s, m) => await s.GetDeletedDogAsync(m.Id));
        Command<CheckInDog>(async (s, m) => await s.CheckInDogAsync(m));
        Command<UpdateDog>(async (s, m) => await s.UpdateDogAsync(m));
        Command<DeleteDog>(async (s, m) => await s.DeleteDogAsync(m.Id));
        Command<RestoreDog>(async (s, m) => await s.RestoreDogAsync(m.Id));
        Command<PurgeDog>(async (s, m) => await s.PurgeDogAsync(m.Id));

        // Photo gallery
        Query<GetDogPhotos>(async (s, m) => await s.GetDogPhotosAsync(m.DogId));
        Command<AddDogPhoto>(async (s, m) => await s.AddDogPhotoAsync(m.DogId, m.Url));
        Command<SetDefaultDogPhoto>(async (s, m) => await s.SetDefaultDogPhotoAsync(m.PhotoId));
        Command<RemoveDogPhoto>(async (s, m) => await s.RemoveDogPhotoAsync(m.PhotoId));
    }
}