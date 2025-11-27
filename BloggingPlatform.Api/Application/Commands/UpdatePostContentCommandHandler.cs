using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Infrastructure;
using BloggingPlatform.Api.Infrastructure.Repositories;

namespace BloggingPlatform.Api.Application.Commands;

public class UpdatePostContentCommandHandler
{
    private readonly IPostRepository _mongoPosts;
    private readonly IPostWriteRepository _sqlPosts;
    private readonly IPostCache _cache;
    private readonly IPostSearchService _search;

    public UpdatePostContentCommandHandler(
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

    public async Task HandleAsync(UpdatePostContentCommand command)
    {
        // 1) Opdater i Mongo (read-model)
        await _mongoPosts.UpdateContentAsync(command.PostId, command.NewContent);

        // 2) Opdater i SQL (write-model)
        await _sqlPosts.UpdateContentAsync(command.PostId, command.NewContent);

        // 3) Invalider cache
        await _cache.InvalidatePostAsync(command.PostId);

        // 4) Hent opdateret post og re-index i Redis search
        var updated = await _mongoPosts.GetByIdAsync(command.PostId);
        if (updated is not null)
        {
            await _search.IndexPostAsync(updated);
        }
    }
}
