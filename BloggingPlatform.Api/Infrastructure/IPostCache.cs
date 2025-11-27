using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Infrastructure;

public interface IPostCache
{
    Task<Post?> GetPostAsync(string postId);
    Task SetPostAsync(Post post, TimeSpan? expiration = null);
    Task InvalidatePostAsync(string postId);
}
