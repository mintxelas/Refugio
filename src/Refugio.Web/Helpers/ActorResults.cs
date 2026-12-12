using Akka.Actor;
using Akka.Hosting;
using Refugio.Actors;

namespace Refugio.Web.Helpers;

public static class ActorResults
{
    /// <summary>Asks an area actor for a yes/no outcome: 204 when it acted, 404 when the record was not found.</summary>
    public static async Task<IResult> AskNoContentAsync<TActor>(
        this IActorRegistry actors, object message, CancellationToken ct) where TActor : ActorBase
        => await actors.Get<TActor>().AskRequired<bool>(message, ct) ? Results.NoContent() : Results.NotFound();
}
