using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for HTTP fetching behavior (AC #4, #5).
/// </summary>
public class FeedFetcherTests
{
    private readonly TestHttpClientFactory _factory = new();
    private readonly FeedFetcher _fetcher;

    public FeedFetcherTests()
    {
        _fetcher = new FeedFetcher(_factory);
    }

    [Fact]
    public void UserAgent_ContainsProjectName()
    {
        _fetcher.UserAgent.Should().Contain("Rich-RSS");
    }

    [Fact]
    public async Task FetchAsync_ReturnsSuccess_WhenResponseIsOk()
    {
        // Arrange
        var content = "<rss><channel><title>Test</title></channel></rss>";
        _factory.SetResponse(HttpStatusCode.OK, content);

        // Act
        var result = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Content.Should().NotBeNull();
        result.NotModified.Should().BeFalse();
    }

    [Fact]
    public async Task FetchAsync_ReturnsNotModified_WhenResponseIs304()
    {
        // Arrange
        _factory.SetResponse(HttpStatusCode.NotModified);

        // Act
        var result = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.NotModified.Should().BeTrue();
        result.Content.Should().BeNull();
    }

    [Fact]
    public async Task FetchAsync_ReturnsFailure_WhenResponseIsNotFound()
    {
        // Arrange
        _factory.SetResponse(HttpStatusCode.NotFound, "Not Found");

        // Act
        var result = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("404");
    }

    [Fact]
    public async Task FetchAsync_ReturnsFailure_WhenHttpRequestException()
    {
        // Arrange
        _factory.SetException(new HttpRequestException("Network error"));

        // Act
        var result = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("HTTP request failed");
    }

    [Fact]
    public async Task FetchAsync_CachesETag_ForConditionalRequests()
    {
        // Arrange - First response with ETag
        var content = "<rss><channel><title>Test</title></channel></rss>";
        _factory.SetResponse(HttpStatusCode.OK, content, etag: "\"abc123\"");

        // Act - First fetch
        var result1 = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result1.IsSuccess.Should().BeTrue();
        result1.ETag.Should().Be("\"abc123\"");

        // Second response should be 304 (not modified)
        _factory.SetResponse(HttpStatusCode.NotModified);

        var result2 = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result2.IsSuccess.Should().BeTrue();
        result2.NotModified.Should().BeTrue();
    }

    [Fact]
    public async Task FetchAsync_ReturnsFailure_WhenResponseExceedsSizeLimit()
    {
        // Arrange - Set a large content length that exceeds the 5MB limit
        var largeContent = new string('x', 100);
        _factory.SetResponseWithLargeContent(HttpStatusCode.OK, largeContent, 10 * 1024 * 1024);

        // Act
        var result = await _fetcher.FetchAsync("https://example.com/feed.xml");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("size limit");
    }

    /// <summary>
    /// Test double for HTTP client factory that allows controlling responses.
    /// </summary>
    private class TestHttpClientFactory : IFetcherHttpClientFactory
    {
        private HttpStatusCode _statusCode = HttpStatusCode.OK;
        private string? _content;
        private Exception? _exception;
        private string? _etag;
        private long? _contentLength;

        public void SetResponse(HttpStatusCode statusCode, string? content = null, string? etag = null)
        {
            _statusCode = statusCode;
            _content = content;
            _etag = etag;
            _exception = null;
            _contentLength = null;
        }

        public void SetResponseWithLargeContent(HttpStatusCode statusCode, string content, long contentLength)
        {
            _statusCode = statusCode;
            _content = content;
            _contentLength = contentLength;
            _exception = null;
            _etag = null;
        }

        public void SetException(Exception exception)
        {
            _exception = exception;
            _statusCode = HttpStatusCode.OK;
            _content = null;
            _etag = null;
            _contentLength = null;
        }

        public HttpClient CreateClient(string name)
        {
            return new TestHttpClient(_statusCode, _content, _exception, _etag, _contentLength);
        }
    }

    /// <summary>
    /// Test double for HttpClient that returns controlled responses using a custom handler.
    /// </summary>
    private class TestHttpClient : HttpClient
    {
        public TestHttpClient(HttpStatusCode statusCode, string? content, Exception? exception, string? etag, long? contentLength)
            : base(new TestHttpMessageHandler(statusCode, content, exception, etag, contentLength))
        {
        }
    }

    /// <summary>
    /// Custom HttpMessageHandler that returns controlled responses.
    /// </summary>
    private class TestHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string? _content;
        private readonly Exception? _exception;
        private readonly string? _etag;
        private readonly long? _contentLength;

        public TestHttpMessageHandler(HttpStatusCode statusCode, string? content, Exception? exception, string? etag, long? contentLength)
        {
            _statusCode = statusCode;
            _content = content;
            _exception = exception;
            _etag = etag;
            _contentLength = contentLength;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_exception != null)
                throw _exception;

            var response = new HttpResponseMessage(_statusCode);

            if (_content != null)
            {
                response.Content = new StringContent(_content);
                
                if (_contentLength.HasValue)
                {
                    response.Content.Headers.ContentLength = _contentLength;
                }
            }

            if (_etag != null)
            {
                response.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue(_etag);
            }

            return Task.FromResult(response);
        }
    }
}