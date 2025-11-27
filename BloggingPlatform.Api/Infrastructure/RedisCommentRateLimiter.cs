using System.Threading.Tasks;
using StackExchange.Redis;

namespace BloggingPlatform.Api.Infrastructure;

public class RedisCommentRateLimiter : ICommentRateLimiter
{
    private readonly IDatabase _redis;

    // Fx: højst 10 kommentarer pr. bruger (meget simpel model)
    private const int CommentLimit = 10;

    public RedisCommentRateLimiter(IConnectionMultiplexer connection)
    {
        _redis = connection.GetDatabase();
    }

    private static string GetKey(string userId) => $"comments:{userId}";

    public async Task<bool> CanPostCommentAsync(string userId)
    {
        // Eksempel fra opgaven: Increment i Redis
        // Vi øger tælleren for denne bruger.
        long newCount = await _redis.StringIncrementAsync(GetKey(userId));

        // Eksempel fra opgaven: check om tallet er indenfor et interval
        return newCount <= CommentLimit;
    }
}
