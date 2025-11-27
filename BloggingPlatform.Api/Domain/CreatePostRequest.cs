namespace BloggingPlatform.Api.Domain;

public class CreatePostRequest
{
    public string AuthorId { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Slug { get; set; } = default!;
    public string Content { get; set; } = default!;
    public string Summary { get; set; } = default!;
    public List<string> Tags { get; set; } = new();
    public string Status { get; set; } = "draft";

    public PostStats Stats { get; set; } = new();
}
