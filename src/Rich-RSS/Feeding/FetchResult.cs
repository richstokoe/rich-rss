namespace Rich_RSS.Feeding;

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