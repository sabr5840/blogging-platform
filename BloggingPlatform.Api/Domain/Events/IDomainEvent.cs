// BloggingPlatform.Api/Domain/Events/IDomainEvent.cs
using System;

namespace BloggingPlatform.Api.Domain.Events;

public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}
