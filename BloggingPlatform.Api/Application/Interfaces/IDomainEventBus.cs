// BloggingPlatform.Api/Application/Interfaces/IDomainEventBus.cs
using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain.Events;

namespace BloggingPlatform.Api.Application.Interfaces;

public interface IDomainEventBus
{
    Task PublishAsync(IDomainEvent @event);

    void RegisterHandler<TEvent>(Func<TEvent, Task> handler)
        where TEvent : IDomainEvent;
}
