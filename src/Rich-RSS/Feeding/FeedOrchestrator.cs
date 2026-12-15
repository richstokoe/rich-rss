namespace Rich_RSS.Feeding;

/// <summary>
/// Coordinates feed processing with error isolation.
/// </summary>
public class FeedOrchestrator
{
    public List<FetchResult> ProcessFeeds(
        List<FeedRegistration> feeds, 
        Func<FeedRegistration, Task<FetchResult>> fetchFunc)
    {
        var results = new List<FetchResult>();

        foreach (var feed in feeds)
        {
            try
            {
                var result = fetchFunc(feed).GetAwaiter().GetResult();
                results.Add(result);
            }
            catch (Exception ex)
            {
                results.Add(new FetchResult 
                { 
                    IsSuccess = false, 
                    ErrorMessage = ex.Message 
                });
            }
        }

        return results;
    }
}

/// <summary>
/// Result of fetching a feed.
/// </summary>
public class FetchResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public List<Article> Articles { get; set; } = new();
    
    // Raw content and metadata for conditional requests
    public string? Content { get; set; }
    public string? ETag { get; set; }
    public string? LastModified { get; set; }
    public bool NotModified { get; set; }
}