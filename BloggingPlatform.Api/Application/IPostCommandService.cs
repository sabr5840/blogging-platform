using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Application;

public interface IPostCommandService
{
    Task<Post> CreatePostAsync(string blogId, Post post);
    Task UpdatePostContentAsync(string postId, string newContent);
    Task DeletePostAsync(string postId);
}
