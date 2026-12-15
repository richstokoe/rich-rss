using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for feed health status tracking (AC #4). Per-feed failure isolation at the
/// pipeline level is covered in FeedIngestionServiceTests.
/// </summary>
public class ErrorIsolationTests
{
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