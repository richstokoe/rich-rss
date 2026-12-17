using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Rich_RSS.Feeding;

/// <summary>
/// SQLite-backed implementation of IFeedStore and IArticleStore.
/// </summary>
public class SqliteStore : IFeedStore, IArticleStore
{
    private readonly string _connectionString;

    public SqliteStore(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        InitializeSchema();
    }

    private void InitializeSchema()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // Feeds table
        var createFeedsTable = @"
            CREATE TABLE IF NOT EXISTS Feeds (
                Id TEXT PRIMARY KEY,
                Url TEXT NOT NULL,
                TenantId TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );";
        
        using var cmdFeeds = connection.CreateCommand();
        cmdFeeds.CommandText = createFeedsTable;
        cmdFeeds.ExecuteNonQuery();

        // Articles table
        var createArticlesTable = @"
            CREATE TABLE IF NOT EXISTS Articles (
                Id TEXT PRIMARY KEY,
                GUID TEXT,
                Title TEXT NOT NULL,
                Link TEXT NOT NULL,
                PublishedAt TEXT,
                Author TEXT,
                Summary TEXT,
                Content TEXT,
                ThumbnailUrl TEXT,
                FeedId TEXT NOT NULL,
                TenantId TEXT NOT NULL,
                FOREIGN KEY (FeedId) REFERENCES Feeds(Id) ON DELETE CASCADE
            );";

        using var cmdArticles = connection.CreateCommand();
        cmdArticles.CommandText = createArticlesTable;
        cmdArticles.ExecuteNonQuery();

        // Migration: Add ThumbnailUrl column if it doesn't exist (for existing databases)
        try
        {
            var checkColumn = @"SELECT 1 FROM sqlite_master WHERE type='table' AND name='Articles';";
            using var cmdCheck = connection.CreateCommand();
            cmdCheck.CommandText = checkColumn;
            var hasTable = cmdCheck.ExecuteScalar() != null;
            
            if (hasTable)
            {
                var columnExists = @"SELECT 1 FROM pragma_table_info('Articles') WHERE name='ThumbnailUrl';";
                using var cmdColumn = connection.CreateCommand();
                cmdColumn.CommandText = columnExists;
                var hasColumn = cmdColumn.ExecuteScalar() != null;
                
                if (!hasColumn)
                {
                    var alterTable = @"ALTER TABLE Articles ADD COLUMN ThumbnailUrl TEXT;";
                    using var cmdAlter = connection.CreateCommand();
                    cmdAlter.CommandText = alterTable;
                    cmdAlter.ExecuteNonQuery();
                }
            }
        }
        catch (Exception ex)
        {
            // Log migration error but don't fail initialization
            System.Diagnostics.Debug.WriteLine($"Migration warning: {ex.Message}");
        }

        // Indexes for common queries
        var createFeedsIndex = @"
            CREATE INDEX IF NOT EXISTS IX_Feeds_TenantId ON Feeds(TenantId);";
        
        using var cmdFeedsIndex = connection.CreateCommand();
        cmdFeedsIndex.CommandText = createFeedsIndex;
        cmdFeedsIndex.ExecuteNonQuery();

        var createArticlesIndex = @"
            CREATE INDEX IF NOT EXISTS IX_Articles_TenantId_FeedId ON Articles(TenantId, FeedId);";
        
        using var cmdArticlesIndex = connection.CreateCommand();
        cmdArticlesIndex.CommandText = createArticlesIndex;
        cmdArticlesIndex.ExecuteNonQuery();
    }

    // IFeedStore implementation

    public void Add(FeedRegistration feed)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Feeds (Id, Url, TenantId, CreatedAt)
            VALUES ($id, $url, $tenantId, $createdAt);";

        command.Parameters.AddWithValue("$id", feed.Id);
        command.Parameters.AddWithValue("$url", feed.Url);
        command.Parameters.AddWithValue("$tenantId", feed.TenantId);
        command.Parameters.AddWithValue("$createdAt", feed.CreatedAt.ToString("o"));

        command.ExecuteNonQuery();
    }

    public List<FeedRegistration> GetFeeds(string tenantId)
    {
        var feeds = new List<FeedRegistration>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, Url, TenantId, CreatedAt
            FROM Feeds
            WHERE TenantId = $tenantId
            ORDER BY CreatedAt DESC;";

        command.Parameters.AddWithValue("$tenantId", tenantId);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            feeds.Add(new FeedRegistration
            {
                Id = reader.GetString(0),
                Url = reader.GetString(1),
                TenantId = reader.GetString(2),
                CreatedAt = DateTime.Parse(reader.GetString(3))
            });
        }

        return feeds;
    }

    public bool Remove(string feedId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // Delete articles first (foreign key constraint will handle cascade, but explicit is safer)
        var deleteArticlesCommand = connection.CreateCommand();
        deleteArticlesCommand.CommandText = @"
            DELETE FROM Articles
            WHERE FeedId = $feedId;";
        
        deleteArticlesCommand.Parameters.AddWithValue("$feedId", feedId);
        deleteArticlesCommand.ExecuteNonQuery();

        // Delete the feed
        var deleteFeedCommand = connection.CreateCommand();
        deleteFeedCommand.CommandText = @"
            DELETE FROM Feeds
            WHERE Id = $feedId;";
        
        deleteFeedCommand.Parameters.AddWithValue("$feedId", feedId);
        int rowsAffected = deleteFeedCommand.ExecuteNonQuery();

        return rowsAffected > 0;
    }

    // IArticleStore implementation

    public void Add(Article article)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Articles (Id, GUID, Title, Link, PublishedAt, Author, Summary, Content, ThumbnailUrl, FeedId, TenantId)
            VALUES ($id, $guid, $title, $link, $publishedAt, $author, $summary, $content, $thumbnailUrl, $feedId, $tenantId);";

        command.Parameters.AddWithValue("$id", article.Id);
        command.Parameters.AddWithValue("$guid", (object?)article.GUID ?? DBNull.Value);
        command.Parameters.AddWithValue("$title", article.Title);
        command.Parameters.AddWithValue("$link", article.Link);
        command.Parameters.AddWithValue("$publishedAt", (object?)article.PublishedAt?.ToString("o") ?? DBNull.Value);
        command.Parameters.AddWithValue("$author", (object?)article.Author ?? DBNull.Value);
        command.Parameters.AddWithValue("$summary", (object?)article.Summary ?? DBNull.Value);
        command.Parameters.AddWithValue("$content", (object?)article.Content ?? DBNull.Value);
        command.Parameters.AddWithValue("$thumbnailUrl", (object?)article.ThumbnailUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("$feedId", article.FeedId);
        command.Parameters.AddWithValue("$tenantId", article.TenantId);

        command.ExecuteNonQuery();
    }

    public List<Article> GetArticles(string tenantId)
    {
        var articles = new List<Article>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, GUID, Title, Link, PublishedAt, Author, Summary, Content, ThumbnailUrl, FeedId, TenantId
            FROM Articles
            WHERE TenantId = $tenantId
            ORDER BY PublishedAt DESC;";

        command.Parameters.AddWithValue("$tenantId", tenantId);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            articles.Add(new Article
            {
                Id = reader.GetString(0),
                GUID = reader.IsDBNull(1) ? null : reader.GetString(1),
                Title = reader.GetString(2),
                Link = reader.GetString(3),
                PublishedAt = reader.IsDBNull(4) ? null : DateTime.Parse(reader.GetString(4)),
                Author = reader.IsDBNull(5) ? null : reader.GetString(5),
                Summary = reader.IsDBNull(6) ? null : reader.GetString(6),
                Content = reader.IsDBNull(7) ? null : reader.GetString(7),
                ThumbnailUrl = reader.IsDBNull(8) ? null : reader.GetString(8),
                FeedId = reader.GetString(9),
                TenantId = reader.GetString(10)
            });
        }

        return articles;
    }
}