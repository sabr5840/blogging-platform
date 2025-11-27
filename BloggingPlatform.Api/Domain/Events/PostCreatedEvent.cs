// BloggingPlatform.Api/Domain/Events/PostCreatedEvent.cs
using System;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Domain.Events;

public record PostCreatedEvent(Post Post) : IDomainEvent
{
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
