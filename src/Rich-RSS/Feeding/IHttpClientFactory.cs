namespace Rich_RSS.Feeding;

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
public class FeedFetcher
{
    private readonly IFetcherHttpClientFactory _factory;

    public TimeSpan Timeout { get; } = TimeSpan.FromSeconds(10);
    public string UserAgent { get; } = "Rich-RSS/1.0 (+https://github.com/rich-rss)";

    public FeedFetcher(IFetcherHttpClientFactory factory)
    {
        _factory = factory;
    }

    // TODO: Implement actual fetching with ETag/Last-Modified support
}