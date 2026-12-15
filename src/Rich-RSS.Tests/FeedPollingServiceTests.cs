using System;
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

        // Act & Assert - should not throw
        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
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
}