using System;
using FluentAssertions;
using Microsoft.Extensions.Http;
using Moq;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for HTTP client factory used by feed fetchers.
/// </summary>
public class DefaultFetcherHttpClientFactoryTests
{
    [Fact]
    public void Constructor_WithNullFactory_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => 
            new DefaultFetcherHttpClientFactory(null!));
    }

    [Fact]
    public void CreateClient_ReturnsHttpClientFromFactory()
    {
        // Arrange
        var mockHttpClient = new HttpClient();
        var mockFactory = new Mock<IHttpClientFactory>();
        
        mockFactory
            .Setup(f => f.CreateClient("feed-fetcher"))
            .Returns(mockHttpClient);

        var factory = new DefaultFetcherHttpClientFactory(mockFactory.Object);

        // Act
        var client = factory.CreateClient("feed-fetcher");

        // Assert
        client.Should().BeSameAs(mockHttpClient);
        mockFactory.Verify(f => f.CreateClient("feed-fetcher"), Times.Once);
    }

    [Fact]
    public void CreateClient_CreatesNewClientsForDifferentNames()
    {
        // Arrange
        var client1 = new HttpClient();
        var client2 = new HttpClient();
        
        var mockFactory = new Mock<IHttpClientFactory>();
        
        mockFactory
            .Setup(f => f.CreateClient("client-1"))
            .Returns(client1);
        
        mockFactory
            .Setup(f => f.CreateClient("client-2"))
            .Returns(client2);

        var factory = new DefaultFetcherHttpClientFactory(mockFactory.Object);

        // Act
        var result1 = factory.CreateClient("client-1");
        var result2 = factory.CreateClient("client-2");

        // Assert
        result1.Should().BeSameAs(client1);
        result2.Should().BeSameAs(client2);
        
        mockFactory.Verify(f => f.CreateClient("client-1"), Times.Once);
        mockFactory.Verify(f => f.CreateClient("client-2"), Times.Once);
    }
}