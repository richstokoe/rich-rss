using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for the ingestion pipeline: registration validation, refresh with dedupe,
/// and per-feed failure isolation (AC #1, #3, #4, #6-on-demand).
/// </summary>
public class FeedIngestionServiceTests
{
    private readonly FakeFetcher _fetcher = new();
    private readonly InMemoryFeedStore _feedStore = new();
    private readonly InMemoryArticleStore _articleStore = new();
    private readonly FeedStatusTracker _statusTracker = new();
    private readonly FeedIngestionService _service;

    public FeedIngestionServiceTests()
    {
        _service = new FeedIngestionService(_fetcher, _feedStore, _articleStore, _statusTracker);
    }

    [Fact]
    public async Task Register_ValidRss2Feed_IsStoredAndHealthy()
    {
        // Arrange
        var url = "https://example.com/feed.xml";
        _fetcher.Responses[url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };

        // Act
        var result = await _service.RegisterAsync(url);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Feed.Should().NotBeNull();
        result.Feed!.Url.Should().Be(url);
        
        var storedFeeds = _feedStore.GetFeeds(FeedRegistration.DefaultTenantId);
        storedFeeds.Should().HaveCount(1);

        // Journey 1, step 3: the first fetch runs immediately and articles are stored.
        var articles = _articleStore.GetArticles(FeedRegistration.DefaultTenantId);
        articles.Should().HaveCount(2);
        articles.All(a => a.FeedId == result.Feed!.Id).Should().BeTrue();

        var status = _statusTracker.GetStatus(result.Feed.Id);
        status.Should().NotBeNull();
        status!.IsHealthy.Should().BeTrue();
    }

    [Fact]
    public async Task Register_NonHttpUrl_IsRejected()
    {
        // Act
        var result = await _service.RegisterAsync("ftp://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("http or https");
        _feedStore.GetFeeds(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public async Task Register_FetchFailure_ReturnsError()
    {
        // Arrange - Configure fetcher to fail for this URL
        var url = "https://example.com/feed.xml";
        _fetcher.Responses[url] = new FetchResult
        {
            IsSuccess = false,
            ErrorMessage = "Connection refused"
        };

        // Act
        var result = await _service.RegisterAsync(url);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Connection refused");
    }

    [Fact]
    public async Task Register_HtmlPage_IsRejectedAsNotAFeed()
    {
        // Arrange
        var url = "https://example.com/page.html";
        _fetcher.Responses[url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "not-a-feed.html"))
        };

        // Act
        var result = await _service.RegisterAsync(url);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrWhiteSpace();
        _feedStore.GetFeeds(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public async Task Register_MalformedXml_IsRejected()
    {
        // Arrange
        var url = "https://example.com/broken.xml";
        _fetcher.Responses[url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "malformed.xml"))
        };

        // Act
        var result = await _service.RegisterAsync(url);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNull();
        _feedStore.GetFeeds(FeedRegistration.DefaultTenantId).Should().BeEmpty();
    }

    [Fact]
    public async Task Refresh_NewFeed_SavesArticlesScopedToTenantAndFeed()
    {
        // Arrange
        var feed = new FeedRegistration { Url = "https://example.com/feed.xml" };
        _feedStore.Add(feed);
        
        _fetcher.Responses[feed.Url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };

        // Act
        var outcome = await _service.RefreshAsync(feed);

        // Assert
        outcome.IsSuccess.Should().BeTrue();
        outcome.NewArticlesSaved.Should().Be(2);
        
        var articles = _articleStore.GetArticles(FeedRegistration.DefaultTenantId);
        articles.Should().HaveCount(2);
        articles.All(a => a.TenantId == FeedRegistration.DefaultTenantId).Should().BeTrue();
        articles.All(a => a.FeedId == feed.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Refresh_Twice_DoesNotCreateDuplicates()
    {
        // Arrange
        var feed = new FeedRegistration { Url = "https://example.com/feed.xml" };
        _feedStore.Add(feed);
        
        _fetcher.Responses[feed.Url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };

        // Act
        await _service.RefreshAsync(feed);
        var secondOutcome = await _service.RefreshAsync(feed);

        // Assert
        secondOutcome.IsSuccess.Should().BeTrue();
        secondOutcome.NewArticlesSaved.Should().Be(0, "second refresh should find no new articles");
        
        var articles = _articleStore.GetArticles(FeedRegistration.DefaultTenantId);
        articles.Should().HaveCount(2);
    }

    [Fact]
    public async Task Refresh_NotModified_SavesNothingNew()
    {
        // Arrange
        var feed = new FeedRegistration { Url = "https://example.com/feed.xml" };
        _feedStore.Add(feed);
        
        _fetcher.Responses[feed.Url] = new FetchResult
        {
            IsSuccess = true,
            NotModified = true
        };

        // Act
        var outcome = await _service.RefreshAsync(feed);

        // Assert
        outcome.IsSuccess.Should().BeTrue();
        outcome.NotModified.Should().BeTrue();
        outcome.NewArticlesSaved.Should().Be(0);
        
        var status = _statusTracker.GetStatus(feed.Id);
        status!.IsHealthy.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshAll_OneFailingFeed_DoesNotBlockOthers()
    {
        // Arrange
        var feed1 = new FeedRegistration { Url = "https://good1.com/feed.xml" };
        var feed2 = new FeedRegistration { Url = "https://bad.com/feed.xml" };
        var feed3 = new FeedRegistration { Url = "https://good2.com/feed.xml" };
        
        _feedStore.Add(feed1);
        _feedStore.Add(feed2);
        _feedStore.Add(feed3);
        
        _fetcher.Responses[feed1.Url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };
        
        _fetcher.Responses[feed2.Url] = new FetchResult
        {
            IsSuccess = false,
            ErrorMessage = "Connection refused"
        };
        
        _fetcher.Responses[feed3.Url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };

        // Act
        var outcomes = await _service.RefreshAllAsync(FeedRegistration.DefaultTenantId);

        // Assert
        outcomes.Should().HaveCount(3);
        
        var successful = outcomes.Where(o => o.IsSuccess).ToList();
        successful.Should().HaveCount(2, "two feeds should succeed despite one failure");
        
        var failed = outcomes.First(o => !o.IsSuccess);
        failed.ErrorMessage.Should().Contain("Connection refused");
        
        // Verify status tracking
        var feed1Status = _statusTracker.GetStatus(feed1.Id);
        feed1Status!.IsHealthy.Should().BeTrue();
        
        var feed2Status = _statusTracker.GetStatus(feed2.Id);
        feed2Status!.IsHealthy.Should().BeFalse();
        feed2Status.LastError.Should().Contain("Connection refused");
        
        var feed3Status = _statusTracker.GetStatus(feed3.Id);
        feed3Status!.IsHealthy.Should().BeTrue();
    }

    [Fact]
    public async Task Register_AtomFeed_IsParsedWithAtomParser()
    {
        // Arrange
        var url = "https://example.com/atom.xml";
        _fetcher.Responses[url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-atom.xml"))
        };

        // Act
        var result = await _service.RegisterAsync(url);

        // Assert — registration stores the feed and its first articles.
        result.IsSuccess.Should().BeTrue();
        
        var articles = _articleStore.GetArticles(FeedRegistration.DefaultTenantId);
        articles.Should().HaveCount(2, "Atom feed should parse to 2 articles");
    }

    [Fact]
    public async Task RefreshAll_WhenRefreshThrows_CatchesExceptionAndRecordsFailure()
    {
        // Arrange
        var feed1 = new FeedRegistration { Url = "https://good.com/feed.xml" };
        var feed2 = new FeedRegistration { Url = "https://throws.com/feed.xml" };
        
        _feedStore.Add(feed1);
        _feedStore.Add(feed2);
        
        _fetcher.Responses[feed1.Url] = new FetchResult
        {
            IsSuccess = true,
            Content = File.ReadAllText(Path.Combine("Fixtures", "valid-rss2.xml"))
        };

        // Create a fetcher that throws for feed2
        var throwingFetcher = new ThrowingFetcher();
        var serviceWithThrowingFetcher = new FeedIngestionService(throwingFetcher, _feedStore, _articleStore, _statusTracker);
        
        // Act - this should catch the exception from RefreshAsync and record failure
        var outcomes = await serviceWithThrowingFetcher.RefreshAllAsync(FeedRegistration.DefaultTenantId);

        // Assert
        outcomes.Should().HaveCount(2);
        
        var failed = outcomes.First(o => !o.IsSuccess);
        failed.ErrorMessage.Should().Contain("Simulated exception");
        
        var feed2Status = _statusTracker.GetStatus(feed2.Id);
        feed2Status!.IsHealthy.Should().BeFalse();
    }

    private class FakeFetcher : IFeedFetcher
    {
        public Dictionary<string, FetchResult> Responses { get; } = new();
        
        public Task<FetchResult> FetchAsync(string url, CancellationToken cancellationToken = default)
        {
            if (Responses.TryGetValue(url, out var response))
                return Task.FromResult(response);
            
            return Task.FromResult(new FetchResult
            {
                IsSuccess = false,
                ErrorMessage = $"No mock response configured for {url}"
            });
        }
    }

    /// <summary>
    /// Test double that throws exceptions to test error handling in RefreshAllAsync.
    /// </summary>
    private class ThrowingFetcher : IFeedFetcher
    {
        public Task<FetchResult> FetchAsync(string url, CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Simulated exception");
        }
    }
}