using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;
using BloggingPlatform.Api.Infrastructure;
using BloggingPlatform.Api.Infrastructure.Repositories;

namespace BloggingPlatform.Api.Application.Commands;

public class CreatePostCommandHandler
{
    private readonly IPostRepository _mongoPosts;       // Read-model (Mongo)
    private readonly IPostWriteRepository _sqlPosts;   // Write-model (SQL)
    private readonly IPostCache _cache;
    private readonly IPostSearchService _search;

    public CreatePostCommandHandler(
        IPostRepository mongoPosts,
        IPostWriteRepository sqlPosts,
        IPostCache cache,
        IPostSearchService search)
    {
        _mongoPosts = mongoPosts;
        _sqlPosts = sqlPosts;
        _cache = cache;
        _search = search;
    }

    public async Task<Post> HandleAsync(CreatePostCommand command)
    {
        // Byg domæne-entity
        var post = new Post
        {
            BlogId = command.BlogId,
            AuthorId = command.AuthorId,
            Title = command.Title,
            Slug = command.Slug,
            Content = command.Content,
            Summary = command.Summary,
            Tags = command.Tags,
            Status = command.Status,
            Stats = command.Stats,
            CreatedAt = DateTime.UtcNow
        };

        // 1) Skriv til Mongo (her får vi et Id fra Mongo)
        post = await _mongoPosts.CreateAsync(post);

        // 2) Skriv til SQL (write-side) med samme Id
        await _sqlPosts.CreateAsync(post);

        // 3) Opdater cache
        await _cache.SetPostAsync(post, TimeSpan.FromMinutes(5));

        // 4) Indexér i Redis full-text search
        await _search.IndexPostAsync(post);

        return post;
    }
}
