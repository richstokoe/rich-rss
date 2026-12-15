using System;

namespace Rich_RSS.Feeding;

/// <summary>
/// Configuration options for background feed polling.
/// </summary>
public class PollingOptions
{
    /// <summary>
    /// Whether background polling is enabled. Default: true.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Interval between poll cycles. Default: 30 minutes.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Delay before the first poll cycle starts after application startup.
    /// Useful to avoid hammering feeds immediately on launch. Default: 1 minute.
    /// </summary>
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromMinutes(1);
}