namespace Refugio.Web.Helpers;

/// <summary>Maps a nullable DTO to 200/404 — the shape every "get by id" endpoint needs.</summary>
public static class ApiResults
{
    public static IResult OkOrNotFound<T>(T? value) where T : class
        => value is null ? Results.NotFound() : Results.Ok(value);
}