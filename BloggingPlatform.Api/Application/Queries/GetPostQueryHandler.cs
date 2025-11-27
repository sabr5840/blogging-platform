using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;
using BloggingPlatform.Api.Infrastructure;

namespace BloggingPlatform.Api.Application.Queries;

public class GetPostQueryHandler
{
    private readonly IPostCache _cache;
    private readonly IPostRepository _mongoPosts;

    public GetPostQueryHandler(IPostCache cache, IPostRepository mongoPosts)
    {
        _cache = cache;
        _mongoPosts = mongoPosts;
    }

    public async Task<Post?> HandleAsync(GetPostQuery query)
    {
        // 1) Prøv cache
        var cached = await _cache.GetPostAsync(query.PostId);
        if (cached is not null) return cached;

        // 2) Ellers Mongo
        var post = await _mongoPosts.GetByIdAsync(query.PostId);
        if (post is null) return null;

        // 3) Backfill cache
        await _cache.SetPostAsync(post, TimeSpan.FromMinutes(5));

        return post;
    }
}
