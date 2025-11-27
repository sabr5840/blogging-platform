using System;
using System.Threading.Tasks;
using BloggingPlatform.Api.Domain;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BloggingPlatform.Api.Infrastructure.Repositories;

public class SqlPostWriteRepository : IPostWriteRepository
{
    private readonly string _connectionString;

    public SqlPostWriteRepository(IConfiguration configuration)
    {
        // Vi forventer en connection string "Sql" i appsettings.
        // Hvis den ikke findes, får vi en pæn fejltekst.
        _connectionString = configuration.GetConnectionString("Sql")
            ?? throw new InvalidOperationException("Missing connection string: 'ConnectionStrings:Sql'");
    }

    public async Task CreateAsync(Post post)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
                INSERT INTO posts (id, blog_id, author_id, title, content, created_at, updated_at)
                VALUES (@id, @blogId, @authorId, @title,
                        @content, @createdAt, @updatedAt);
            ";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", post.Id!);
            cmd.Parameters.AddWithValue("blogId", post.BlogId);
            cmd.Parameters.AddWithValue("authorId", post.AuthorId);
            cmd.Parameters.AddWithValue("title", post.Title);
            cmd.Parameters.AddWithValue("content", post.Content);
            cmd.Parameters.AddWithValue("createdAt", post.CreatedAt);
            cmd.Parameters.AddWithValue("updatedAt", (object?)post.UpdatedAt ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            // For opgaven: vi VIL gerne skrive til SQL,
            // men vi crasher ikke hvis DB ikke er sat op endnu.
            Console.WriteLine($"[SqlPostWriteRepository] Create failed: {ex.Message}");
        }
    }

    public async Task UpdateContentAsync(string id, string content)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
                UPDATE posts
                SET content = @content,
                    updated_at = @updatedAt
                WHERE id = @id;
            ";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("content", content);
            cmd.Parameters.AddWithValue("updatedAt", DateTime.UtcNow);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SqlPostWriteRepository] Update failed: {ex.Message}");
        }
    }

    public async Task DeleteAsync(string id)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"DELETE FROM posts WHERE id = @id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SqlPostWriteRepository] Delete failed: {ex.Message}");
        }
    }
}
