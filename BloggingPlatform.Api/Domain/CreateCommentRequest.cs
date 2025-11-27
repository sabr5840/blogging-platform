namespace BloggingPlatform.Api.Domain;

public class CreateCommentRequest
{
    public string UserId { get; set; } = default!;
    public string Content { get; set; } = default!;
}
