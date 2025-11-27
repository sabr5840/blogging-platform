using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using BloggingPlatform.Api.Application.Interfaces;
using BloggingPlatform.Api.Domain.Events;

namespace BloggingPlatform.Api.Infrastructure;

public class InMemoryDomainEventBus : IDomainEventBus
{
    // Lokal "message queue": event-type -> liste af handlers
    private readonly ConcurrentDictionary<Type, List<Func<IDomainEvent, Task>>> _handlers = new();

    public void RegisterHandler<TEvent>(Func<TEvent, Task> handler)
        where TEvent : IDomainEvent
    {
        if (handler is null) throw new ArgumentNullException(nameof(handler));

        var handlers = _handlers.GetOrAdd(
            typeof(TEvent),
            _ => new List<Func<IDomainEvent, Task>>()
        );

        // Wrap så vi kan gemme alle som Func<IDomainEvent, Task>
        handlers.Add(e => handler((TEvent)e));
    }

    public Task PublishAsync(IDomainEvent @event)
    {
        if (@event is null) throw new ArgumentNullException(nameof(@event));

        if (!_handlers.TryGetValue(@event.GetType(), out var handlers) || handlers.Count == 0)
        {
            return Task.CompletedTask;
        }

        var tasks = new List<Task>(handlers.Count);
        foreach (var handler in handlers)
        {
            tasks.Add(handler(@event));
        }

        return Task.WhenAll(tasks);
    }
}
