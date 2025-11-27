using System.Collections.Generic;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Infrastructure;

public interface IPostSearchService
{
    Task IndexPostAsync(Post post);
    Task RemovePostAsync(string postId);
    Task<IReadOnlyList<Post>> SearchPostsAsync(string query, int offset = 0, int limit = 10);
}
