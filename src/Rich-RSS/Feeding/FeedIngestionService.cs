using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Rich_RSS.Feeding;

/// <summary>
/// Result of registering a feed URL.
/// </summary>
public class RegistrationResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public FeedRegistration? Feed { get; set; }
}

/// <summary>
/// Outcome of refreshing one feed.
/// </summary>
public class RefreshOutcome
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public int NewArticlesSaved { get; set; }
    public bool NotModified { get; set; }
}

/// <summary>
/// The ingestion pipeline: registration → fetch → parse → dedupe → store,
/// with per-feed failure isolation and status tracking.
/// </summary>
public class FeedIngestionService
{
    private readonly IFeedFetcher _fetcher;
    private readonly IFeedStore _feedStore;
    private readonly IArticleStore _articleStore;
    private readonly FeedStatusTracker _statusTracker;
    private readonly ArticleDeduplicator _deduplicator = new();

    public FeedIngestionService(
        IFeedFetcher fetcher,
        IFeedStore feedStore,
        IArticleStore articleStore,
        FeedStatusTracker statusTracker)
    {
        _fetcher = fetcher;
        _feedStore = feedStore;
        _articleStore = articleStore;
        _statusTracker = statusTracker;
    }

    /// <summary>
    /// Validates a URL by fetching and parsing it, then registers the feed
    /// and stores its first articles (AC #1).
    /// </summary>
    public async Task<RegistrationResult> RegisterAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!TryValidateUrl(url))
            return new RegistrationResult
            {
                IsSuccess = false,
                ErrorMessage = "Feed URL must be an absolute http or https address."
            };

        var fetch = await _fetcher.FetchAsync(url, cancellationToken);
        if (!fetch.IsSuccess)
            return new RegistrationResult
            {
                IsSuccess = false,
                ErrorMessage = fetch.ErrorMessage ?? "Fetch failed."
            };

        var parse = SelectParser(fetch.Content).Parse(fetch.Content!);
        if (!parse.IsSuccess)
            return new RegistrationResult
            {
                IsSuccess = false,
                ErrorMessage = parse.ErrorMessage ?? "Content is not a valid RSS or Atom feed."
            };

        var feed = new FeedRegistration { Url = url };
        _feedStore.Add(feed);
        SaveArticles(parse.Articles, feed);
        _statusTracker.RecordSuccess(feed);

        return new RegistrationResult { IsSuccess = true, Feed = feed };
    }

    /// <summary>
    /// Fetches a feed, parses it, and stores only genuinely new articles (AC #3).
    /// A 304 response stores nothing. Failures are recorded against this feed only (AC #4).
    /// </summary>
    public async Task<RefreshOutcome> RefreshAsync(FeedRegistration feed, CancellationToken cancellationToken = default)
    {
        var fetch = await _fetcher.FetchAsync(feed.Url, cancellationToken);
        if (!fetch.IsSuccess)
        {
            _statusTracker.RecordFailure(feed, fetch.ErrorMessage ?? "Fetch failed.");
            return new RefreshOutcome
            {
                IsSuccess = false,
                ErrorMessage = fetch.ErrorMessage
            };
        }

        if (fetch.NotModified)
        {
            _statusTracker.RecordSuccess(feed);
            return new RefreshOutcome { IsSuccess = true, NotModified = true, NewArticlesSaved = 0 };
        }

        var parse = SelectParser(fetch.Content).Parse(fetch.Content!);
        if (!parse.IsSuccess)
        {
            _statusTracker.RecordFailure(feed, parse.ErrorMessage ?? "Parse failed.");
            return new RefreshOutcome
            {
                IsSuccess = false,
                ErrorMessage = parse.ErrorMessage
            };
        }

        var existing = _articleStore.GetArticles(feed.TenantId).Where(a => a.FeedId == feed.Id).ToList();
        var fresh = _deduplicator.FilterDuplicates(parse.Articles, existing);
        SaveArticles(fresh, feed);
        _statusTracker.RecordSuccess(feed);

        return new RefreshOutcome { IsSuccess = true, NewArticlesSaved = fresh.Count };
    }

    /// <summary>
    /// Refreshes every feed for a tenant. One failing feed never blocks the others (AC #4).
    /// </summary>
    public async Task<List<RefreshOutcome>> RefreshAllAsync(string tenantId, CancellationToken cancellationToken = default)
    {
        var outcomes = new List<RefreshOutcome>();

        foreach (var feed in _feedStore.GetFeeds(tenantId))
        {
            try
            {
                outcomes.Add(await RefreshAsync(feed, cancellationToken));
            }
            catch (Exception ex)
            {
                _statusTracker.RecordFailure(feed, ex.Message);
                outcomes.Add(new RefreshOutcome { IsSuccess = false, ErrorMessage = ex.Message });
            }
        }

        return outcomes;
    }

    private static bool TryValidateUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// Picks the parser by root element: &lt;feed&gt; is Atom, anything else goes to
    /// the RSS 2.0 parser (which fails with a clear error on non-feed content).
    /// </summary>
    private static IFeedParser SelectParser(string? content)
    {
        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                using var reader = System.Xml.XmlReader.Create(new System.IO.StringReader(content));
                while (reader.Read())
                {
                    if (reader.NodeType == System.Xml.XmlNodeType.Element && !reader.IsEmptyElement)
                        return reader.Name.Equals("feed", StringComparison.OrdinalIgnoreCase)
                            ? new AtomFeedParser()
                            : new Rss2FeedParser();
                }
            }
            catch
            {
                // Malformed XML: fall through to the RSS parser, which reports the parse error.
            }
        }

        return new Rss2FeedParser();
    }

    private void SaveArticles(IEnumerable<Article> articles, FeedRegistration feed)
    {
        foreach (var article in articles)
        {
            article.TenantId = feed.TenantId;
            article.FeedId = feed.Id;
            _articleStore.Add(article);
        }
    }
}