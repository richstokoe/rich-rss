using System;
using System.Collections.Generic;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for SQLite-backed feed and article storage (AC #7: tenant-scoped persistence).
/// </summary>
public class SqliteStoreTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteStore _store;

    public SqliteStoreTests()
    {
        // Use a unique file-based SQLite database for each test
        _dbPath = Path.Combine(Path.GetTempPath(), $"richrss-test-{Guid.NewGuid()}.db");
        var connectionString = $"Data Source={_dbPath}";
        
        _store = new SqliteStore(connectionString);
    }

    public void Dispose()
    {
        // Clean up test database file
        if (File.Exists(_dbPath))
        {
            try
            {
                File.Delete(_dbPath);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    [Fact]
    public void Constructor_WithNullConnectionString_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SqliteStore(null!));
    }

    [Fact]
    public void Add_FeedRegistration_PersistsFeed()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var retrieved = _store.GetFeeds(FeedRegistration.DefaultTenantId);
        
        retrieved.Should().HaveCount(1);
        retrieved[0].Id.Should().Be(feed.Id);
        retrieved[0].Url.Should().Be(feed.Url);
        retrieved[0].TenantId.Should().Be(feed.TenantId);
    }

    [Fact]
    public void GetFeeds_ReturnsEmptyList_WhenNoFeedsExist()
    {
        var feeds = _store.GetFeeds(FeedRegistration.DefaultTenantId);
        
        feeds.Should().BeEmpty();
    }

    [Fact]
    public void GetFeeds_FiltersByTenantId()
    {
        var feed1 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://tenant1.com/feed.xml",
            TenantId = "tenant-1",
            CreatedAt = DateTime.UtcNow
        };

        var feed2 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://tenant2.com/feed.xml",
            TenantId = "tenant-2",
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed1);
        _store.Add(feed2);

        var tenant1Feeds = _store.GetFeeds("tenant-1");
        var tenant2Feeds = _store.GetFeeds("tenant-2");

        tenant1Feeds.Should().HaveCount(1);
        tenant1Feeds[0].Url.Should().Be(feed1.Url);

        tenant2Feeds.Should().HaveCount(1);
        tenant2Feeds[0].Url.Should().Be(feed2.Url);
    }

    [Fact]
    public void Remove_DeletesFeedAndReturnsTrue()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var removed = _store.Remove(feed.Id);

        removed.Should().BeTrue();
        _store.GetFeeds(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public void Remove_ReturnsFalse_WhenFeedDoesNotExist()
    {
        var removed = _store.Remove("non-existent-id");

        removed.Should().BeFalse();
    }

    [Fact]
    public void Add_Article_PersistsArticle()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var article = new Article
        {
            Id = Guid.NewGuid().ToString(),
            GUID = "unique-guid-123",
            Title = "Test Article",
            Link = "https://example.com/article",
            PublishedAt = DateTime.UtcNow,
            Author = "Test Author",
            Summary = "This is a test article.",
            Content = "<p>Full content here.</p>",
            FeedId = feed.Id,
            TenantId = FeedRegistration.DefaultTenantId
        };

        _store.Add(article);

        var retrieved = _store.GetArticles(FeedRegistration.DefaultTenantId);

        retrieved.Should().HaveCount(1);
        retrieved[0].Title.Should().Be(article.Title);
        retrieved[0].GUID.Should().Be(article.GUID);
        retrieved[0].Author.Should().Be(article.Author);
    }

    [Fact]
    public void Add_Article_HandlesNullOptionalFields()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var article = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Minimal Article",
            Link = "https://example.com/minimal",
            FeedId = feed.Id,
            TenantId = FeedRegistration.DefaultTenantId
            // GUID, PublishedAt, Author, Summary, Content are null
        };

        _store.Add(article);

        var retrieved = _store.GetArticles(FeedRegistration.DefaultTenantId);

        retrieved.Should().HaveCount(1);
        retrieved[0].GUID.Should().BeNull();
        retrieved[0].PublishedAt.Should().BeNull();
        retrieved[0].Author.Should().BeNull();
    }

    [Fact]
    public void GetArticles_ReturnsEmptyList_WhenNoArticlesExist()
    {
        var articles = _store.GetArticles(FeedRegistration.DefaultTenantId);

        articles.Should().BeEmpty();
    }

    [Fact]
    public void GetArticles_FiltersByTenantId()
    {
        var feed1 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://tenant1.com/feed.xml",
            TenantId = "tenant-1",
            CreatedAt = DateTime.UtcNow
        };

        var feed2 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://tenant2.com/feed.xml",
            TenantId = "tenant-2",
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed1);
        _store.Add(feed2);

        var article1 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Tenant 1 Article",
            Link = "https://tenant1.com/article",
            FeedId = feed1.Id,
            TenantId = "tenant-1"
        };

        var article2 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Tenant 2 Article",
            Link = "https://tenant2.com/article",
            FeedId = feed2.Id,
            TenantId = "tenant-2"
        };

        _store.Add(article1);
        _store.Add(article2);

        var tenant1Articles = _store.GetArticles("tenant-1");
        var tenant2Articles = _store.GetArticles("tenant-2");

        tenant1Articles.Should().HaveCount(1);
        tenant1Articles[0].Title.Should().Be(article1.Title);

        tenant2Articles.Should().HaveCount(1);
        tenant2Articles[0].Title.Should().Be(article2.Title);
    }

    [Fact]
    public void Remove_Feed_CascadesDeleteToArticles()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var article = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Test Article",
            Link = "https://example.com/article",
            FeedId = feed.Id,
            TenantId = FeedRegistration.DefaultTenantId
        };

        _store.Add(article);

        var removed = _store.Remove(feed.Id);

        removed.Should().BeTrue();
        _store.GetArticles(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public void GetFeeds_ReturnsOrderedByCreatedAtDescending()
    {
        var olderFeed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/older.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow.AddHours(-2)
        };

        var newerFeed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/newer.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(olderFeed);
        _store.Add(newerFeed);

        var feeds = _store.GetFeeds(FeedRegistration.DefaultTenantId);

        feeds.Should().HaveCount(2);
        feeds[0].Url.Should().Be(newerFeed.Url); // Newest first
        feeds[1].Url.Should().Be(olderFeed.Url);
    }

    [Fact]
    public void GetArticles_ReturnsOrderedByPublishedAtDescending()
    {
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        _store.Add(feed);

        var olderArticle = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Older Article",
            Link = "https://example.com/older",
            PublishedAt = DateTime.UtcNow.AddHours(-2),
            FeedId = feed.Id,
            TenantId = FeedRegistration.DefaultTenantId
        };

        var newerArticle = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Newer Article",
            Link = "https://example.com/newer",
            PublishedAt = DateTime.UtcNow,
            FeedId = feed.Id,
            TenantId = FeedRegistration.DefaultTenantId
        };

        _store.Add(olderArticle);
        _store.Add(newerArticle);

        var articles = _store.GetArticles(FeedRegistration.DefaultTenantId);

        articles.Should().HaveCount(2);
        articles[0].Title.Should().Be(newerArticle.Title); // Newest first
        articles[1].Title.Should().Be(olderArticle.Title);
    }
}