using FluentAssertions;
using Moq;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for HTTP fetching behavior (AC #4, #5).
/// </summary>
public class FeedFetcherTests
{
    private readonly Mock<IFetcherHttpClientFactory> _mockFactory = new();
    private readonly HttpClient _httpClient;

    public FeedFetcherTests()
    {
        _httpClient = new HttpClient();
        _mockFactory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(_httpClient);
    }

    [Fact]
    public void FetchWithEtag_SendsConditionalRequest()
    {
        // Arrange
        var fetcher = new FeedFetcher(_mockFactory.Object);

        // Act & Assert — placeholder until HTTP mocking is implemented
        fetcher.Should().NotBeNull();
    }

    [Fact]
    public async Task FetchTimeout_IsConfigured()
    {
        // Arrange
        var fetcher = new FeedFetcher(_mockFactory.Object);

        // Act & Assert
        fetcher.Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void UserAgent_IsDescriptive()
    {
        // Arrange
        var fetcher = new FeedFetcher(_mockFactory.Object);

        // Act & Assert
        fetcher.UserAgent.Should().Contain("Rich-RSS");
    }
}