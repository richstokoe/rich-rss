namespace Rich_RSS.Feeding;

/// <summary>
/// Interface for persisting feeds and articles (tenant-scoped).
/// </summary>
public interface IFeedStore
{
    void Add(FeedRegistration feed);
    List<FeedRegistration> GetFeeds(string tenantId);
    bool Remove(string feedId);
}

/// <summary>
/// In-memory implementation for testing.
/// </summary>
public class InMemoryFeedStore : IFeedStore
{
    private readonly Dictionary<string, List<FeedRegistration>> _feedsByTenant = new();

    public void Add(FeedRegistration feed)
    {
        if (!_feedsByTenant.TryGetValue(feed.TenantId, out var feeds))
        {
            feeds = new List<FeedRegistration>();
            _feedsByTenant[feed.TenantId] = feeds;
        }
        feeds.Add(feed);
    }

    public List<FeedRegistration> GetFeeds(string tenantId)
    {
        return _feedsByTenant.TryGetValue(tenantId, out var feeds) 
            ? feeds.ToList() 
            : new List<FeedRegistration>();
    }

    public bool Remove(string feedId)
    {
        foreach (var feeds in _feedsByTenant.Values)
        {
            if (feeds.RemoveAll(f => f.Id == feedId) > 0)
                return true;
        }
        return false;
    }
}

/// <summary>
/// Interface for persisting articles (tenant-scoped).
/// </summary>
public interface IArticleStore
{
    void Add(Article article);
    List<Article> GetArticles(string tenantId);
}

/// <summary>
/// In-memory implementation for testing.
/// </summary>
public class InMemoryArticleStore : IArticleStore
{
    private readonly Dictionary<string, List<Article>> _articlesByTenant = new();

    public void Add(Article article)
    {
        if (!_articlesByTenant.TryGetValue(article.TenantId, out var articles))
        {
            articles = new List<Article>();
            _articlesByTenant[article.TenantId] = articles;
        }
        articles.Add(article);
    }

    public List<Article> GetArticles(string tenantId)
    {
        return _articlesByTenant.TryGetValue(tenantId, out var articles) 
            ? articles.ToList() 
            : new List<Article>();
    }
}