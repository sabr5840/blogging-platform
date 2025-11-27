using System.Collections.Generic;
using BloggingPlatform.Api.Domain;

namespace BloggingPlatform.Api.Application.Commands;

public record CreatePostCommand(
    string BlogId,
    string AuthorId,
    string Title,
    string Slug,
    string Content,
    string Summary,
    List<string> Tags,
    string Status,
    PostStats Stats
);
