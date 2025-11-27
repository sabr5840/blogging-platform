// BloggingPlatform.Api/Domain/Events/PostDeletedEvent.cs
using System;

namespace BloggingPlatform.Api.Domain.Events;

public record PostDeletedEvent(string PostId) : IDomainEvent
{
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
