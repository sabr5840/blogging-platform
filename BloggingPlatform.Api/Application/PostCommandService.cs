using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Application.Interfaces;
using BloggingPlatform.Api.Domain;
using BloggingPlatform.Api.Domain.Events;
using BloggingPlatform.Api.Infrastructure.Repositories;

namespace BloggingPlatform.Api.Application;

public class PostCommandService : IPostCommandService
{
    private readonly IPostWriteRepository _sqlPosts;
    private readonly IDomainEventBus _eventBus;

    public PostCommandService(
        IPostWriteRepository sqlPosts,
        IDomainEventBus eventBus)
    {
        _sqlPosts = sqlPosts;
        _eventBus = eventBus;
    }

    public async Task<Post> CreatePostAsync(string blogId, Post post)
    {
        // Sørg for Id + metadata
        post.Id ??= Guid.NewGuid().ToString("N");
        post.BlogId = blogId;
        post.CreatedAt = DateTime.UtcNow;

        // 1) Write-model: skriv til SQL
        await _sqlPosts.CreateAsync(post);

        // 2) Synkronisering: publish domain event
        await _eventBus.PublishAsync(new PostCreatedEvent(post));

        return post;
    }

    public async Task UpdatePostContentAsync(string postId, string newContent)
    {
        // 1) Write-model: opdater i SQL
        await _sqlPosts.UpdateContentAsync(postId, newContent);

        // 2) Synkronisering via event
        await _eventBus.PublishAsync(
            new PostContentUpdatedEvent(postId, newContent));
    }

    public async Task DeletePostAsync(string postId)
    {
        // 1) Write-model: slet i SQL
        await _sqlPosts.DeleteAsync(postId);

        // 2) Synkronisering via event
        await _eventBus.PublishAsync(new PostDeletedEvent(postId));
    }
}
