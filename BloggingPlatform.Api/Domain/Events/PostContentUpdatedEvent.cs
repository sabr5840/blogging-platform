// BloggingPlatform.Api/Domain/Events/PostContentUpdatedEvent.cs
using System;

namespace BloggingPlatform.Api.Domain.Events;

public record PostContentUpdatedEvent(string PostId, string NewContent) : IDomainEvent
{
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
