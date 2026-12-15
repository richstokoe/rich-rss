using System;
using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for in-memory feed and article stores.
/// </summary>
public class InMemoryStoreTests
{
    [Fact]
    public void InMemoryFeedStore_Add_PersistsFeed()
    {
        var store = new InMemoryFeedStore();
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        store.Add(feed);

        var retrieved = store.GetFeeds(FeedRegistration.DefaultTenantId);

        retrieved.Should().HaveCount(1);
        retrieved[0].Url.Should().Be(feed.Url);
    }

    [Fact]
    public void InMemoryFeedStore_GetFeeds_ReturnsEmptyList_WhenNoFeedsExist()
    {
        var store = new InMemoryFeedStore();

        var feeds = store.GetFeeds(FeedRegistration.DefaultTenantId);

        feeds.Should().BeEmpty();
    }

    [Fact]
    public void InMemoryFeedStore_GetFeeds_FiltersByTenantId()
    {
        var store = new InMemoryFeedStore();
        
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

        store.Add(feed1);
        store.Add(feed2);

        var tenant1Feeds = store.GetFeeds("tenant-1");
        var tenant2Feeds = store.GetFeeds("tenant-2");

        tenant1Feeds.Should().HaveCount(1);
        tenant1Feeds[0].Url.Should().Be(feed1.Url);

        tenant2Feeds.Should().HaveCount(1);
        tenant2Feeds[0].Url.Should().Be(feed2.Url);
    }

    [Fact]
    public void InMemoryFeedStore_Remove_DeletesFeedAndReturnsTrue()
    {
        var store = new InMemoryFeedStore();
        var feed = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        store.Add(feed);

        var removed = store.Remove(feed.Id);

        removed.Should().BeTrue();
        store.GetFeeds(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public void InMemoryFeedStore_Remove_ReturnsFalse_WhenFeedDoesNotExist()
    {
        var store = new InMemoryFeedStore();

        var removed = store.Remove("non-existent-id");

        removed.Should().BeFalse();
    }

    [Fact]
    public void InMemoryArticleStore_Add_PersistsArticle()
    {
        var store = new InMemoryArticleStore();
        var article = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Test Article",
            Link = "https://example.com/article",
            TenantId = FeedRegistration.DefaultTenantId,
            FeedId = Guid.NewGuid().ToString()
        };

        store.Add(article);

        var retrieved = store.GetArticles(FeedRegistration.DefaultTenantId);

        retrieved.Should().HaveCount(1);
        retrieved[0].Title.Should().Be(article.Title);
    }

    [Fact]
    public void InMemoryArticleStore_GetArticles_ReturnsEmptyList_WhenNoArticlesExist()
    {
        var store = new InMemoryArticleStore();

        var articles = store.GetArticles(FeedRegistration.DefaultTenantId);

        articles.Should().BeEmpty();
    }

    [Fact]
    public void InMemoryArticleStore_GetArticles_FiltersByTenantId()
    {
        var store = new InMemoryArticleStore();
        
        var article1 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Tenant 1 Article",
            Link = "https://tenant1.com/article",
            TenantId = "tenant-1",
            FeedId = Guid.NewGuid().ToString()
        };

        var article2 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Tenant 2 Article",
            Link = "https://tenant2.com/article",
            TenantId = "tenant-2",
            FeedId = Guid.NewGuid().ToString()
        };

        store.Add(article1);
        store.Add(article2);

        var tenant1Articles = store.GetArticles("tenant-1");
        var tenant2Articles = store.GetArticles("tenant-2");

        tenant1Articles.Should().HaveCount(1);
        tenant1Articles[0].Title.Should().Be(article1.Title);

        tenant2Articles.Should().HaveCount(1);
        tenant2Articles[0].Title.Should().Be(article2.Title);
    }

    [Fact]
    public void InMemoryFeedStore_Add_MultipleFeedsToSameTenant()
    {
        var store = new InMemoryFeedStore();
        
        var feed1 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed1.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow
        };

        var feed2 = new FeedRegistration
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com/feed2.xml",
            TenantId = FeedRegistration.DefaultTenantId,
            CreatedAt = DateTime.UtcNow.AddMinutes(-1)
        };

        store.Add(feed1);
        store.Add(feed2);

        var feeds = store.GetFeeds(FeedRegistration.DefaultTenantId);

        feeds.Should().HaveCount(2);
    }

    [Fact]
    public void InMemoryArticleStore_Add_MultipleArticlesToSameTenant()
    {
        var store = new InMemoryArticleStore();
        
        var article1 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Article 1",
            Link = "https://example.com/article1",
            TenantId = FeedRegistration.DefaultTenantId,
            FeedId = Guid.NewGuid().ToString()
        };

        var article2 = new Article
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Article 2",
            Link = "https://example.com/article2",
            TenantId = FeedRegistration.DefaultTenantId,
            FeedId = Guid.NewGuid().ToString()
        };

        store.Add(article1);
        store.Add(article2);

        var articles = store.GetArticles(FeedRegistration.DefaultTenantId);

        articles.Should().HaveCount(2);
    }
}