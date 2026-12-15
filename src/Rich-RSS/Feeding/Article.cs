namespace Rich_RSS.Feeding;

/// <summary>
/// A normalized article from any feed type (RSS 2.0, Atom, etc.).
/// </summary>
public class Article
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? GUID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }
    public string? Author { get; set; }
    public string? Summary { get; set; }
    public string? Content { get; set; }
    public string TenantId { get; set; } = FeedRegistration.DefaultTenantId;
    public string FeedId { get; set; } = string.Empty;
}