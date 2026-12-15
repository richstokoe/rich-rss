using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for tenant isolation (AC #7).
/// </summary>
public class TenantIsolationTests
{
    [Fact]
    public void FeedsAreScopedToTenant()
    {
        // Arrange
        var store = new InMemoryFeedStore();
        var tenantA = "tenant-a";
        var tenantB = "tenant-b";

        // Act
        store.Add(new FeedRegistration { Url = "https://a.com/rss", TenantId = tenantA });
        store.Add(new FeedRegistration { Url = "https://b.com/rss", TenantId = tenantB });

        // Assert
        var feedsForA = store.GetFeeds(tenantA);
        var feedsForB = store.GetFeeds(tenantB);

        feedsForA.Should().HaveCount(1);
        feedsForA[0].Url.Should().Be("https://a.com/rss");
        
        feedsForB.Should().HaveCount(1);
        feedsForB[0].Url.Should().Be("https://b.com/rss");
    }

    [Fact]
    public void ArticlesAreScopedToTenant()
    {
        // Arrange
        var store = new InMemoryArticleStore();
        var tenantA = "tenant-a";
        var tenantB = "tenant-b";

        // Act
        store.Add(new Article { TenantId = tenantA, Title = "A's article" });
        store.Add(new Article { TenantId = tenantB, Title = "B's article" });

        // Assert
        var articlesForA = store.GetArticles(tenantA);
        var articlesForB = store.GetArticles(tenantB);

        articlesForA.Should().HaveCount(1);
        articlesForA[0].Title.Should().Be("A's article");
        
        articlesForB.Should().HaveCount(1);
        articlesForB[0].Title.Should().Be("B's article");
    }

    [Fact]
    public void DefaultTenant_IsUsedWhenNotSpecified()
    {
        // Arrange
        var store = new InMemoryFeedStore();

        // Act — no tenant specified, should use default
        store.Add(new FeedRegistration { Url = "https://default.com/rss" });

        // Assert
        var feeds = store.GetFeeds(FeedRegistration.DefaultTenantId);
        feeds.Should().HaveCount(1);
    }
}