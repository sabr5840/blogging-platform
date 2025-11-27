using BloggingPlatform.Api.Domain;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public class MongoBlogRepository : IBlogRepository
{
    private readonly IMongoCollection<Blog> _blogs;

    public MongoBlogRepository(IMongoDbContext context)
    {
        _blogs = context.GetCollection<Blog>("blogs");
    }

    public async Task<Blog> CreateAsync(Blog blog)
    {
        await _blogs.InsertOneAsync(blog);
        return blog;
    }

    public async Task<Blog?> GetByIdAsync(string id)
    {
        return await _blogs
            .Find(b => b.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Blog>> GetByOwnerAsync(string ownerId)
    {
        return await _blogs
            .Find(b => b.OwnerId == ownerId)
            .ToListAsync();
    }

    public async Task UpdateAsync(Blog blog)
    {
        await _blogs.ReplaceOneAsync(b => b.Id == blog.Id, blog);
    }

    public async Task DeleteAsync(string id)
    {
        await _blogs.DeleteOneAsync(b => b.Id == id);
    }
}
