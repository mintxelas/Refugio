using Akka.Actor;

namespace Refugio.Actors;

/// <summary>
/// Ask helpers for the actor layer. Actors cannot reply null (Akka forbids Tell(null)), so
/// actors answer "nothing found" with the <see cref="NullReply"/> sentinel; these helpers
/// translate it back to the services' T? semantics: <see cref="AskFor{TReply}"/> unwraps to
/// null, <see cref="AskRequired{TReply}"/> turns null into a fault.
/// </summary>
public static class ActorAsk
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Ask an area actor, unwrapping the NullReply sentinel back to null.</summary>
    public static async Task<TReply?> AskFor<TReply>(this IActorRef actor, object message, CancellationToken ct = default)
    {
        var reply = await actor.Ask<object>(message, Timeout, ct);
        return reply switch
        {
            NullReply => default,
            TReply typed => typed,
            _ => throw new InvalidOperationException(
                $"Unexpected reply '{reply.GetType().Name}' for message '{message.GetType().Name}'."),
        };
    }

    /// <summary>Ask an area actor for a reply the operation guarantees to be non-null.</summary>
    public static async Task<TReply> AskRequired<TReply>(this IActorRef actor, object message, CancellationToken ct = default)
        where TReply : notnull
        => await actor.AskFor<TReply>(message, ct)
           ?? throw new InvalidOperationException($"Null reply for message '{message.GetType().Name}'.");
}
