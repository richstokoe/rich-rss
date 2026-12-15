using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for per-feed error isolation (AC #4).
/// </summary>
public class ErrorIsolationTests
{
    [Fact]
    public void OneFailingFeed_DoesNotBlockOthers()
    {
        // Arrange
        var feeds = new List<FeedRegistration>
        {
            new FeedRegistration { Url = "https://good-feed.com/rss", TenantId = "t1" },
            new FeedRegistration { Url = "https://bad-feed.com/rss", TenantId = "t1" },
            new FeedRegistration { Url = "https://another-good.com/atom", TenantId = "t1" }
        };

        var orchestrator = new FeedOrchestrator();

        // Act — simulate one feed failing
        var results = orchestrator.ProcessFeeds(feeds, (feed) =>
        {
            if (feed.Url.Contains("bad-feed"))
                throw new HttpRequestException("Connection refused");
            
            return Task.FromResult(new FetchResult { IsSuccess = true, Articles = new List<Article>() });
        });

        // Assert — good feeds succeed, bad feed is recorded as failed
        results.Should().HaveCount(3);
        
        var goodResults = results.Where(r => r.IsSuccess).ToList();
        goodResults.Should().HaveCount(2);
        
        var failedResult = results.First(r => !r.IsSuccess);
        failedResult.ErrorMessage.Should().Contain("Connection refused");
    }

    [Fact]
    public void FailedFeed_RecordsStatusAndError()
    {
        // Arrange
        var feed = new FeedRegistration { Url = "https://example.com/rss", TenantId = "t1" };
        var statusTracker = new FeedStatusTracker();

        // Act
        statusTracker.RecordFailure(feed, "Timeout after 10s");

        // Assert
        var status = statusTracker.GetStatus(feed.Id);
        status.Should().NotBeNull();
        status!.IsHealthy.Should().BeFalse();
        status.LastError.Should().Be("Timeout after 10s");
        status.LastFailureAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void RecoveredFeed_ResetsStatus()
    {
        // Arrange
        var feed = new FeedRegistration { Url = "https://example.com/rss", TenantId = "t1" };
        var statusTracker = new FeedStatusTracker();
        
        statusTracker.RecordFailure(feed, "Temporary error");

        // Act
        statusTracker.RecordSuccess(feed);

        // Assert
        var status = statusTracker.GetStatus(feed.Id);
        status!.IsHealthy.Should().BeTrue();
        status.LastError.Should().BeNull();
    }
}