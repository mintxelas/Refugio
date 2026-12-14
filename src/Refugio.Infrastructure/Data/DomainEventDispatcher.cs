using Microsoft.Extensions.DependencyInjection;
using Refugio.Application.Abstractions;
using Refugio.Domain.Common;
using Refugio.Domain.Events;

namespace Refugio.Infrastructure.Data;

/// <summary>
/// Dispatches domain events to their handlers. Every event type has an explicit branch here,
/// so "who handles this event" is readable in one file — no reflection. An event without a
/// branch is ignored; add a branch when you add a handler for a new event type.
/// </summary>
public class DomainEventDispatcher(IServiceProvider services) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in events)
        {
            switch (domainEvent)
            {
                case AdoptionStatusChanged changed:
                    foreach (var handler in services.GetServices<IDomainEventHandler<AdoptionStatusChanged>>())
                        await handler.HandleAsync(changed, cancellationToken);
                    break;
            }
        }
    }
}