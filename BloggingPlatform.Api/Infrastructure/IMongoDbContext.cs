using MongoDB.Driver;

namespace BloggingPlatform.Api.Infrastructure;

public interface IMongoDbContext
{
    IMongoCollection<T> GetCollection<T>(string name);
}
