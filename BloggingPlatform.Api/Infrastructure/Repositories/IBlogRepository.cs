using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public interface IBlogRepository
{
    Task<Blog> CreateAsync(Blog blog);
    Task<Blog?> GetByIdAsync(string id);
    Task<IEnumerable<Blog>> GetByOwnerAsync(string ownerId);
    Task UpdateAsync(Blog blog);
    Task DeleteAsync(string id);
}
