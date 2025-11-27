using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;
using BloggingPlatform.Api.Infrastructure.Repositories;
using NRedisStack;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using NRedisStack.Search.Literals.Enums;
using StackExchange.Redis;

namespace BloggingPlatform.Api.Infrastructure;

public class RedisPostSearchService : IPostSearchService
{
    private readonly IDatabase _db;
    private readonly IPostRepository _posts;
    private bool _indexCreated;

    private const string IndexName = "idx:blogposts";
    private const string KeyPrefix = "post:";

    public RedisPostSearchService(IConnectionMultiplexer connection, IPostRepository posts)
    {
        _db = connection.GetDatabase();
        _posts = posts;
    }

    private void EnsureIndex()
    {
        if (_indexCreated) return;

        var ft = _db.FT();

        try
        {
            var schema = new Schema()
                // JSON-path til felterne + alias
                .AddTextField(new FieldName("$.Content", "content"))
                .AddTextField(new FieldName("$.Title", "title"));

            ft.Create(
                IndexName,
                new FTCreateParams()
                    .On(IndexDataType.JSON)
                    .Prefix(KeyPrefix),
                schema
            );
        }
        catch (RedisServerException ex) when (
            ex.Message.Contains("Index already exists", StringComparison.OrdinalIgnoreCase))
        {
            // Ignorér hvis index allerede findes
        }

        _indexCreated = true;
    }

    public async Task IndexPostAsync(Post post)
    {
        EnsureIndex();

        var key = $"{KeyPrefix}{post.Id}";

        // Brug JSON()-API'en fra NRedisStack (ikke JsonSetAsync direkte på IDatabase)
        await _db.JSON().SetAsync(key, "$", post);
    }

    public async Task RemovePostAsync(string postId)
    {
        var key = $"{KeyPrefix}{postId}";
        await _db.KeyDeleteAsync(key);
    }

    public async Task<IReadOnlyList<Post>> SearchPostsAsync(string queryString, int offset = 0, int limit = 10)
    {
        EnsureIndex();

        var ft = _db.FT();

        var query = new Query(queryString)
            .Limit(offset, limit);

        var result = await ft.SearchAsync(IndexName, query);

        var items = new List<Post>();

        foreach (var doc in result.Documents)
        {
            var key = doc.Id;

            if (!key.StartsWith(KeyPrefix, StringComparison.Ordinal))
                continue;

            var id = key.Substring(KeyPrefix.Length);
            var post = await _posts.GetByIdAsync(id);

            if (post is not null)
            {
                items.Add(post);
            }
        }

        return items;
    }
}
