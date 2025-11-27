namespace BloggingPlatform.Api.Infrastructure;

public class MongoDbSettings
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = null!;
    public string DatabaseName { get; set; } = null!;

    // Samlingnavne til Mongo
    public string BlogsCollectionName { get; set; } = "Blogs";
    public string PostsCollectionName { get; set; } = "Posts";
}
