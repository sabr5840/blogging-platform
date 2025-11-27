using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BloggingPlatform.Api.Domain;

public class Blog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string OwnerId { get; set; } = default!;

    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = true;
    public List<string> Tags { get; set; } = new();

    public BlogStats Stats { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BlogStats
{
    public int PostCount { get; set; }
    public int FollowerCount { get; set; }
}
