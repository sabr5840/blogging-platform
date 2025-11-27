namespace BloggingPlatform.Api.Application.Commands;

public record UpdatePostContentCommand(
    string PostId,
    string NewContent
);
