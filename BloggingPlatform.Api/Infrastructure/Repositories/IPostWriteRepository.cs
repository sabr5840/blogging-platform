using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public interface IPostWriteRepository
{
    Task CreateAsync(Post post);
    Task UpdateContentAsync(string id, string content);
    Task DeleteAsync(string id);
}
