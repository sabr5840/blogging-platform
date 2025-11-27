using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public interface IPostRepository
{
    Task<Post> CreateAsync(Post post);
    Task<Post?> GetByIdAsync(string id);
    Task<IReadOnlyList<Post>> GetByBlogAsync(string blogId);
    Task UpdateContentAsync(string id, string content);
    Task DeleteAsync(string id);
}
