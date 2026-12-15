namespace Rich_RSS.Feeding;

/// <summary>
/// Tracks health status of feeds for error isolation and recovery.
/// </summary>
public class FeedStatusTracker
{
    private readonly Dictionary<string, FeedStatus> _statuses = new();

    public void RecordFailure(FeedRegistration feed, string error)
    {
        if (!_statuses.TryGetValue(feed.Id, out var status))
        {
            status = new FeedStatus { FeedId = feed.Id };
            _statuses[feed.Id] = status;
        }

        status.IsHealthy = false;
        status.LastError = error;
        status.LastFailureAt = DateTime.UtcNow;
    }

    public void RecordSuccess(FeedRegistration feed)
    {
        if (!_statuses.TryGetValue(feed.Id, out var status))
        {
            status = new FeedStatus { FeedId = feed.Id };
            _statuses[feed.Id] = status;
        }

        status.IsHealthy = true;
        status.LastError = null;
    }

    public FeedStatus? GetStatus(string feedId)
    {
        return _statuses.TryGetValue(feedId, out var status) ? status : null;
    }
}

/// <summary>
/// Health status of a single feed.
/// </summary>
public class FeedStatus
{
    public string FeedId { get; set; } = string.Empty;
    public bool IsHealthy { get; set; } = true;
    public string? LastError { get; set; }
    public DateTime? LastFailureAt { get; set; }
}