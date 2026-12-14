using Akka.Hosting;
using Refugio.Actors;
using Refugio.Actors.Messages;
using Refugio.Application.Contracts;
using Refugio.Web.Helpers;

namespace Refugio.Web.Endpoints;

/// <summary>Dog photo gallery routes. Photos are owned by the Dog aggregate; the DogActor handles them.</summary>
public static class DogPhotoEndpoints
{
    public static RouteGroupBuilder MapDogPhotoEndpoints(this RouteGroupBuilder api)
    {
        // Dog photo gallery — multiple images per dog, one marked default
        api.MapGet("/dogs/{id:int}/photos", async (int id, IActorRegistry actors, CancellationToken ct) =>
            Results.Ok(await actors.Get<DogActor>().AskRequired<List<DogPhotoDto>>(new GetDogPhotos(id), ct))).AllowAnonymous();

        // JSON upload variant for the React SPA — returns { urls: [...] } instead of redirecting.
        api.MapPost("/dogs/{id:int}/photos/upload", async (int id, HttpContext ctx, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            // Liveness is checked before saving files: a dead dog must not leave orphan photos on disk.
            if (!await actors.Get<DogActor>().AskRequired<bool>(new DogIsLive(id), ct)) return Results.NotFound();
            var dir = Path.Combine(env.WebRootPath, "photos", "dogs", id.ToString());
            var urls = await PhotoFiles.SaveGalleryUploads(ctx.Request.Form.Files, dir, $"/photos/dogs/{id}");
            foreach (var url in urls)
                await actors.Get<DogActor>().AskFor<DogPhotoDto>(new AddDogPhoto(id, url), ct);
            return urls.Count == 0
                ? Results.BadRequest(new { error = "no_valid_files" })
                : Results.Ok(new { urls });
        }).RequireAuthorization();

        api.MapPost("/dogs/photos/{photoId:int}/default", async (int photoId, IActorRegistry actors, CancellationToken ct) =>
            await actors.AskNoContentAsync<DogActor>(new SetDefaultDogPhoto(photoId), ct))
            .RequireAuthorization();

        api.MapPost("/dogs/photos/{photoId:int}/delete", async (int photoId, IActorRegistry actors, IWebHostEnvironment env, CancellationToken ct) =>
        {
            var url = await actors.Get<DogActor>().AskFor<string>(new RemoveDogPhoto(photoId), ct);
            if (url is null) return Results.NotFound();
            PhotoFiles.DeleteByUrl(env, url);
            return Results.NoContent();
        }).RequireAuthorization("Manager");

        return api;
    }
}