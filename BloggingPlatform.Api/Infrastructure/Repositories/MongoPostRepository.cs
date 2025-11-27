using BloggingPlatform.Api.Domain;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public class MongoPostRepository : IPostRepository
{
    private readonly IMongoCollection<Post> _posts;

    public MongoPostRepository(IOptions<MongoDbSettings> mongoOptions)
    {
        var settings = mongoOptions.Value;

        var client = new MongoClient(settings.ConnectionString);
        var database = client.GetDatabase(settings.DatabaseName);

        // Sørg for at PostsCollectionName findes i MongoDbSettings
        _posts = database.GetCollection<Post>(settings.PostsCollectionName);
    }

    public async Task<Post> CreateAsync(Post post)
    {
        await _posts.InsertOneAsync(post);
        return post;
    }

    public async Task<Post?> GetByIdAsync(string id)
    {
        var filter = Builders<Post>.Filter.Eq(p => p.Id, id);
        return await _posts.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<Post>> GetByBlogAsync(string blogId)
    {
        var filter = Builders<Post>.Filter.Eq(p => p.BlogId, blogId);
        var list = await _posts.Find(filter).ToListAsync();
        return list;
    }

    public async Task UpdateContentAsync(string id, string content)
    {
        var update = Builders<Post>.Update
            .Set(p => p.Content, content)
            .Set(p => p.UpdatedAt, DateTime.UtcNow);

        await _posts.UpdateOneAsync(p => p.Id == id, update);
    }

    public async Task DeleteAsync(string id)
    {
        await _posts.DeleteOneAsync(p => p.Id == id);
    }
}
