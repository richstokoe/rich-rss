namespace Rich_RSS.Feeding;

/// <summary>
/// A registered feed URL scoped to a tenant.
/// </summary>
public class FeedRegistration
{
    public const string DefaultTenantId = "default";

    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Url { get; set; } = string.Empty;
    public string TenantId { get; set; } = DefaultTenantId;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}