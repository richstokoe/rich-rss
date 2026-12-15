using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Rich_RSS.Feeding;

/// <summary>
/// Abstraction for fetching feed content (for testability).
/// </summary>
public interface IFeedFetcher
{
    Task<FetchResult> FetchAsync(string url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstraction for creating HTTP clients (for testability).
/// Named differently from System.Net.Http.IHttpClientFactory to avoid ambiguity.
/// </summary>
public interface IFetcherHttpClientFactory
{
    HttpClient CreateClient(string name);
}

/// <summary>
/// Fetches and caches feed content with conditional requests.
/// </summary>
public class FeedFetcher : IFeedFetcher
{
    private readonly IFetcherHttpClientFactory _factory;

    public TimeSpan Timeout { get; } = TimeSpan.FromSeconds(10);
    public string UserAgent { get; } = "Rich-RSS/1.0 (+https://github.com/rich-rss)";

    public FeedFetcher(IFetcherHttpClientFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Fetches a feed URL, using conditional requests (ETag/If-None-Match or Last-Modified/If-Modified-Since) when cached headers are available.
    /// Returns the raw XML content and metadata about whether the feed was modified.
    /// </summary>
    public async Task<FetchResult> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(Timeout.TotalSeconds));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        try
        {
            var client = _factory.CreateClient("feed-fetcher");
            
            // Set User-Agent header
            if (!client.DefaultRequestHeaders.Contains("User-Agent"))
            {
                client.DefaultRequestHeaders.Add("User-Agent", UserAgent);
            }

            var request = new HttpRequestMessage(HttpMethod.Get, url);

            // Add conditional headers if we have cached values
            if (_cachedEtags.TryGetValue(url, out var etag))
            {
                request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(etag));
            }

            if (_cachedLastModified.TryGetValue(url, out var lastModified))
            {
                request.Headers.IfModifiedSince = DateTime.Parse(lastModified);
            }

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linkedCts.Token).ConfigureAwait(false);

            // Handle 304 Not Modified - feed hasn't changed
            if (response.StatusCode == HttpStatusCode.NotModified)
            {
                return new FetchResult
                {
                    IsSuccess = true,
                    Content = null,
                    ETag = etag ?? _cachedEtags.GetValueOrDefault(url),
                    LastModified = lastModified ?? _cachedLastModified.GetValueOrDefault(url),
                    NotModified = true
                };
            }

            // Handle other non-success status codes
            if (!response.IsSuccessStatusCode)
            {
                return new FetchResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}"
                };
            }

            // Read response content with size limit (5 MB max)
            const long maxSizeBytes = 5 * 1024 * 1024;
            if (response.Content.Headers.ContentLength > maxSizeBytes)
            {
                return new FetchResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"Response exceeds size limit of {maxSizeBytes / 1024 / 1024} MB"
                };
            }

            using var stream = await response.Content.ReadAsStreamAsync(linkedCts.Token).ConfigureAwait(false);
            var buffer = new byte[maxSizeBytes + 1];
            int bytesRead = 0;
            while (bytesRead < buffer.Length)
            {
                int read = await stream.ReadAsync(buffer.AsMemory(bytesRead), linkedCts.Token).ConfigureAwait(false);
                if (read == 0) break;
                bytesRead += read;
            }

            if (bytesRead > maxSizeBytes)
            {
                return new FetchResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"Response exceeds size limit of {maxSizeBytes / 1024 / 1024} MB"
                };
            }

            var content = Encoding.UTF8.GetString(buffer, 0, bytesRead);

            // Cache ETag and Last-Modified headers for future conditional requests
            if (response.Headers.ETag != null)
            {
                _cachedEtags[url] = response.Headers.ETag.Tag;
            }

            // Get Last-Modified header from response headers collection
            string? lastModifiedStr = null;
            if (response.Headers.TryGetValues("Last-Modified", out var lastModifiedValues))
            {
                foreach (var value in lastModifiedValues)
                {
                    if (DateTimeOffset.TryParse(value, out _))
                    {
                        lastModifiedStr = value;
                        break;
                    }
                }
            }

            if (lastModifiedStr != null)
            {
                _cachedLastModified[url] = lastModifiedStr;
            }

            return new FetchResult
            {
                IsSuccess = true,
                Content = content,
                ETag = response.Headers.ETag?.Tag,
                LastModified = lastModifiedStr,
                NotModified = false
            };
        }
        catch (OperationCanceledException) when (linkedCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return new FetchResult
            {
                IsSuccess = false,
                ErrorMessage = $"Request timed out after {Timeout.TotalSeconds} seconds"
            };
        }
        catch (HttpRequestException ex)
        {
            return new FetchResult
            {
                IsSuccess = false,
                ErrorMessage = $"HTTP request failed: {ex.Message}"
            };
        }
        catch (TaskCanceledException)
        {
            return new FetchResult
            {
                IsSuccess = false,
                ErrorMessage = "Request was cancelled"
            };
        }
    }

    private readonly Dictionary<string, string> _cachedEtags = new();
    private readonly Dictionary<string, string> _cachedLastModified = new();
}