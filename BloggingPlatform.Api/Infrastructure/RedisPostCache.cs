using System;
using System.Text.Json;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;
using StackExchange.Redis;

namespace BloggingPlatform.Api.Infrastructure;

public class RedisPostCache : IPostCache
{
    private readonly IDatabase _redis;

    public RedisPostCache(IConnectionMultiplexer connection)
    {
        _redis = connection.GetDatabase();
    }

    public async Task<Post?> GetPostAsync(string postId)
    {
        var post = await _redis.StringGetAsync(postId);
        return post.HasValue
            ? JsonSerializer.Deserialize<Post>(post!)
            : null;
    }

    public async Task SetPostAsync(Post post, TimeSpan? expiration = null)
    {
        var serializedPost = JsonSerializer.Serialize(post);

        // Sæt værdien
        await _redis.StringSetAsync(post.Id!, serializedPost);

        // Hvis vi har en expiration, sæt TTL separat
        if (expiration.HasValue)
        {
            await _redis.KeyExpireAsync(post.Id!, expiration);
        }
    }

    public async Task InvalidatePostAsync(string postId)
    {
        await _redis.KeyDeleteAsync(postId);
    }
}
