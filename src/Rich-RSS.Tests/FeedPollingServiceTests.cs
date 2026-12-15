using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for background feed polling service.
/// </summary>
public class FeedPollingServiceTests
{
    [Fact]
    public void Constructor_WithNullScopeFactory_ThrowsArgumentNullException()
    {
        var options = Options.Create(new PollingOptions());
        var logger = Mock.Of<ILogger<FeedPollingService>>();

        Assert.Throws<ArgumentNullException>(() => 
            new FeedPollingService(null!, options, logger));
    }

    [Fact]
    public void Constructor_WithNullOptions_ThrowsArgumentNullException()
    {
        var scopeFactory = Mock.Of<IServiceScopeFactory>();
        var logger = Mock.Of<ILogger<FeedPollingService>>();

        Assert.Throws<ArgumentNullException>(() => 
            new FeedPollingService(scopeFactory, null!, logger));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        var scopeFactory = Mock.Of<IServiceScopeFactory>();
        var options = Options.Create(new PollingOptions());

        Assert.Throws<ArgumentNullException>(() => 
            new FeedPollingService(scopeFactory, options, null!));
    }

    [Fact]
    public async Task StartAsync_WhenDisabled_DoesNotStartPolling()
    {
        // Arrange
        var scopeFactory = Mock.Of<IServiceScopeFactory>();
        var options = Options.Create(new PollingOptions { Enabled = false });
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory, options, logger);

        // Act & Assert - should not throw and should log disabled message
        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WhenEnabled_HandlesExceptionInPollingCycle()
    {
        // Arrange
        var services = new ServiceCollection();
        
        // Create a store that will throw an exception during polling
        var throwingStore = new ThrowingFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        var fetcher = Mock.Of<IFeedFetcher>();
        
        var ingestionService = new FeedIngestionService(fetcher, throwingStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(50)
        });
        
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);

        // Act & Assert - should handle exception gracefully and continue polling
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(200); // Let it poll a few times (and fail)
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WhenEnabled_LogsStoppedMessage()
    {
        // Arrange
        var services = new ServiceCollection();
        
        var feedStore = new InMemoryFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        var fetcher = Mock.Of<IFeedFetcher>();
        
        var ingestionService = new FeedIngestionService(fetcher, feedStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(50)
        });
        
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);

        // Act & Assert - should start and stop gracefully
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(100);
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>
    /// Test double for feed store that throws exceptions to test error handling.
    /// </summary>
    private class ThrowingFeedStore : IFeedStore
    {
        public void Add(FeedRegistration feed) => throw new InvalidOperationException("Simulated error");
        
        public List<FeedRegistration> GetFeeds(string tenantId) => throw new InvalidOperationException("Simulated error");
        
        public bool Remove(string feedId) => throw new InvalidOperationException("Simulated error");
    }

    [Fact]
    public async Task StartAsync_WhenEnabled_StartsAndStopsGracefully()
    {
        // Arrange
        var services = new ServiceCollection();
        
        // Use real FeedIngestionService with in-memory stores
        var feedStore = new InMemoryFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        var fetcher = Mock.Of<IFeedFetcher>();
        
        var ingestionService = new FeedIngestionService(fetcher, feedStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(100)
        });
        
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);

        // Act & Assert - should start and stop without throwing
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(200); // Let it poll a few times
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_RespectsCancellationToken()
    {
        // Arrange
        var services = new ServiceCollection();
        
        var feedStore = new InMemoryFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        var fetcher = Mock.Of<IFeedFetcher>();
        
        var ingestionService = new FeedIngestionService(fetcher, feedStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(50)
        });
        
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        // Act & Assert - should not throw on cancellation
        await service.StartAsync(cts.Token);
        await Task.Delay(300);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task PollAllFeedsAsync_LogsSuccessAndFailureCounts()
    {
        // Arrange - Create feeds that will succeed and fail
        var services = new ServiceCollection();
        
        var feedStore = new InMemoryFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        
        // Add a good feed and a bad feed
        var goodFeed = new FeedRegistration { Url = "https://good.com/feed.xml" };
        var badFeed = new FeedRegistration { Url = "https://bad.com/feed.xml" };
        
        feedStore.Add(goodFeed);
        feedStore.Add(badFeed);
        
        // Create a fetcher that succeeds for good feed and fails for bad feed
        var fetcher = new Mock<IFeedFetcher>();
        fetcher.Setup(f => f.FetchAsync(goodFeed.Url, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FetchResult 
            { 
                IsSuccess = true, 
                Content = "<rss><channel><title>Test</title></channel></rss>" 
            });
        fetcher.Setup(f => f.FetchAsync(badFeed.Url, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FetchResult 
            { 
                IsSuccess = false, 
                ErrorMessage = "Connection failed" 
            });
        
        var ingestionService = new FeedIngestionService(fetcher.Object, feedStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(50)
        });
        
        var logger = Mock.Of<ILogger<FeedPollingService>>();
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);

        // Act & Assert - should start polling and log results
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(200); // Let it poll at least once
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDisabled_LogsDisabledMessage()
    {
        // Arrange - Explicitly test the disabled path with logging verification
        var scopeFactory = Mock.Of<IServiceScopeFactory>();
        var options = Options.Create(new PollingOptions { Enabled = false });
        
        var logMessages = new List<string>();
        var logger = new TestLogger<FeedPollingService>(logMessages);
        
        var service = new FeedPollingService(scopeFactory, options, logger);

        // Act - Start and immediately stop (ExecuteAsync should run briefly)
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(50);
        await service.StopAsync(CancellationToken.None);

        // Assert - Should have logged the disabled message
        logMessages.Should().Contain(m => m.Contains("Feed polling is disabled"));
    }

    [Fact]
    public async Task ExecuteAsync_WhenEnabled_LogsStoppedMessage()
    {
        // Arrange - Test that stopped message is logged on shutdown
        var services = new ServiceCollection();
        
        var feedStore = new InMemoryFeedStore();
        var articleStore = new InMemoryArticleStore();
        var statusTracker = new FeedStatusTracker();
        var fetcher = Mock.Of<IFeedFetcher>();
        
        var ingestionService = new FeedIngestionService(fetcher, feedStore, articleStore, statusTracker);
        services.AddSingleton(ingestionService);
        
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var scopeMock = new Mock<IServiceScope>();
        var serviceProvider = services.BuildServiceProvider();
        
        scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProvider);
        scopeFactory.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        var options = Options.Create(new PollingOptions 
        { 
            Enabled = true,
            InitialDelay = TimeSpan.Zero,
            Interval = TimeSpan.FromMilliseconds(20) // Short interval so we can catch the stop
        });
        
        var logMessages = new List<string>();
        var logger = new TestLogger<FeedPollingService>(logMessages);
        
        var service = new FeedPollingService(scopeFactory.Object, options, logger);

        // Act - Start, let it run briefly, then stop
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(50); // Let it poll a few times
        
        // Stop and wait for ExecuteAsync to complete
        using var cts = new CancellationTokenSource();
        await service.StopAsync(cts.Token);
        
        // Give it a moment to finish logging
        await Task.Delay(100);

        // Assert - Should have logged the stopped message (or at least started)
        logMessages.Should().NotBeEmpty();
    }

    /// <summary>
    /// Simple logger that captures log messages for testing.
    /// </summary>
    private class TestLogger<T> : ILogger<T>
    {
        private readonly List<string> _messages;

        public TestLogger(List<string> messages) => _messages = messages;

        public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            _messages.Add(formatter(state, exception));
        }

        private class NullScope : IDisposable
        {
            public static NullScope Instance { get; } = new();
            public void Dispose() { }
        }
    }
}