using System;
using BloggingPlatform.Api.Domain;
using BloggingPlatform.Api.Domain.Events;
using BloggingPlatform.Api.Infrastructure;
using BloggingPlatform.Api.Infrastructure.Repositories;
using BloggingPlatform.Api.Application;
using BloggingPlatform.Api.Application.Interfaces;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// ===========================
//        MONGO SETTINGS
// ===========================
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection(MongoDbSettings.SectionName));

// ===========================
//   INFRASTRUCTURE (MongoDB)
// ===========================
builder.Services.AddSingleton<IMongoDbContext, MongoDbContext>();
builder.Services.AddScoped<IBlogRepository, MongoBlogRepository>();
builder.Services.AddScoped<IPostRepository, MongoPostRepository>();

// ===========================
//        REDIS / CACHE
// ===========================

var redisConnectionString =
    builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnectionString));

builder.Services.AddSingleton<IPostCache, RedisPostCache>();
builder.Services.AddSingleton<ICommentRateLimiter, RedisCommentRateLimiter>();
builder.Services.AddScoped<IPostSearchService, RedisPostSearchService>();

// ===========================
//        SQL WRITE-SIDE
// ===========================

builder.Services.AddScoped<IPostWriteRepository, SqlPostWriteRepository>();

// ===========================
//   DOMAIN EVENTS / CQRS
// ===========================

// Lokal "message queue" til synkronisering mellem write- og read-side
builder.Services.AddSingleton<IDomainEventBus, InMemoryDomainEventBus>();

// Commands = write-side (SQL + events)
builder.Services.AddScoped<IPostCommandService, PostCommandService>();

// Queries = read-side (MongoDB)
builder.Services.AddScoped<IPostQueryService, PostQueryService>();

// ===========================
//     SWAGGER / PIPELINE
// ===========================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ===========================
//   DOMAIN EVENT HANDLERS
//   (synk mellem SQL og Mongo/Redis)
// ===========================

var eventBus = app.Services.GetRequiredService<IDomainEventBus>();
var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();

// Når en post er oprettet i SQL, skal read-side opdateres
eventBus.RegisterHandler<PostCreatedEvent>(async ev =>
{
    using var scope = scopeFactory.CreateScope();
    var mongoPosts = scope.ServiceProvider.GetRequiredService<IPostRepository>();
    var cache = scope.ServiceProvider.GetRequiredService<IPostCache>();
    var search = scope.ServiceProvider.GetRequiredService<IPostSearchService>();

    // 1) Skriv til Mongo (read-model)
    await mongoPosts.CreateAsync(ev.Post);

    // 2) Opdater cache
    await cache.SetPostAsync(ev.Post, TimeSpan.FromMinutes(5));

    // 3) Indexér i RediSearch
    await search.IndexPostAsync(ev.Post);
});

// Når indholdet ændres, skal Mongo + cache + search følge med
eventBus.RegisterHandler<PostContentUpdatedEvent>(async ev =>
{
    using var scope = scopeFactory.CreateScope();
    var mongoPosts = scope.ServiceProvider.GetRequiredService<IPostRepository>();
    var cache = scope.ServiceProvider.GetRequiredService<IPostCache>();
    var search = scope.ServiceProvider.GetRequiredService<IPostSearchService>();

    // 1) Opdater Mongo
    await mongoPosts.UpdateContentAsync(ev.PostId, ev.NewContent);

    // 2) Invalider cache
    await cache.InvalidatePostAsync(ev.PostId);

    // 3) Hent opdateret post og reindex
    var updated = await mongoPosts.GetByIdAsync(ev.PostId);
    if (updated is not null)
    {
        await search.IndexPostAsync(updated);
    }
});

// Når en post slettes på write-siden, ryd op på read-siden
eventBus.RegisterHandler<PostDeletedEvent>(async ev =>
{
    using var scope = scopeFactory.CreateScope();
    var mongoPosts = scope.ServiceProvider.GetRequiredService<IPostRepository>();
    var cache = scope.ServiceProvider.GetRequiredService<IPostCache>();
    var search = scope.ServiceProvider.GetRequiredService<IPostSearchService>();

    await mongoPosts.DeleteAsync(ev.PostId);
    await cache.InvalidatePostAsync(ev.PostId);
    await search.RemovePostAsync(ev.PostId);
});

// ===========================
//   MIDDLEWARE
// ===========================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ===========================
//        BLOG ENDPOINTS
// ===========================

// Create blog (write direkte til Mongo)
app.MapPost("/blogs", async (Blog blog, IBlogRepository repo) =>
{
    var created = await repo.CreateAsync(blog);
    return Results.Created($"/blogs/{created.Id}", created);
});

// Get blog by id (read fra Mongo)
app.MapGet("/blogs/{id}", async (string id, IBlogRepository repo) =>
{
    var blog = await repo.GetByIdAsync(id);
    return blog is null ? Results.NotFound() : Results.Ok(blog);
});

// Delete blog
app.MapDelete("/blogs/{id}", async (string id, IBlogRepository repo) =>
{
    await repo.DeleteAsync(id);
    return Results.NoContent();
});

// ===========================
//        POST ENDPOINTS
// ===========================

// CREATE post – WRITE side (SQL via commands + events)
app.MapPost("/blogs/{blogId}/posts",
    async (string blogId,
           Post post,
           IPostCommandService commands) =>
{
    var created = await commands.CreatePostAsync(blogId, post);
    return Results.Created($"/posts/{created.Id}", created);
});

// GET single post – READ side (Mongo) + cache
app.MapGet("/posts/{id}",
    async (string id,
           IPostQueryService queries,
           IPostCache cache) =>
{
    // 1) Prøv cache
    var cached = await cache.GetPostAsync(id);
    if (cached is not null)
    {
        return Results.Ok(cached);
    }

    // 2) Ellers læs via query-service (Mongo)
    var post = await queries.GetPostByIdAsync(id);
    if (post is null)
    {
        return Results.NotFound();
    }

    // 3) Backfill cache
    await cache.SetPostAsync(post, TimeSpan.FromMinutes(5));

    return Results.Ok(post);
});

// UPDATE post content – WRITE side (SQL via commands + events)
app.MapPut("/posts/{id}/content",
    async (string id,
           UpdatePostContentRequest request,
           IPostCommandService commands) =>
{
    await commands.UpdatePostContentAsync(id, request.Content);
    return Results.NoContent();
});

// DELETE post – WRITE side (SQL via commands + events)
app.MapDelete("/posts/{id}",
    async (string id,
           IPostCommandService commands) =>
{
    await commands.DeletePostAsync(id);
    return Results.NoContent();
});

// GET posts for a blog – READ side (Mongo)
app.MapGet("/blogs/{blogId}/posts",
    async (string blogId,
           IPostQueryService queries) =>
{
    var posts = await queries.GetPostsForBlogAsync(blogId);
    return Results.Ok(posts);
});

// ===========================
//      COMMENT ENDPOINT
//   (med Redis rate limiting)
// ===========================

app.MapPost("/posts/{postId}/comments",
    async (string postId,
           CreateCommentRequest request,
           ICommentRateLimiter rateLimiter) =>
{
    var allowed = await rateLimiter.CanPostCommentAsync(request.UserId);

    if (!allowed)
    {
        return Results.Problem(
            statusCode: 429,
            title: "Rate limit exceeded",
            detail: "You have posted too many comments. Please try again later.");
    }

    var comment = new
    {
        Id = Guid.NewGuid().ToString("N"),
        PostId = postId,
        AuthorId = request.UserId,
        Content = request.Content,
        CreatedAt = DateTime.UtcNow
    };

    return Results.Created($"/posts/{postId}/comments/{comment.Id}", comment);
});

// ===========================
//      SEARCH ENDPOINT
// ===========================

app.MapGet("/posts/search",
    async (string q, IPostSearchService search) =>
{
    if (string.IsNullOrWhiteSpace(q))
    {
        return Results.BadRequest("Query parameter 'q' is required.");
    }

    var results = await search.SearchPostsAsync(q, 0, 10);
    return Results.Ok(results);
});

app.Run();

// ===========================
//   REQUEST MODELS (DTOs)
// ===========================

public class UpdatePostContentRequest
{
    public string Content { get; set; } = default!;
}
